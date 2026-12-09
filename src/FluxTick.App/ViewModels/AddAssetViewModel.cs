using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluxTick.Abstractions;
using FluxTick.App.Localization;
using FluxTick.App.Services;
using FluxTick.Core.Application;
using Microsoft.Extensions.Logging;

namespace FluxTick.App.ViewModels;

/// <summary>
/// Event data for alerts that were moved to another data source along with their instrument.
/// </summary>
/// <param name="Symbol">
/// The symbol of the instrument at the new data source.
/// </param>
/// <param name="ProviderName">
/// The name of the new data source.
/// </param>
/// <param name="Count">
/// How many alerts were moved.
/// </param>
public sealed record AlertsMovedEventArgs(string Symbol, string ProviderName, int Count);

/// <summary>
/// The "add instrument" page. The user picks an asset class, a data source and searches for a symbol.
/// The same page re-targets an existing instrument to another data source.
/// </summary>
public sealed partial class AddAssetViewModel : LocalizedViewModel
{
    /// <summary>
    /// How long to wait after the last keystroke before searching.
    /// </summary>
    private static readonly TimeSpan SearchDelay = TimeSpan.FromMilliseconds(800);

    /// <summary>
    /// The settings store.
    /// </summary>
    private readonly SettingsManager _settings;

    /// <summary>
    /// The market data service used for searching.
    /// </summary>
    private readonly MarketDataService _market;

    /// <summary>
    /// The router that lists usable providers per class.
    /// </summary>
    private readonly ProviderRouter _router;

    /// <summary>
    /// The clock used for debouncing.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<AddAssetViewModel> _logger;

    /// <summary>
    /// Cancels the search in flight.
    /// </summary>
    private CancellationTokenSource? _searchCts;

    /// <summary>
    /// The instrument being re-targeted, or <see langword="null"/> when adding.
    /// </summary>
    private Asset? _replacing;

    /// <summary>
    /// Suppresses searches while several inputs are set at once.
    /// </summary>
    private bool _resetting;

    /// <summary>
    /// Builds the page title, kept so that it can be built again when the language changes.
    /// </summary>
    private Func<string> _titleText = () => string.Empty;

    /// <summary>
    /// Builds the message, kept so that it can be built again when the language changes; <see langword="null"/>
    /// when there is no message.
    /// </summary>
    private Func<string>? _messageText;

    /// <summary>
    /// Initializes a new instance of the <see cref="AddAssetViewModel"/> class.
    /// </summary>
    /// <param name="settings">
    /// The settings store.
    /// </param>
    /// <param name="market">
    /// The market data service.
    /// </param>
    /// <param name="router">
    /// The provider router.
    /// </param>
    /// <param name="ui">
    /// The dispatcher of the UI thread.
    /// </param>
    /// <param name="time">
    /// The clock used for debouncing.
    /// </param>
    /// <param name="logger">
    /// The logger.
    /// </param>
    public AddAssetViewModel(
        SettingsManager settings,
        MarketDataService market,
        ProviderRouter router,
        IUiDispatcher ui,
        TimeProvider time,
        ILogger<AddAssetViewModel> logger)
        : base(ui)
    {
        _settings = settings;
        _market = market;
        _router = router;
        _time = time;
        _logger = logger;
        ShowTitle(() => Loc.Get("Add_Title"));
    }

    /// <inheritdoc />
    protected override void OnLanguageChanged()
    {
        Title = _titleText();
        Message = _messageText?.Invoke() ?? string.Empty;

        // The names changed with the language, and with them the order; the selection stays where it is.
        var sorted = OrderByName(AvailableProviders);
        for (var index = 0; index < sorted.Count; index++)
        {
            var current = AvailableProviders.IndexOf(sorted[index]);
            if (current != index)
            {
                AvailableProviders.Move(current, index);
            }
        }
    }

    /// <summary>
    /// Puts data sources in ascending order of the name the user sees.
    /// </summary>
    /// <param name="providers">
    /// The data sources.
    /// </param>
    /// <returns>
    /// The data sources in order.
    /// </returns>
    private static List<ProviderDescriptor> OrderByName(IEnumerable<ProviderDescriptor> providers) =>
        [.. providers.OrderBy(ProviderText.Name, StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>
    /// Raised when the page is finished (added, replaced or cancelled) and its window should be closed.
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// Raised when the alerts of an instrument were moved to another data source along with it, so that the user can be
    /// told that their price levels are those of the old source.
    /// </summary>
    public event EventHandler<AlertsMovedEventArgs>? AlertsMoved;

    /// <summary>
    /// Gets the selectable asset classes.
    /// </summary>
    public IReadOnlyList<AssetClass> AssetClasses { get; } = Enum.GetValues<AssetClass>();

    /// <summary>
    /// Gets the data sources that can serve the selected asset class, best first.
    /// </summary>
    public ObservableCollection<ProviderDescriptor> AvailableProviders { get; } = [];

    /// <summary>
    /// Gets the search results.
    /// </summary>
    public ObservableCollection<Asset> Results { get; } = [];

    /// <summary>
    /// Gets or sets the selected asset class.
    /// </summary>
    [ObservableProperty]
    public partial AssetClass SelectedAssetClass { get; set; } = AssetClass.Equity;

    /// <summary>
    /// Gets or sets the selected data source.
    /// </summary>
    [ObservableProperty]
    public partial ProviderDescriptor? SelectedProvider { get; set; }

    /// <summary>
    /// Gets or sets the search text.
    /// </summary>
    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether a search is running.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSearching { get; set; }

    /// <summary>
    /// Gets or sets the message shown below the search box, or an empty string.
    /// </summary>
    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the page title.
    /// </summary>
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the selected data source can search its catalog.
    /// </summary>
    [ObservableProperty]
    public partial bool CanSearch { get; set; }

    /// <summary>
    /// Gets a value indicating whether the asset class can be changed (not when re-targeting an instrument).
    /// </summary>
    public bool CanChangeClass => _replacing is null;

    /// <summary>
    /// Shows a page title that follows the language.
    /// </summary>
    /// <param name="text">
    /// Builds the title in the active language.
    /// </param>
    private void ShowTitle(Func<string> text)
    {
        _titleText = text;
        Title = text();
    }

    /// <summary>
    /// Shows a message that follows the language, or clears it.
    /// </summary>
    /// <param name="text">
    /// Builds the message in the active language, or <see langword="null"/> for no message.
    /// </param>
    private void ShowMessage(Func<string>? text)
    {
        _messageText = text;
        Message = text?.Invoke() ?? string.Empty;
    }

    /// <summary>
    /// Prepares the page for adding a new instrument.
    /// </summary>
    public void BeginAdd()
    {
        _replacing = null;
        ShowTitle(() => Loc.Get("Add_Title"));
        Start(preferredClass: SelectedAssetClass, query: string.Empty, avoidProviderId: null);
    }

    /// <summary>
    /// Prepares the page for moving an existing instrument to another data source.
    /// </summary>
    /// <param name="asset">
    /// The instrument to re-target.
    /// </param>
    public void BeginReplace(Asset asset)
    {
        _replacing = asset;
        ShowTitle(() => Loc.Get("Add_ChangeSourceTitle", asset.Symbol));
        Start(asset.AssetClass, asset.DisplayName, asset.ProviderId);
    }

    /// <summary>
    /// Adds (or re-targets to) the chosen instrument and finishes the page.
    /// </summary>
    /// <param name="asset">
    /// The instrument to add.
    /// </param>
    /// <returns>
    /// A task that completes once the watchlist is saved.
    /// </returns>
    [RelayCommand]
    public async Task AddAsync(Asset? asset)
    {
        if (asset is null)
        {
            return;
        }

        var replacing = _replacing;
        var duplicate = _settings.Current.Watchlist.Any(e => e.ProviderId == asset.ProviderId && e.Symbol == asset.Symbol);
        if (duplicate && replacing is null)
        {
            ShowMessage(() => Loc.Get("Add_AlreadyOnList", asset.Symbol));
            return;
        }

        // An instrument has at most one alert per condition: alerts that would clash with those of the new source are not
        // merged or dropped on their own, the user deletes the ones to give up.
        if (replacing is not null
            && AlertMigration.ConditionsInConflict(_settings.Current.Alerts, replacing.Id, asset.Id) is { Count: > 0 } clash)
        {
            ShowMessage(() => Loc.Get("Add_AlertsConflict", asset.Symbol, ProviderNameOf(replacing.ProviderId), ProviderNameOf(asset.ProviderId), string.Join(", ", clash.Select(c => EnumLabel.Of(c)))));
            return;
        }

        if (replacing is null || replacing.Id != asset.Id)
        {
            var moved = 0;
            await _settings.UpdateAsync(s =>
            {
                moved = 0;
                var entry = WatchlistEntry.From(asset);
                s.Watchlist.RemoveAll(e => e.ProviderId == asset.ProviderId && e.Symbol == asset.Symbol);
                var index = replacing is null
                    ? -1
                    : s.Watchlist.FindIndex(e => e.ProviderId == replacing.ProviderId && e.Symbol == replacing.Symbol);
                if (index < 0)
                {
                    s.Watchlist.Add(entry);
                }
                else
                {
                    // Changing the data source keeps the instrument where the user put it, group included, and its alerts.
                    entry.GroupId = s.Watchlist[index].GroupId;
                    entry.CopyHoldingFrom(s.Watchlist[index]);
                    s.Watchlist[index] = entry;
                    moved = AlertMigration.Move(s.Alerts, replacing!.Id, asset.Id);
                    TrayAssetSelection.Replace(s.General.TrayAssets, TrayAssetSelection.Key(replacing), TrayAssetSelection.Key(asset));
                }
            });

            if (moved > 0)
            {
                AlertsMoved?.Invoke(this, new AlertsMovedEventArgs(asset.Symbol, ProviderNameOf(asset.ProviderId), moved));
            }
        }

        StopSearch();
        Completed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Gets the name of a data source in the language of the interface.
    /// </summary>
    /// <param name="providerId">
    /// The id of the data source.
    /// </param>
    /// <returns>
    /// The name, or the id when the data source is not known.
    /// </returns>
    private string ProviderNameOf(string providerId) =>
        AvailableProviders.FirstOrDefault(d => d.Id == providerId) is { } source ? ProviderText.Name(source) : providerId;

    /// <summary>
    /// Adds the typed text as a symbol for data sources that cannot search.
    /// </summary>
    /// <returns>
    /// A task that completes once the watchlist is saved.
    /// </returns>
    [RelayCommand]
    public Task AddTypedAsync()
    {
        var text = Query.Trim();
        if (text.Length == 0 || SelectedProvider is null)
        {
            return Task.CompletedTask;
        }

        return AddAsync(new Asset(SelectedProvider.Id, text.ToUpperInvariant(), text.ToUpperInvariant(), SelectedAssetClass));
    }

    /// <summary>
    /// Leaves the page without changes.
    /// </summary>
    [RelayCommand]
    public void Cancel()
    {
        StopSearch();
        Completed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Cancels the search that is under way, so that it does not finish after the page has closed.
    /// </summary>
    private void StopSearch() => _searchCts?.Cancel();

    /// <summary>
    /// Refreshes the provider list and restarts the search when the asset class changes.
    /// </summary>
    /// <param name="value">
    /// The new asset class.
    /// </param>
    partial void OnSelectedAssetClassChanged(AssetClass value)
    {
        if (_resetting)
        {
            return;
        }

        LoadProviders(value, avoidProviderId: null);
        ScheduleSearch();
    }

    /// <summary>
    /// Restarts the search when the data source changes.
    /// </summary>
    /// <param name="value">
    /// The new data source.
    /// </param>
    partial void OnSelectedProviderChanged(ProviderDescriptor? value)
    {
        if (!_resetting)
        {
            ScheduleSearch();
        }
    }

    /// <summary>
    /// Restarts the search when the text changes.
    /// </summary>
    /// <param name="value">
    /// The new text.
    /// </param>
    partial void OnQueryChanged(string value)
    {
        if (!_resetting)
        {
            ScheduleSearch();
        }
    }

    /// <summary>
    /// Resets the page and starts a search for the initial query.
    /// </summary>
    /// <param name="preferredClass">
    /// The asset class to preselect.
    /// </param>
    /// <param name="query">
    /// The initial search text.
    /// </param>
    /// <param name="avoidProviderId">
    /// A provider that should not be preselected when an alternative exists.
    /// </param>
    private void Start(AssetClass preferredClass, string query, string? avoidProviderId)
    {
        _resetting = true;
        try
        {
            Results.Clear();
            ShowMessage(null);
            SelectedAssetClass = preferredClass;
            LoadProviders(preferredClass, avoidProviderId);
            Query = query;
        }
        finally
        {
            _resetting = false;
        }

        OnPropertyChanged(nameof(CanChangeClass));
        ScheduleSearch();
    }

    /// <summary>
    /// Fills the provider list for an asset class and preselects the best one.
    /// </summary>
    /// <param name="assetClass">
    /// The asset class.
    /// </param>
    /// <param name="avoidProviderId">
    /// A provider that should not be preselected when an alternative exists.
    /// </param>
    private void LoadProviders(AssetClass assetClass, string? avoidProviderId)
    {
        var providers = OrderByName(_router.GetProviders(assetClass, _settings.Current));
        AvailableProviders.Clear();
        foreach (var provider in providers)
        {
            AvailableProviders.Add(provider);
        }

        SelectedProvider = providers.FirstOrDefault(p => p.Id != avoidProviderId) ?? providers.FirstOrDefault();
    }

    /// <summary>
    /// Starts a debounced search for the current inputs, cancelling the previous one.
    /// </summary>
    private void ScheduleSearch()
    {
        _searchCts?.Cancel();
        var cts = new CancellationTokenSource();
        _searchCts = cts;
        _ = SearchAsync(cts.Token);
    }

    /// <summary>
    /// Runs the search after the debounce delay and shows the results.
    /// </summary>
    /// <param name="cancellationToken">
    /// A token cancelled when newer input supersedes this search.
    /// </param>
    /// <returns>
    /// A task that completes when the search finished or was superseded.
    /// </returns>
    private async Task SearchAsync(CancellationToken cancellationToken)
    {
        var provider = SelectedProvider;
        var query = Query.Trim();
        var assetClass = SelectedAssetClass;

        // A search that was replaced leaves the bar on for this one to turn off, which it may never do below.
        IsSearching = false;
        Results.Clear();
        ShowMessage(null);
        CanSearch = provider is not null && _market.SupportsSearch(provider.Id);

        if (provider is null)
        {
            ShowMessage(() => Loc.Get("Add_NoSourceEnabled"));
            return;
        }

        if (query.Length == 0)
        {
            var canSearch = CanSearch;
            ShowMessage(() => canSearch ? Loc.Get("Add_TypeToSearch") : Loc.Get("Add_TypeSymbol", ProviderText.Name(provider)));
            return;
        }

        if (!CanSearch)
        {
            ShowMessage(() => Loc.Get("Add_CannotSearch", ProviderText.Name(provider), query.ToUpperInvariant()));
            return;
        }

        try
        {
            await Task.Delay(SearchDelay, _time, cancellationToken);
            IsSearching = true;
            var found = await _market.SearchAsync(provider.Id, query, assetClass, cancellationToken);

            // A provider that ignores the token, for example one answering from a cache, must not show stale results.
            cancellationToken.ThrowIfCancellationRequested();
            Results.Clear();
            foreach (var asset in found)
            {
                Results.Add(asset);
            }

            var none = found.Count == 0;
            ShowMessage(none ? () => Loc.Get("Add_NoMatches") : null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Replaced by a newer search, or the page closed.
            return;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Nobody awaits this task, so whatever a provider throws, a timeout (a cancellation that nobody asked for)
            // included, ends here as a message instead of an unobserved fault.
            _logger.LogWarning(ex, "Search on {Provider} failed", provider.Id);
            var detail = ex.Message;
            ShowMessage(() => Loc.Get("Add_SearchFailed", detail));
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                IsSearching = false;
            }
        }
    }
}
