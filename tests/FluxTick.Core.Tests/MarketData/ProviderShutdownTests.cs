using FluxTick.Abstractions;

namespace FluxTick.Core.Tests;

/// <summary>
/// Tests of how <see cref="MarketDataProviderBase"/> ends a subscription change that is under way when it is disposed.
/// </summary>
public sealed class ProviderShutdownTests
{
    /// <summary>
    /// The test instrument.
    /// </summary>
    private static readonly Asset Coin = new("shutdown", "A", "A", AssetClass.Crypto);

    /// <summary>
    /// Verifies disposal cancels the token a derived class is given for a change that is waiting, so that it does not go on
    /// to start something once the provider is gone.
    /// </summary>
    /// <returns>
    /// A task that completes when the test is done.
    /// </returns>
    [Fact]
    public async Task DisposeAsync_WhileASubscriptionChangeWaits_CancelsItsToken()
    {
        var provider = new WaitingProvider();
        var change = provider.SetSubscriptionsAsync([Coin]);
        await provider.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await provider.DisposeAsync();

        await change.Invoking(c => c).Should().ThrowAsync<OperationCanceledException>();
        provider.TokenWasCancelled.Should().BeTrue();
    }

    /// <summary>
    /// A provider whose subscription change waits until its token is cancelled.
    /// </summary>
    private sealed class WaitingProvider()
        : MarketDataProviderBase(new ProviderDescriptor("shutdown", "Shutdown", "Test", [AssetClass.Crypto], ProviderUpdateMode.Streaming), TimeProvider.System)
    {
        /// <summary>
        /// Gets the source completed when the change has started.
        /// </summary>
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        /// Gets a value indicating whether the token of the change was cancelled.
        /// </summary>
        public bool TokenWasCancelled { get; private set; }

        /// <inheritdoc />
        protected override async Task OnSubscriptionsChangedAsync(
            IReadOnlyCollection<Asset> current,
            IReadOnlyCollection<Asset> added,
            IReadOnlyCollection<Asset> removed,
            CancellationToken cancellationToken)
        {
            Entered.TrySetResult();
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                TokenWasCancelled = true;
                throw;
            }
        }
    }
}
