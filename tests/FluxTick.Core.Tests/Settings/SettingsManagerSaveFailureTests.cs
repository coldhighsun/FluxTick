using FluxTick.Core.Application;
using Microsoft.Extensions.Logging.Abstractions;

namespace FluxTick.Core.Tests;

/// <summary>
/// Tests of how <see cref="SettingsManager"/> treats a save that fails.
/// </summary>
public sealed class SettingsManagerSaveFailureTests
{
    /// <summary>
    /// Verifies a save that fails for a reason other than the disk does not fault the caller, so that a change whose caller
    /// does not wait for it leaves no unobserved fault, and the change stays in effect for the run.
    /// </summary>
    /// <returns>
    /// A task that completes when the test is done.
    /// </returns>
    [Fact]
    public async Task UpdateAsync_StoreThrowsOtherThanIo_DoesNotFaultAndKeepsTheChange()
    {
        var store = new ThrowingStore();
        var manager = new SettingsManager(store, NullLogger<SettingsManager>.Instance);
        await manager.LoadAsync(new AppSettings());
        store.Armed = true;

        await manager.UpdateAsync(s => s.Updates.AutoCheck = false);

        manager.Current.Updates.AutoCheck.Should().BeFalse();
    }

    /// <summary>
    /// Verifies a run of failed saves is announced once, and again after a save worked in between.
    /// </summary>
    /// <returns>
    /// A task that completes when the test is done.
    /// </returns>
    [Fact]
    public async Task UpdateAsync_SaveFailsRepeatedly_RaisesSaveFailedOncePerRun()
    {
        var store = new ThrowingStore();
        var manager = new SettingsManager(store, NullLogger<SettingsManager>.Instance);
        await manager.LoadAsync(new AppSettings());
        var raised = 0;
        manager.SaveFailed += (_, _) => raised++;
        store.Armed = true;

        await manager.UpdateAsync(s => s.Updates.AutoCheck = false);
        await manager.UpdateAsync(s => s.Updates.AutoCheck = true);
        raised.Should().Be(1);

        store.Armed = false;
        await manager.UpdateAsync(s => s.Updates.AutoCheck = false);
        store.Armed = true;
        await manager.UpdateAsync(s => s.Updates.AutoCheck = true);

        raised.Should().Be(2);
    }

    /// <summary>
    /// A store whose saves fail with an exception that is neither an I/O nor an access error.
    /// </summary>
    private sealed class ThrowingStore : ISettingsStore
    {
        /// <summary>
        /// Gets or sets a value indicating whether saves fail; loading saves the defaults once, which must work.
        /// </summary>
        public bool Armed { get; set; }

        /// <inheritdoc />
        public Task<AppSettings?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult<AppSettings?>(null);

        /// <inheritdoc />
        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default) =>
            Armed ? throw new InvalidOperationException("The secret could not be protected.") : Task.CompletedTask;
    }
}
