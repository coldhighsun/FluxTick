using FluxTick.Abstractions;
using Microsoft.Extensions.Logging;

namespace FluxTick.Providers.Common;

/// <summary>
/// The result of one polling cycle, from which the provider status and the next delay follow.
/// </summary>
/// <param name="Succeeded">
/// The number of requests that succeeded.
/// </param>
/// <param name="Failed">
/// The number of requests that failed.
/// </param>
/// <param name="LastError">
/// The most recent problem worth showing in the provider status, or <see langword="null"/>.
/// </param>
/// <param name="BackOff">
/// Whether the next cycle should wait longer, for example because the service is rate limiting.
/// </param>
/// <param name="Problems">
/// The problem of each instrument that has one, or <see langword="null"/> when the source does not tell them apart. A
/// source that does lets a problem go away with the instrument it was about.
/// </param>
public readonly record struct PollOutcome(
    int Succeeded,
    int Failed,
    string? LastError,
    bool BackOff,
    IReadOnlyDictionary<AssetId, string>? Problems = null);

/// <summary>
/// Base class for sources that poll a service. It owns the polling loop, an immediate poll for newly added
/// instruments, the delay that doubles while the service pushes back, and the translation of cycle results into
/// the provider status; derived classes only fetch and publish quotes.
/// </summary>
public abstract class PollingProviderBase : LoggingProviderBase, IQuoteCadenceProvider
{
    /// <summary>
    /// The number of consecutive failed cycles before the provider reports <see cref="ProviderConnectionState.Failed"/>.
    /// </summary>
    private const int FailureThreshold = 3;

    /// <summary>
    /// The upper bound for the delay after repeated pushback.
    /// </summary>
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The configured poll interval.
    /// </summary>
    private readonly TimeSpan _interval;

    /// <summary>
    /// The polling loop, which runs while instruments are subscribed.
    /// </summary>
    private readonly BackgroundLoop _loop;

    /// <summary>
    /// The latest quote of every instrument that has published a price. Such an instrument may be skipped while its market
    /// is not trading, and its quote is then repeated as a sign of life.
    /// </summary>
    private readonly QuoteRepeater _repeater;

    /// <summary>
    /// Lets one poll run at a time: the loop's own and the immediate one for added instruments.
    /// </summary>
    private readonly SemaphoreSlim _pollGate = new(1, 1);

    /// <summary>
    /// The number of consecutive cycles without a single success.
    /// </summary>
    private int _failedCycles;

    /// <summary>
    /// Initializes a new instance of the <see cref="PollingProviderBase"/> class.
    /// </summary>
    /// <param name="descriptor">
    /// The provider descriptor.
    /// </param>
    /// <param name="interval">
    /// The poll interval.
    /// </param>
    /// <param name="timeProvider">
    /// The clock.
    /// </param>
    /// <param name="logger">
    /// The logger.
    /// </param>
    protected PollingProviderBase(ProviderDescriptor descriptor, TimeSpan interval, TimeProvider timeProvider, ILogger logger)
        : base(descriptor, timeProvider, logger)
    {
        _interval = interval;
        _loop = new BackgroundLoop(ShutdownToken);
        _repeater = new QuoteRepeater(IsSubscribed);
    }

    /// <inheritdoc />
    public TimeSpan? PollInterval => _interval;

    /// <inheritdoc />
    public TimeSpan? QuietPollInterval => null;

    /// <summary>
    /// Fetches the given instruments once and publishes their quotes. An exception that escapes is logged and counts
    /// as one failed request.
    /// </summary>
    /// <param name="assets">
    /// The instruments to fetch; never empty.
    /// </param>
    /// <param name="cancellationToken">
    /// A token to cancel the cycle.
    /// </param>
    /// <returns>
    /// How the cycle went.
    /// </returns>
    protected abstract Task<PollOutcome> PollOnceAsync(IReadOnlyCollection<Asset> assets, CancellationToken cancellationToken);

    /// <summary>
    /// Called once on disposal after the polling loop has ended. Release resources owned by the derived class here.
    /// </summary>
    /// <returns>
    /// A task that completes when the resources are released.
    /// </returns>
    protected virtual ValueTask DisposeResourcesAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    protected override void OnQuotePublished(Quote quote) => _repeater.Remember(quote);

    /// <inheritdoc />
    protected override async Task OnSubscriptionsChangedAsync(
        IReadOnlyCollection<Asset> current,
        IReadOnlyCollection<Asset> added,
        IReadOnlyCollection<Asset> removed,
        CancellationToken cancellationToken)
    {
        foreach (var asset in removed)
        {
            _repeater.Forget(asset.Id);
        }

        Logger.LogInformation(
            "{Provider} subscriptions: {Count} instruments (+{Added} -{Removed}), polling {Running}",
            Descriptor.DisplayName, current.Count, added.Count, removed.Count, current.Count > 0 ? "on" : "off");

        if (current.Count == 0)
        {
            await _loop.StopAsync().ConfigureAwait(false);
            SetStatus(ProviderConnectionState.Idle);
            return;
        }

        if (!_loop.IsRunning)
        {
            _loop.Start(RunAsync);
        }
        else if (added.Count > 0)
        {
            // Show new instruments right away instead of at the next tick. The poll belongs to the loop, so stopping the
            // loop also stops it from reporting a status afterwards.
            var token = _loop.Token;
            _ = Task.Run(() => PollAndReportAsync(added, token, skipPriced: true), CancellationToken.None);
        }
    }

    /// <summary>
    /// Tells whether a stream the derived class runs for an instrument is delivering its prices right now. Such an
    /// instrument is not polled, as one in a shut market is not: its latest quote is repeated each cycle instead, and it
    /// is polled again as soon as this returns <see langword="false"/>, which makes the poll the fallback of the stream.
    /// An instrument without a price yet is polled regardless, so that the first price does not wait for the stream. The
    /// derived class publishes what the stream delivers with <c>Publish</c>. The default has no stream.
    /// </summary>
    /// <param name="asset">
    /// The instrument.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when a stream is connected for the instrument.
    /// </returns>
    protected virtual bool IsStreamLive(Asset asset) => false;

    /// <summary>
    /// Tells whether the market of an instrument is known not to be trading, so that polling it is pointless. An
    /// instrument that has not published a price yet is polled regardless. Without a stream nothing else delivers the pre-market and after
    /// hours, so only a shut market or a break is skipped; see <see cref="TradingHoursPolicy"/>.
    /// </summary>
    /// <param name="asset">
    /// The instrument.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the market is known not to be trading.
    /// </returns>
    protected virtual bool IsOutsideTrading(Asset asset) =>
        TradingHoursPolicy.IsOutsideTrading(this as IMarketHoursProvider, asset, TimeProvider.GetUtcNow(), hasStream: false);

    /// <inheritdoc />
    protected override async ValueTask DisposeCoreAsync()
    {
        await _loop.StopAsync().ConfigureAwait(false);
        await DisposeResourcesAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Polls all subscriptions repeatedly, slowing down while the service pushes back.
    /// </summary>
    /// <param name="cancellationToken">
    /// A token that stops the loop.
    /// </param>
    /// <returns>
    /// A task that completes when the loop is cancelled.
    /// </returns>
    private async Task RunAsync(CancellationToken cancellationToken)
    {
        var delay = _interval;
        while (!cancellationToken.IsCancellationRequested)
        {
            var assets = Split(out var shut);
            _repeater.Repeat(shut, Publish);
            var backOff = assets.Length > 0 && await PollAndReportAsync(assets, cancellationToken).ConfigureAwait(false);
            delay = backOff ? Backoff.Double(delay, MaxBackoff) : _interval;
            try
            {
                await WaitAsync(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>
    /// Waits until the next cycle. A wait that grew because the service pushes back is cut into poll intervals, at the end of
    /// which the quotes of shut markets are repeated, as their sign of life must not stop for as long as the polls of other
    /// instruments are held back.
    /// </summary>
    /// <param name="delay">
    /// How long to wait.
    /// </param>
    /// <param name="cancellationToken">
    /// A token that ends the wait.
    /// </param>
    /// <returns>
    /// A task that completes when the wait is over.
    /// </returns>
    private async Task WaitAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        var remaining = delay;
        while (remaining > TimeSpan.Zero)
        {
            var step = remaining < _interval ? remaining : _interval;
            await Task.Delay(step, TimeProvider, cancellationToken).ConfigureAwait(false);
            remaining -= step;
            if (remaining > TimeSpan.Zero)
            {
                Split(out var shut);
                _repeater.Repeat(shut, Publish);
            }
        }
    }

    /// <summary>
    /// Splits the subscriptions by whether their market is trading. A market that is shut has nothing new; the status stays
    /// as the last poll left it, and its latest quote is repeated by the caller (see <see cref="QuoteRepeater"/>). An
    /// instrument without a price yet is polled shut or not, until it has one.
    /// </summary>
    /// <param name="shut">
    /// The instruments whose market is shut.
    /// </param>
    /// <returns>
    /// The instruments to poll.
    /// </returns>
    private Asset[] Split(out Asset[] shut) =>
        _repeater.Split(CurrentSubscriptions, a => IsOutsideTrading(a) || IsStreamLive(a), askUnpriced: true, out shut);

    /// <summary>
    /// Runs one cycle and updates the provider status from its outcome. An unexpected exception is a failed cycle,
    /// not the end of the loop.
    /// </summary>
    /// <param name="assets">
    /// The instruments to fetch.
    /// </param>
    /// <param name="cancellationToken">
    /// A token to cancel the cycle.
    /// </param>
    /// <param name="skipPriced">
    /// Whether to leave out the instruments that have a price by the time the poll may start. The poll of added instruments
    /// waits for the one of the loop; when that one fetched them, nothing is left to ask for.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the next cycle should wait longer.
    /// </returns>
    private async Task<bool> PollAndReportAsync(IReadOnlyCollection<Asset> assets, CancellationToken cancellationToken, bool skipPriced = false)
    {
        PollOutcome outcome;
        var entered = false;
        try
        {
            // The poll of added instruments runs beside the loop; one at a time keeps a rate-limited source from being asked
            // twice at once.
            await _pollGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            entered = true;
            if (skipPriced)
            {
                assets = assets.Where(a => IsSubscribed(a.Id) && !_repeater.HasQuote(a.Id)).ToArray();
                if (assets.Count == 0)
                {
                    return false;
                }
            }

            outcome = await PollOnceAsync(assets, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "{Provider} poll failed", Descriptor.DisplayName);
            outcome = new PollOutcome(0, 1, ex.Message, BackOff: true);
        }
        finally
        {
            if (entered)
            {
                _pollGate.Release();
            }
        }

        if (cancellationToken.IsCancellationRequested)
        {
            // The loop was stopped while the poll ran; the new status (for example Idle) must stand.
            return false;
        }

        if (outcome.Succeeded > 0)
        {
            Volatile.Write(ref _failedCycles, 0);
            SetStatus(ProviderConnectionState.Connected, outcome.LastError);
        }
        else if (outcome.Failed > 0)
        {
            var failedCycles = Interlocked.Increment(ref _failedCycles);
            SetStatus(
                failedCycles >= FailureThreshold ? ProviderConnectionState.Failed : ProviderConnectionState.Reconnecting,
                outcome.LastError);
        }

        return outcome.BackOff;
    }
}
