using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;

namespace FluxTick.Core.Application;

/// <summary>
/// Abstraction over where application settings are persisted.
/// </summary>
public interface ISettingsStore
{
    /// <summary>
    /// Loads the persisted settings.
    /// </summary>
    /// <param name="cancellationToken">
    /// A token to cancel the operation.
    /// </param>
    /// <returns>
    /// The settings, or <see langword="null"/> when nothing usable is stored.
    /// </returns>
    Task<AppSettings?> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists settings.
    /// </summary>
    /// <param name="settings">
    /// The settings to store.
    /// </param>
    /// <param name="cancellationToken">
    /// A token to cancel the operation.
    /// </param>
    /// <returns>
    /// A task that completes once the settings are stored.
    /// </returns>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}

/// <summary>
/// Holds the current settings, notifies listeners about changes and persists them.
/// </summary>
/// <param name="store">
/// The backing store.
/// </param>
/// <param name="logger">
/// The logger.
/// </param>
/// <param name="timeProvider">
/// The clock; the system clock when none is given.
/// </param>
public sealed class SettingsManager(ISettingsStore store, ILogger<SettingsManager> logger, TimeProvider? timeProvider = null)
{
    /// <summary>
    /// Serializes updates and saves.
    /// </summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// The current immutable-by-convention settings instance.
    /// </summary>
    private AppSettings _current = new();

    /// <summary>
    /// Whether the stored settings could not be read, so that nothing may be saved over them yet.
    /// </summary>
    private volatile bool _loadFailed;

    /// <summary>
    /// Whether the latest save failed, so that <see cref="SaveFailed"/> is raised once for a run of failures.
    /// </summary>
    private volatile bool _saveFailed;

    /// <summary>
    /// How long to wait after a failed attempt before the stored settings are read again.
    /// </summary>
    private static readonly TimeSpan RecoveryInterval = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The time from which the stored settings may be read again.
    /// </summary>
    private DateTimeOffset _nextRecovery;

    /// <summary>
    /// The clock that times the recovery attempts.
    /// </summary>
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    /// <summary>
    /// Gets a value indicating whether the stored settings could not be read, so that the defaults are in use and changes
    /// are not saved until the file can be read.
    /// </summary>
    public bool StoredSettingsUnreadable => _loadFailed;

    /// <summary>
    /// Gets the current settings. Treat the instance as read-only; use <see cref="UpdateAsync"/> to change it.
    /// </summary>
    public AppSettings Current => Volatile.Read(ref _current);

    /// <summary>
    /// Raised after the settings changed. May be raised on any thread.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Raised when a change could not be saved, once for a run of failures: it is raised again only after a save worked in
    /// between. The change stays in effect until the app ends. May be raised on any thread.
    /// </summary>
    public event EventHandler? SaveFailed;

    /// <summary>
    /// Loads the persisted settings, or adopts a fallback when nothing is stored.
    /// </summary>
    /// <param name="fallback">
    /// The settings for a first run.
    /// </param>
    /// <param name="cancellationToken">
    /// A token to cancel the operation.
    /// </param>
    /// <returns>
    /// A task that completes once the settings are loaded.
    /// </returns>
    public async Task LoadAsync(AppSettings fallback, CancellationToken cancellationToken = default)
    {
        AppSettings? loaded;
        try
        {
            loaded = await store.LoadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The file exists but cannot be read. Saving the fallback now would replace the user's settings with
            // defaults, so the fallback is only used in memory until the file can be read again; see TryUpdateAsync.
            logger.LogError(ex, "Settings could not be read; using defaults without saving them");
            fallback.Normalize();
            Volatile.Write(ref _current, fallback);
            _loadFailed = true;
            return;
        }

        var adopted = loaded ?? fallback;
        var normalized = adopted.Normalize();
        logger.LogInformation(
            "Settings {Source}{Normalized}",
            loaded is null ? "not found, using the defaults of a first run" : "loaded",
            normalized ? " and normalized" : string.Empty);
        Volatile.Write(ref _current, adopted);
        if (loaded is null || normalized)
        {
            try
            {
                await store.SaveAsync(Current, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogError(ex, "Failed to save settings");
            }
        }
    }

    /// <summary>
    /// Applies a change to a copy of the settings, publishes it and persists it.
    /// </summary>
    /// <param name="mutate">
    /// The change to apply to the copy.
    /// </param>
    /// <param name="cancellationToken">
    /// A token to cancel the operation.
    /// </param>
    /// <returns>
    /// A task that completes once the change is published and saved.
    /// </returns>
    public Task UpdateAsync(Action<AppSettings> mutate, CancellationToken cancellationToken = default) =>
        TryUpdateAsync(
            next =>
            {
                mutate(next);
                return true;
            },
            cancellationToken);

    /// <summary>
    /// Waits until the changes that are being saved at this moment are saved, also those whose caller does not wait for
    /// them. Changes made after the call are not waited for.
    /// </summary>
    /// <returns>
    /// A task that completes once the changes that were under way are saved.
    /// </returns>
    public async Task WhenIdleAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        _gate.Release();
    }

    /// <summary>
    /// Applies a change to a copy of the settings and, when it changed something, publishes and persists it. A change
    /// that finds nothing to do costs neither a save nor a notification.
    /// </summary>
    /// <param name="mutate">
    /// The change to apply to the copy; it returns <see langword="false"/> when it left the copy as it was.
    /// </param>
    /// <param name="cancellationToken">
    /// A token to cancel the operation.
    /// </param>
    /// <returns>
    /// A task that completes once the change is published and saved, with <see langword="true"/> when there was a change.
    /// </returns>
    public async Task<bool> TryUpdateAsync(Func<AppSettings, bool> mutate, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_loadFailed && _time.GetUtcNow() >= _nextRecovery)
            {
                await TryRecoverAsync(cancellationToken).ConfigureAwait(false);
            }

            var before = Current;
            var next = before.Clone();
            if (!mutate(next))
            {
                return false;
            }

            next.Normalize();
            Volatile.Write(ref _current, next);
            try
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                // A failing listener must not keep the change from being saved.
                logger.LogError(ex, "A listener of the settings change failed");
            }

            if (_loadFailed)
            {
                // The stored settings were never read; writing now would replace them with the defaults.
                return true;
            }

            try
            {
                await store.SaveAsync(next, cancellationToken).ConfigureAwait(false);
                _saveFailed = false;
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("Settings changed and saved: {Changes}", DescribeChanges(before, next));
                }
            }
            catch (Exception ex) when (ex is not (OperationCanceledException or OutOfMemoryException))
            {
                // The change is in effect for this run whatever stopped the save: a locked or full disk, or a failing
                // serializer or secret protector. Callers that do not wait for the save would leave the fault unobserved.
                logger.LogError(ex, "Failed to save settings");
                if (!_saveFailed)
                {
                    _saveFailed = true;
                    RaiseSaveFailed();
                }
            }

            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Raises <see cref="SaveFailed"/>. A failing listener must not turn a change that is in effect into a failed call.
    /// </summary>
    private void RaiseSaveFailed()
    {
        try
        {
            SaveFailed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A listener of the failed settings save failed");
        }
    }

    /// <summary>
    /// Names what a change altered, for the log: the paths of the settings that differ, such as <c>window.x</c> or
    /// <c>watchlist</c>, as in the settings file, two levels deep at most. Only paths are named, never values, as the
    /// options of a data source may hold a secret.
    /// </summary>
    /// <param name="before">
    /// The settings before the change.
    /// </param>
    /// <param name="after">
    /// The settings after the change.
    /// </param>
    /// <returns>
    /// The paths separated by commas, or a note when nothing differs or the settings cannot be compared.
    /// </returns>
    internal static string DescribeChanges(AppSettings before, AppSettings after)
    {
        try
        {
            var paths = new List<string>();
            CollectChanges(
                JsonSerializer.SerializeToNode(before, AppSettings.JsonOptions),
                JsonSerializer.SerializeToNode(after, AppSettings.JsonOptions),
                string.Empty,
                0,
                paths);
            return paths.Count > 0 ? string.Join(", ", paths) : "(normalized only)";
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
        {
            return "(could not compare)";
        }
    }

    /// <summary>
    /// Adds the paths where two settings trees differ. Objects are compared property by property down to two levels;
    /// anything deeper, and every list, is compared as a whole.
    /// </summary>
    /// <param name="before">
    /// The node before the change.
    /// </param>
    /// <param name="after">
    /// The node after the change.
    /// </param>
    /// <param name="path">
    /// The path of the nodes.
    /// </param>
    /// <param name="depth">
    /// How many levels of objects lie above the nodes.
    /// </param>
    /// <param name="paths">
    /// Receives the paths that differ.
    /// </param>
    private static void CollectChanges(JsonNode? before, JsonNode? after, string path, int depth, List<string> paths)
    {
        if (before is JsonObject left && after is JsonObject right && depth < 2)
        {
            foreach (var name in left.Select(p => p.Key).Union(right.Select(p => p.Key)))
            {
                left.TryGetPropertyValue(name, out var oldValue);
                right.TryGetPropertyValue(name, out var newValue);
                CollectChanges(oldValue, newValue, path.Length == 0 ? name : $"{path}.{name}", depth + 1, paths);
            }

            return;
        }

        if (!JsonNode.DeepEquals(before, after))
        {
            paths.Add(path);
        }
    }

    /// <summary>
    /// Reads the stored settings again after the first read failed, and adopts them when that works. Must be called
    /// while holding the gate.
    /// </summary>
    /// <param name="cancellationToken">
    /// A token to cancel the operation.
    /// </param>
    /// <returns>
    /// A task that completes when the attempt ended.
    /// </returns>
    private async Task TryRecoverAsync(CancellationToken cancellationToken)
    {
        try
        {
            var stored = await store.LoadAsync(cancellationToken).ConfigureAwait(false);
            if (stored is not null)
            {
                stored.Normalize();
                Volatile.Write(ref _current, stored);
            }

            // Without a stored file, the defaults are all there is, and they may be saved.
            _loadFailed = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Settings still cannot be read; the change is kept in memory only");

            // Reading retries for a moment, with the gate held; do not do that with every change.
            _nextRecovery = _time.GetUtcNow() + RecoveryInterval;
        }
    }
}
