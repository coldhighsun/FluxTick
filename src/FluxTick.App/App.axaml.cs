using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using FluxTick.Abstractions;
using FluxTick.App.Localization;
using FluxTick.App.Services;
using FluxTick.App.ViewModels;
using FluxTick.App.Views;
using FluxTick.Core.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FluxTick.App;

/// <summary>
/// The Avalonia application: wires up services, the main window and the tray icon.
/// </summary>
public sealed partial class App : Application
{
    /// <summary>
    /// The service provider, created on startup.
    /// </summary>
    private ServiceProvider? _services;

    /// <summary>
    /// The settings store.
    /// </summary>
    private SettingsManager? _settings;

    /// <summary>
    /// The main window.
    /// </summary>
    private MainWindow? _window;

    /// <summary>
    /// Saves the window geometry once it stops changing.
    /// </summary>
    private Debouncer? _geometrySave;

    /// <summary>
    /// The theme variant the up and down brushes were last built for, so an unchanged palette is not rebuilt.
    /// </summary>
    private ThemeVariant? _paletteVariant;

    /// <summary>
    /// Whether the up and down brushes were last built with red for gains.
    /// </summary>
    private bool _paletteRedUp;

    /// <summary>
    /// The font setting the interface text was last set from, so an unchanged font is not looked up again.
    /// </summary>
    private string? _fontSetting;

    /// <summary>
    /// Whether the interface text was last set up with the Traditional Chinese fallback font.
    /// </summary>
    private bool _fontTraditional;

    /// <summary>
    /// The tray menu entry that shows or hides the window.
    /// </summary>
    private NativeMenuItem? _trayToggle;

    /// <summary>
    /// The tray menu entry that exits the application.
    /// </summary>
    private NativeMenuItem? _trayExit;

    /// <summary>
    /// The tray menu entry that opens the settings.
    /// </summary>
    private NativeMenuItem? _traySettings;

    /// <summary>
    /// The tray menu entry that announces a newer release. It is part of the menu only while there is one.
    /// </summary>
    private NativeMenuItem? _trayUpdate;

    /// <summary>
    /// The update check.
    /// </summary>
    private UpdateService? _updates;

    /// <summary>
    /// The window that offers the newer version, while it is open.
    /// </summary>
    private UpdatePromptWindow? _updatePrompt;

    /// <summary>
    /// The popup that lists the watched instruments after the tray icon was clicked, or <see langword="null"/> until the
    /// first time it is needed.
    /// </summary>
    private TrayPopupWindow? _trayPopup;

    /// <summary>
    /// Writes the tooltip of the tray icon once a second at most: the total changes with every price, and the icon
    /// takes every new text from the system.
    /// </summary>
    private DispatcherTimer? _trayTooltipTimer;

    /// <summary>
    /// Tells a click on the tray icon from the first half of a double-click.
    /// </summary>
    private TrayClickInterpreter? _trayClicks;

    /// <summary>
    /// The icon in the macOS menu bar, which takes the place of Avalonia's tray icon there, or <see langword="null"/> where
    /// there is none.
    /// </summary>
    private MacStatusItem? _macStatusItem;

    /// <summary>
    /// Whether the Dock icon was last asked to show, or <see langword="null"/> before it was asked.
    /// </summary>
    private bool? _dockIconVisible;

    /// <summary>
    /// The listener for the boss key, or <see langword="null"/> where the platform has none.
    /// </summary>
    private IGlobalHotkey? _bossHotkey;

    /// <summary>
    /// The hotkey the settings asked for last.
    /// </summary>
    private readonly HotkeyRequest _bossRequest = new();

    /// <summary>
    /// The windows the boss key hid.
    /// </summary>
    private readonly BossKeyState<Window> _bossKey = new();

    /// <summary>
    /// Hides and restores the windows and the tray icon for the boss key, or <see langword="null"/> until it is first used.
    /// </summary>
    private BossKeyController<Window>? _bossController;

    /// <summary>
    /// Shows the notifications, or <see langword="null"/> until the alerts are set up.
    /// </summary>
    private AlertToastPresenter? _toasts;

    /// <summary>
    /// How many times the desktop was asked for a tray while there was none; the tray host may start after the app.
    /// </summary>
    private int _taskbarAttempts;

    /// <summary>
    /// The language setting that was applied last, so that settings changes that leave it alone cost nothing.
    /// </summary>
    private LanguageMode? _appliedLanguage;

    /// <summary>
    /// How long exiting waits for settings saves that are still running.
    /// </summary>
    private static readonly TimeSpan ExitSaveWait = TimeSpan.FromSeconds(5);

    /// <summary>
    /// How long after the popup closed by itself a click on the tray icon is taken as the one that closed it.
    /// </summary>
    private static readonly TimeSpan TrayReopenGuard = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// How many times the desktop is asked for a tray, a while apart, before the taskbar button stays for good.
    /// </summary>
    private const int TaskbarMaxAttempts = 10;

    /// <summary>
    /// How long to wait before asking the desktop for a tray again.
    /// </summary>
    private static readonly TimeSpan TaskbarRetryInterval = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets a value indicating whether the application is shutting down, so closing the window really closes it.
    /// </summary>
    public bool IsExiting { get; private set; }

    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>
    /// Writes exceptions that nothing handled to the log, so a crash or a lost background failure leaves a trace. One
    /// that left a UI thread callback is logged and then taken as handled, so it does not end the app.
    /// </summary>
    /// <param name="services">
    /// The service provider that holds the logger.
    /// </param>
    private static void LogUnhandledExceptions(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILogger<App>>();
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            logger.LogCritical(e.ExceptionObject as Exception, "Unhandled exception (terminating: {Terminating})", e.IsTerminating);

            // The log file is written in the background, and the process dies right after this.
            if (e.IsTerminating)
            {
                AppHost.FlushLogs();
            }
        };
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            // A callback posted to the UI thread that failed, such as one showing a price or applying a setting. The
            // app keeps running in the tray for days, so one such failure is logged instead of ending it.
            logger.LogError(e.Exception, "A UI callback failed");
            e.Handled = true;
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();

            // A background task that ended because its owner was disposed is expected, not an error.
            if (!e.Exception.Flatten().InnerExceptions.All(inner => inner is OperationCanceledException))
            {
                logger.LogError(e.Exception, "A task failed and nobody observed it");
            }
        };
    }

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var demo = desktop.Args?.Contains("--demo", StringComparer.OrdinalIgnoreCase) == true;
            _services = AppHost.Build(demo);
            LogUnhandledExceptions(_services);
            _settings = _services.GetRequiredService<SettingsManager>();
            _geometrySave = new Debouncer(TimeSpan.FromMilliseconds(600), TimeProvider.System);

            Task.Run(() => _settings.LoadAsync(DefaultSettings.Create(demo))).GetAwaiter().GetResult();
            CleanUpOptionsAtDefault(_services.GetRequiredService<ProviderRegistry>().Descriptors);

            RefreshAutoStartEntry();

            // The theme must be requested before the window exists, and before the ActualThemeVariantChanged
            // subscription below: the first ApplyPalette() then builds the brushes for the final variant once.
            CreateMacStatusItem();
            ApplyLanguage();
            ApplyTheme();
            ApplyFont();

            var viewModel = _services.GetRequiredService<MainViewModel>();
            _window = new MainWindow { DataContext = viewModel, Logger = _services.GetRequiredService<ILogger<MainWindow>>() };
            _window.RestoreGeometry(_settings.Current.Window);
            viewModel.Settings.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SettingsViewModel.IsRecordingBossKey))
                {
                    ApplyBossKey();
                }
            };
            viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.IsSettingsOpen))
                {
                    ApplyBossKey();
                }
            };
            ApplyTaskbarButton();
            _window.GeometryChanged += OnGeometryChanged;
            _window.SightChanged += (_, _) => ApplyToggleHeader();
            _window.FullScreenChanged += OnFullScreenChanged;
            _window.Closed += OnWindowClosed;

            // A window left at a screen edge opens there and hides itself, so it stays in reach as a thin strip instead of
            // being kept away from the screen altogether.
            var startHidden = TrayPolicy.StartHidden(_settings.Current.General, desktop.Args ?? [], () => HasTrayIcon);
            if (startHidden && _window.RestsAtDockEdge())
            {
                startHidden = false;
                _window.HideToTrayIfNotDocked();
            }

            if (startHidden)
            {
                ShowFromTrayLater(desktop, _window);
            }
            else
            {
                desktop.MainWindow = _window;
            }

            ActualThemeVariantChanged += (_, _) => ApplyPalette();
            _settings.Changed += (_, _) => Dispatcher.UIThread.Post(() =>
            {
                ApplyLanguage();
                ApplyTheme();
                ApplyFont();
                ApplyPalette();
                ApplyTrayAssets();
                ApplyBossKey();
                ApplyDockIcon();
            });
            ApplyPalette();

            desktop.Exit += (_, _) =>
            {
                IsExiting = true;
                _bossHotkey?.Dispose();

                _macStatusItem?.Dispose();

                // A move or resize in the last moments is still waiting for its quiet period; save it now.
                try
                {
                    _geometrySave?.FlushAsync().GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    // Nothing can be done about a failed save now, and the services below must still be shut down.
                    _services.GetService<ILogger<App>>()?.LogWarning(ex, "Could not save the window position on exit");
                }

                // A slider moved in the last moments is still waiting for its quiet period; save it now as well.
                try
                {
                    // Like the wait below, it must not keep the app from exiting when the save hangs.
                    if (_services.GetService<SettingsViewModel>()?.FlushPendingAsync().Wait(ExitSaveWait) == false)
                    {
                        _services.GetService<ILogger<App>>()?.LogWarning("The pending settings were still being saved on exit");
                    }
                }
                catch (Exception ex)
                {
                    _services.GetService<ILogger<App>>()?.LogWarning(ex, "Could not save the pending settings on exit");
                }

                // Changes saved without waiting for them, such as a switch flipped just before exiting, must reach the file
                // before the process ends. A save that hangs does not keep the app from exiting.
                try
                {
                    if (_settings?.WhenIdleAsync().Wait(ExitSaveWait) == false)
                    {
                        _services.GetService<ILogger<App>>()?.LogWarning("A settings save was still running on exit");
                    }
                }
                catch (Exception ex)
                {
                    _services.GetService<ILogger<App>>()?.LogWarning(ex, "Could not wait for the settings to be saved on exit");
                }

                _services.DisposeAsync().AsTask().GetAwaiter().GetResult();
            };

            if (Program.Instance is { } instance)
            {
                instance.Activated += (_, _) => Dispatcher.UIThread.Post(ActivateWindow);
                instance.StartListening();
            }

            // Opening the app again from Finder or Spotlight starts no second copy on macOS; the system asks the running one to
            // reopen, which is the way back to a window that is hidden while the Dock has no icon. The user went looking for
            // the app, so the Dock icon comes back, and the setting follows it to stay what the Dock shows.
            if (OperatingSystem.IsMacOS() && TryGetFeature(typeof(IActivatableLifetime)) is IActivatableLifetime activatable)
            {
                activatable.Activated += (_, e) =>
                {
                    if (e.Kind == ActivationKind.Reopen)
                    {
                        Dispatcher.UIThread.Post(() =>
                        {
                            _ = _settings.UpdateAsync(settings => settings.General.ShowDockIcon = true);
                            ActivateWindow();
                        });
                    }
                };
            }

            _updates = _services.GetRequiredService<UpdateService>();
            _updates.Changed += (_, _) => Dispatcher.UIThread.Post(ApplyUpdateTray);
            _updates.UpdateFound += (_, _) => Dispatcher.UIThread.Post(() => _bossKey.RunOrDefer("update", ShowUpdatePrompt));

            // The installer ends this process without its shutdown, so what is still waiting to be saved is saved first.
            _updates.PrepareForInstallAsync = InstallPreparation.Create(_geometrySave, _settings);
            _updates.Start();

            // The alerts watch the prices whether or not a window shows them, so the notifications are not tied to one.
            var toasts = new AlertToastPresenter(ActivateWindow);
            _toasts = toasts;

            // After the notifications exist, so that a key another program holds is reported from the first start.
            ApplyBossKey();
            var alerts = _services.GetRequiredService<AlertService>();
            var alertSound = new AlertSoundGate(_settings, _services.GetRequiredService<IAlertSoundPlayer>());
            alerts.AlertTriggered += (_, e) => Dispatcher.UIThread.Post(() =>
            {
                viewModel.FlashAlert(e);

                // A notification would give away that the app is running, and the boss key is meant to hide just that; it
                // shows when the windows are back. So does the sound.
                _bossKey.RunOrDefer(e.Rule.Id, () =>
                {
                    toasts.Show(e);
                    alertSound.OnAlertShown();
                });
            });
            alerts.Start();

            // The defaults are in use and nothing is saved, which the user would otherwise only find out by losing changes.
            if (_settings.StoredSettingsUnreadable)
            {
                Dispatcher.UIThread.Post(() =>
                    toasts.Show(Loc.Get("Settings_ReadFailedTitle"), Loc.Get("Settings_ReadFailedBody")));
            }

            // A change that could not be saved is in effect until the app ends; without a word it would be lost at the next start.
            _settings.SaveFailed += (_, _) => Dispatcher.UIThread.Post(() =>
                toasts.Show(Loc.Get("Settings_SaveFailedTitle"), Loc.Get("Settings_SaveFailedBody")));

            // The alerts of an instrument go along when its data source is changed, with the price levels they had.
            viewModel.AddAsset.AlertsMoved += (_, e) => Dispatcher.UIThread.Post(() =>
                toasts.Show(Loc.Get("Alert_MovedTitle", e.ProviderName), Loc.Get("Alert_MovedBody", e.Count, e.Symbol)));

            _ = StartAsync(viewModel, desktop.Args ?? []);
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Gets a value indicating whether closing the main window hides it to the tray. It does unless the user turned that
    /// off, and always when there is no tray icon to bring the window back from.
    /// </summary>
    public bool CloseToTray => _settings is null || TrayPolicy.CloseHidesWindow(_settings.Current.General, () => HasTrayIcon);

    /// <summary>
    /// Gets a value indicating whether the tray icon exists and the desktop shows it.
    /// </summary>
    private bool HasTrayIcon => IsTrayIconDefined && TrayAvailability.DetectRecent();

    /// <summary>
    /// Gets a value indicating whether the application defines a tray icon, whether or not the desktop shows it.
    /// </summary>
    private bool IsTrayIconDefined => TrayIcon.GetIcons(this) is { Count: > 0 };

    /// <summary>
    /// Starts without showing the window: the app runs without a main window until the window is first shown from the
    /// tray, and only then becomes the main window that ends the app when it closes.
    /// </summary>
    /// <param name="desktop">
    /// The desktop lifetime.
    /// </param>
    /// <param name="window">
    /// The main window.
    /// </param>
    private static void ShowFromTrayLater(IClassicDesktopStyleApplicationLifetime desktop, MainWindow window)
    {
        desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        void OnOpened(object? sender, EventArgs e)
        {
            window.Opened -= OnOpened;
            desktop.MainWindow = window;
            desktop.ShutdownMode = ShutdownMode.OnLastWindowClose;
        }

        window.Opened += OnOpened;
    }

    /// <summary>
    /// Points an existing start at sign-in entry at this executable when it names another file, which happens when the app
    /// was moved or another copy registered itself. A missing entry is left as it is.
    /// </summary>
    private void RefreshAutoStartEntry()
    {
        try
        {
            _services!.GetRequiredService<IAutoStartService>().RepairIfMoved();
        }
        catch (Exception)
        {
            // The service has logged the reason; starting the app does not depend on it.
        }
    }

    /// <summary>
    /// Writes the tooltip of the tray icon soon, and once a second at most.
    /// </summary>
    private void ScheduleTrayTooltip()
    {
        if (_trayTooltipTimer is { IsEnabled: true })
        {
            return;
        }

        _trayTooltipTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _trayTooltipTimer.Tick -= OnTrayTooltipTick;
        _trayTooltipTimer.Tick += OnTrayTooltipTick;
        _trayTooltipTimer.Start();
    }

    /// <summary>
    /// Writes the tooltip of the tray icon and waits for the next change.
    /// </summary>
    /// <param name="sender">
    /// The timer.
    /// </param>
    /// <param name="e">
    /// The event data.
    /// </param>
    private void OnTrayTooltipTick(object? sender, EventArgs e)
    {
        _trayTooltipTimer?.Stop();
        if (TrayIcon.GetIcons(this)?.FirstOrDefault() is { } icon)
        {
            icon.ToolTipText = TrayTooltip();
        }

        _macStatusItem?.SetToolTip(TrayTooltip());
    }

    /// <summary>
    /// Puts the icon in the macOS menu bar, which tells when it is clicked, and hides Avalonia's tray icon, which does
    /// not. Where the item cannot be made, Avalonia's icon stays with its menu.
    /// </summary>
    private void CreateMacStatusItem()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }

        // Status items share the visibility AppKit remembers for them, so Avalonia's icon is hidden before the own one is
        // made, and the own one is then shown explicitly: it would otherwise inherit the hidden state.
        SetAvaloniaTrayVisible(false);
        try
        {
            using var stream = AssetLoader.Open(new Uri("avares://FluxTick/Assets/fluxtick.png"));
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            _macStatusItem = MacStatusItem.TryCreate(memory.ToArray(), TrayTooltip(), () => Dispatcher.UIThread.Post(() => OnTrayClicked(this, EventArgs.Empty)));
        }
        catch (Exception ex)
        {
            _services?.GetService<ILogger<App>>()?.LogWarning(ex, "Could not put the icon in the menu bar");
        }

        _services?.GetService<ILogger<App>>()?.LogInformation("Menu bar icon: {State}", _macStatusItem is null ? "Avalonia tray icon" : "own status item");
        if (_macStatusItem is null)
        {
            SetAvaloniaTrayVisible(true);
            return;
        }

        _macStatusItem.SetVisible(true);

        ApplyDockIcon();
    }

    /// <summary>
    /// Shows or removes the Dock icon as the settings say. It is only removed while the menu bar icon is the app's own,
    /// as it brings the window back; with Avalonia's icon the Dock stays the way in.
    /// </summary>
    private void ApplyDockIcon()
    {
        if (_settings is null || _macStatusItem is null)
        {
            return;
        }

        // Settings change for many reasons; the policy is only sent when the answer to this one did.
        var visible = _settings.Current.General.ShowDockIcon;
        if (_dockIconVisible == visible)
        {
            return;
        }

        _dockIconVisible = visible;
        MacDockIcon.SetVisible(visible);
    }

    /// <summary>
    /// Shows or hides Avalonia's tray icon.
    /// </summary>
    /// <param name="visible">
    /// Whether the icon shows.
    /// </param>
    private void SetAvaloniaTrayVisible(bool visible)
    {
        foreach (var icon in TrayIcon.GetIcons(this) ?? [])
        {
            icon.IsVisible = visible;
        }
    }

    /// <summary>
    /// Starts the view model and honors the developer option <c>--page=add|settings|about</c>, which opens that page on startup.
    /// </summary>
    /// <param name="viewModel">
    /// The main view model.
    /// </param>
    /// <param name="args">
    /// The command line arguments.
    /// </param>
    /// <returns>
    /// A task that completes once startup finished.
    /// </returns>
    private async Task StartAsync(MainViewModel viewModel, string[] args)
    {
        _services!.GetRequiredService<ExchangeRateService>().Start();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.PortfolioText))
            {
                ScheduleTrayTooltip();
            }
        };
        await viewModel.InitializeAsync();

        // A window saved wider than its cards need (by an older version, say) loses its empty space at the right.
        _window?.NarrowCardsOnStartup();

        // The total of the first prices may have been worked out before anything listened; show it on the icon too.
        ScheduleTrayTooltip();
        var page = args.FirstOrDefault(a => a.StartsWith("--page=", StringComparison.OrdinalIgnoreCase))?["--page=".Length..];
        Dispatcher.UIThread.Post(() =>
        {
            switch (page?.ToLowerInvariant())
            {
                case "add":
                    viewModel.ShowAdd();
                    break;
                case "settings":
                    viewModel.ShowSettings();
                    break;
                case "about":
                    viewModel.ShowSettings(SettingsTab.About);
                    break;
            }
        });
    }

    /// <summary>
    /// Removes explicit option values that equal the default, which earlier versions wrote for every option,
    /// so the settings file only holds real customisations. Does nothing, and saves nothing, when there are none.
    /// </summary>
    /// <param name="descriptors">
    /// The descriptors of the available providers.
    /// </param>
    private void CleanUpOptionsAtDefault(IReadOnlyList<ProviderDescriptor> descriptors)
    {
        Task.Run(() => _settings!.TryUpdateAsync(s => ProviderOptionCleanup.DropOptionsAtDefault(s, descriptors))).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Switches the interface to the configured language, and renames the tray entries to match.
    /// </summary>
    private void ApplyLanguage()
    {
        if (_settings is null)
        {
            return;
        }

        var language = _settings.Current.Appearance.Language;
        if (language == _appliedLanguage)
        {
            return;
        }

        _appliedLanguage = language;
        Loc.Instance.Apply(language, PlatformSettings?.PreferredApplicationLanguage);
        if (TrayIcon.GetIcons(this)?.FirstOrDefault() is { } tray)
        {
            tray.ToolTipText = TrayTooltip();
            _macStatusItem?.SetToolTip(TrayTooltip());
            if (!TrayMenuAvailability.HasNativeMenu)
            {
                // Without a menu the entries are in the tray popup, because a menu would swallow the click on the icon.
                return;
            }

            if (_trayToggle is null || _traySettings is null || _trayExit is null)
            {
                _trayToggle = new NativeMenuItem();
                _traySettings = new NativeMenuItem();
                _trayExit = new NativeMenuItem();
                _trayToggle.Click += OnToggleWindow;
                _traySettings.Click += OnTraySettingsClicked;
                _trayExit.Click += OnExit;
                var menu = new NativeMenu();
                menu.Items.Add(_trayToggle);
                menu.Items.Add(_traySettings);
                menu.Items.Add(new NativeMenuItemSeparator());
                menu.Items.Add(_trayExit);

                // The entry names what it will do, which depends on whether the window is in sight; it is kept current
                // when that changes, and checked again as the menu opens.
                menu.Opening += (_, _) => ApplyToggleHeader();
                tray.Menu = menu;
            }

            ApplyToggleHeader();
            _traySettings.Header = Loc.Get("Tray_Settings");
            _trayExit.Header = Loc.Get("Tray_Exit");
            ApplyUpdateTray();
        }
    }

    /// <summary>
    /// Ends the tray popup with the main window: it is a window too, and the app only ends when the last window is closed.
    /// </summary>
    /// <param name="sender">
    /// The main window.
    /// </param>
    /// <param name="e">
    /// The event data.
    /// </param>
    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _trayPopup?.Close();
    }

    /// <summary>
    /// Creates the tray popup on first use.
    /// </summary>
    /// <returns>
    /// The popup.
    /// </returns>
    private TrayPopupWindow EnsureTrayPopup()
    {
        if (_trayPopup is null)
        {
            _trayPopup = new TrayPopupWindow { DataContext = new TrayPopupViewModel(_services!.GetRequiredService<MainViewModel>().Rows, _services!.GetRequiredService<MainViewModel>()) };
            _trayPopup.Dismissed += (_, _) => _trayClicks?.NotifyDismissed();
            _trayPopup.ShowWindowRequested += OnToggleWindow;
            _trayPopup.SettingsRequested += OnTraySettingsClicked;
            _trayPopup.ExitRequested += OnExit;
            ApplyTrayAssets();
        }

        return _trayPopup;
    }

    /// <summary>
    /// Names the show or hide entry of the tray menu after what it does now.
    /// </summary>
    private void ApplyToggleHeader()
    {
        if (_trayToggle is not null)
        {
            _trayToggle.Header = Loc.Get(_window is { IsOutOfSight: false } ? "Tray_Hide" : "Tray_Show");
        }
    }

    /// <summary>
    /// Opens the tray popup next to the pointer, which is on the tray icon right after the click.
    /// </summary>
    /// <returns>
    /// <see langword="false"/> when the pointer position is not known, so the popup has nowhere to go.
    /// </returns>
    private bool ShowTrayList()
    {
        if (!TrayCursor.TryGetPosition(_window?.Screens, out var cursor))
        {
            _services?.GetService<ILogger<App>>()?.LogInformation("Tray list not shown: the pointer position is unknown");
            return false;
        }

        MacStatusItem.ActivateApp();
        var popup = EnsureTrayPopup();
        if (popup.DataContext is TrayPopupViewModel popupModel)
        {
            popupModel.IsWindowShown = _window is { IsOutOfSight: false };
        }

        var shown = popup.ShowAt(new PixelRect(cursor, new PixelSize(1, 1)), _window?.Screens);
        _services?.GetService<ILogger<App>>()?.LogDebug("Tray list at {Cursor}: {Shown}", cursor, shown ? "shown" : "no screen to place it on");
        return shown;
    }

    /// <summary>
    /// Gives the tray popup the instruments the user chose for it, in the order they chose.
    /// </summary>
    private void ApplyTrayAssets()
    {
        if (_settings is not null && _trayPopup?.DataContext is TrayPopupViewModel model)
        {
            model.SetSelection(_settings.Current.General.TrayAssets);
        }
    }

    /// <summary>
    /// Gets the tooltip of the tray icon: the name and the slogan of the app.
    /// </summary>
    /// <returns>
    /// The tooltip text.
    /// </returns>
    private string TrayTooltip() =>
        TrayTooltipText.Compose(_services?.GetService<MainViewModel>()?.PortfolioText, Loc.Get("Tagline"));

    /// <summary>
    /// Tells the user that a newer version exists and offers to install it, in a small window at the bottom right of
    /// the screen. A prompt that is still open is kept.
    /// </summary>
    private void ShowUpdatePrompt()
    {
        if (_updatePrompt is not null || _services is null || IsExiting)
        {
            return;
        }

        var prompt = new UpdatePromptWindow { DataContext = _services.GetRequiredService<UpdateViewModel>() };
        prompt.Closed += (_, _) => _updatePrompt = null;
        _updatePrompt = prompt;
        prompt.Show();

        if (prompt.Screens.Primary is { } screen)
        {
            prompt.Measure(new Size(prompt.Width, double.PositiveInfinity));
            var size = PixelSize.FromSize(prompt.DesiredSize, ScreenUnits.PerPixel(screen.Scaling));
            prompt.Position = ToastStackMath.Place(screen.WorkingArea, [size])[0];
        }
    }

    /// <summary>
    /// Adds the "new version" entry to the top of the tray menu while a newer release is known, and removes it otherwise.
    /// </summary>
    private void ApplyUpdateTray()
    {
        if (_updates is null || TrayIcon.GetIcons(this)?.FirstOrDefault()?.Menu is not { } menu)
        {
            return;
        }

        var announce = _updates.Status is UpdateStatus.Available or UpdateStatus.Downloading or UpdateStatus.Downloaded or UpdateStatus.Installing or UpdateStatus.Failed
            && _updates.LatestVersion is not null;
        if (!announce)
        {
            if (_trayUpdate is not null)
            {
                menu.Items.Remove(_trayUpdate);
            }

            return;
        }

        if (_trayUpdate is null)
        {
            _trayUpdate = new NativeMenuItem();
            _trayUpdate.Click += OnTrayUpdateClicked;
        }

        _trayUpdate.Header = Loc.Get("Tray_UpdateAvailable", _updates.LatestVersionText!);
        if (!menu.Items.Contains(_trayUpdate))
        {
            menu.Items.Insert(0, _trayUpdate);
        }
    }

    /// <summary>
    /// Opens the about tab of the settings page, where the new release can be downloaded.
    /// </summary>
    /// <param name="sender">
    /// The menu item.
    /// </param>
    /// <param name="e">
    /// The event data.
    /// </param>
    private void OnTrayUpdateClicked(object? sender, EventArgs e) => ShowFromTray(viewModel => viewModel.ShowSettings(SettingsTab.About), replaceToolWindow: true, showWindow: false);

    /// <summary>
    /// Opens the settings window.
    /// </summary>
    /// <param name="sender">
    /// The menu item.
    /// </param>
    /// <param name="e">
    /// The event data.
    /// </param>
    private void OnTraySettingsClicked(object? sender, EventArgs e) => ShowFromTray(viewModel => viewModel.ShowSettings(), replaceToolWindow: true, showWindow: false);

    /// <summary>
    /// Gives the main window a taskbar button only where there is a tray icon to bring it back with. The window keeps
    /// its button until the desktop has answered, and the desktop is asked off the UI thread because one without a tray
    /// takes a moment to say so. While there is none the question is repeated a few times, since the tray host may
    /// start after the app.
    /// </summary>
    private void ApplyTaskbarButton()
    {
        if (_window is null || !IsTrayIconDefined)
        {
            return;
        }

        if (!OperatingSystem.IsLinux())
        {
            // Windows and macOS always have a tray and say so at once, so the button is right before the window opens.
            OnTrayProbed(TrayAvailability.Detect());
            return;
        }

        Task.Run(TrayAvailability.Detect).ContinueWith(
            probe =>
            {
                if (probe.IsFaulted)
                {
                    _services?.GetService<ILogger<App>>()?.LogWarning(probe.Exception, "Could not find out whether the desktop shows a tray");
                }

                Dispatcher.UIThread.Post(() => OnTrayProbed(probe.IsCompletedSuccessfully && probe.Result));
            },
            TaskScheduler.Default);
    }

    /// <summary>
    /// Matches the taskbar button of the main window to the answer of the desktop, and asks again later when there is
    /// no tray yet.
    /// </summary>
    /// <param name="hasTray">
    /// Whether the desktop shows tray icons.
    /// </param>
    private void OnTrayProbed(bool hasTray)
    {
        if (_window is null || IsExiting)
        {
            return;
        }

        _services?.GetService<ILogger<App>>()?.LogInformation("The desktop {TrayState} a tray", hasTray ? "shows" : "does not show");

        _window.ShowInTaskbar = !hasTray;
        if (!hasTray && ++_taskbarAttempts < TaskbarMaxAttempts)
        {
            DispatcherTimer.RunOnce(ApplyTaskbarButton, TaskbarRetryInterval);
        }
    }

    /// <summary>
    /// Brings the main window forward when another copy of the app was started, showing it first when it is hidden.
    /// </summary>
    private void ActivateWindow()
    {
        // Starting a second copy must not undo the boss key; the hotkey brings the windows back.
        if (_bossKey.IsHidden)
        {
            return;
        }

        ShowFromTray(_ => { });
        _window?.Activate();
    }

    /// <summary>
    /// Registers the boss key the settings name, and gives back the one registered before. Only Windows has the hotkey.
    /// </summary>
    private void ApplyBossKey()
    {
        if (_settings is null || !GlobalHotkeyAvailability.IsSupported)
        {
            return;
        }

        // While the box records keys the boss key is let go of, or the system would take the combination for it. A settings
        // window that is closed records nothing, whatever the box last reported.
        var main = _services?.GetService<MainViewModel>();
        var recording = main is { IsSettingsOpen: true } && main.Settings.IsRecordingBossKey;
        var wanted = HotkeyRequest.Wanted(_settings.Current.General.BossKey, recording);
        if (!_bossRequest.Change(wanted))
        {
            return;
        }

        _bossHotkey?.Unregister();
        if (wanted is not { } next)
        {
            return;
        }

        if (_bossHotkey is null)
        {
            _bossHotkey = GlobalHotkeyAvailability.Create();
            if (_bossHotkey is not null)
            {
                _bossHotkey.Pressed += (_, _) => Dispatcher.UIThread.Post(ToggleBossKey);
            }
        }

        if (_bossHotkey is null)
        {
            return;
        }

        if (!_bossHotkey.Register(next))
        {
            _services?.GetService<ILogger<App>>()?.LogWarning("The boss key {Hotkey} is taken by another program", next);
            _toasts?.Show(Loc.Get("BossKey_FailedTitle"), Loc.Get("BossKey_FailedBody", HotkeyDisplay.Format(next.ToString())));
        }
        else
        {
            _services?.GetService<ILogger<App>>()?.LogInformation("The boss key {Hotkey} is registered", next);
        }
    }

    /// <summary>
    /// Hides every window and the tray icon, or brings back what was hidden.
    /// </summary>
    private void ToggleBossKey()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop || IsExiting)
        {
            return;
        }

        _bossController ??= new BossKeyController<Window>(
            _bossKey,
            new BossKeyActions<Window>(
                Visible: () => desktop.Windows.Where(w => w.IsVisible).ToList(),
                RoleOf: BossKeyRoleOf,
                IsVisible: w => w.IsVisible,

                // A tool window is closed rather than hidden, as it is when the main window goes to the tray: it is a dialog
                // of the main window, which closes it as soon as it is hidden, and a closed window cannot be shown again.
                Close: w => w.Close(),
                HideForGood: w => w.Hide(),

                // Another window may close by itself while it is hidden; it is dropped from the list then, not shown again.
                HideToRestore: w =>
                {
                    w.Closed += OnBossKeyWindowClosed;
                    w.Hide();
                },
                Restore: w =>
                {
                    w.Closed -= OnBossKeyWindowClosed;
                    if (w == _window)
                    {
                        _window.ToggleVisibility(showOnly: true);

                        // The hotkey works while another app is in front, and a window shown then stays behind it.
                        if (OperatingSystem.IsMacOS())
                        {
                            MacStatusItem.ActivateApp();
                        }
                    }
                    else
                    {
                        w.Show();
                    }
                },
                SetTrayVisible: SetTrayIconsVisible,
                OnError: ex => _services?.GetService<ILogger<App>>()?.LogWarning(ex, "A step of the boss key failed")));
        _services?.GetService<ILogger<App>>()?.LogInformation("The boss key was pressed");
        _bossController.Toggle();
    }

    /// <summary>
    /// Tells what the boss key does to a visible window.
    /// </summary>
    /// <param name="window">
    /// The window.
    /// </param>
    /// <returns>
    /// The role of the window.
    /// </returns>
    private static BossKeyRole BossKeyRoleOf(Window window) => BossKeyRoles.Of(window.GetType());

    /// <summary>
    /// Drops a window that closed while the boss key had it hidden.
    /// </summary>
    /// <param name="sender">
    /// The window.
    /// </param>
    /// <param name="e">
    /// The event data.
    /// </param>
    private void OnBossKeyWindowClosed(object? sender, EventArgs e)
    {
        if (sender is Window window)
        {
            window.Closed -= OnBossKeyWindowClosed;
            _bossKey.Forget(window);
        }
    }

    /// <summary>
    /// Shows or hides the tray icon.
    /// </summary>
    /// <param name="visible">
    /// Whether the icon shows.
    /// </param>
    private void SetTrayIconsVisible(bool visible)
    {
        foreach (var icon in TrayIcon.GetIcons(this) ?? [])
        {
            // On macOS the status item is the icon and Avalonia's stays hidden.
            icon.IsVisible = visible && _macStatusItem is null;
        }

        _macStatusItem?.SetVisible(visible);
    }

    /// <summary>
    /// Shows the main window when it is hidden, and then opens a tool window on it.
    /// </summary>
    /// <param name="open">
    /// Opens the tool window.
    /// </param>
    /// <param name="replaceToolWindow">
    /// Whether a tool window that is already open is closed first. The view model ignores a request while one is open, so
    /// without this a choice from the tray menu would do nothing; a plain activation must leave the open window alone.
    /// </param>
    /// <param name="showWindow">
    /// Whether a hidden main window is shown first. Settings do not need it: they open on their own.
    /// </param>
    private void ShowFromTray(Action<MainViewModel> open, bool replaceToolWindow = false, bool showWindow = true)
    {
        if (_window is null || _services is null)
        {
            return;
        }

        if (showWindow)
        {
            if (!_window.IsVisible)
            {
                _window.ToggleVisibility();
            }
            else
            {
                _window.RestoreIfMinimized();
            }
        }

        var viewModel = _services.GetRequiredService<MainViewModel>();
        if (replaceToolWindow && viewModel.IsToolWindowOpen)
        {
            // The old window is gone once its close has been handled, so the new one is opened after that.
            _window.CloseToolWindow();
            Dispatcher.UIThread.Post(() => open(viewModel), DispatcherPriority.Background);
            return;
        }

        open(viewModel);

        // A tool window that is open keeps the request from being served; showing it tells the user why.
        if (viewModel.IsToolWindowOpen)
        {
            _window.ActivateToolWindow();
        }
    }

    /// <summary>
    /// Requests the theme variant of the configured color scheme. Auto follows the system.
    /// </summary>
    private void ApplyTheme()
    {
        if (_settings is null)
        {
            return;
        }

        var variant = ThemeModeResolver.ToVariant(_settings.Current.Appearance.ThemeMode);
        if (RequestedThemeVariant != variant)
        {
            RequestedThemeVariant = variant;
        }
    }

    /// <summary>
    /// Sets the font of the interface text to the configured preset; the windows follow it through the
    /// <c>UiFont</c> resource.
    /// </summary>
    private void ApplyFont()
    {
        if (_settings is null)
        {
            return;
        }

        // A font that was removed from the computer since it was chosen gives way to the font of the system.
        var chosen = _settings.Current.Appearance.Font;
        var traditional = Loc.IsTraditionalChinese(Loc.Instance.Language);
        if (string.Equals(_fontSetting, chosen, StringComparison.Ordinal) && _fontTraditional == traditional)
        {
            return;
        }

        var family = FontResolver.Resolve(
            chosen.Length > 0 && FontCatalog.IsInstalled(chosen) ? chosen : string.Empty,
            OperatingSystem.IsWindows(),
            OperatingSystem.IsMacOS(),
            traditional);
        Resources["UiFont"] = FontFamily.Parse(family);
        _fontSetting = chosen;
        _fontTraditional = traditional;
    }

    /// <summary>
    /// Replaces the up and down brushes according to the color convention and the active theme.
    /// </summary>
    private void ApplyPalette()
    {
        if (_settings is null)
        {
            return;
        }

        var redUp = ColorConventionResolver.IsRedUp(_settings.Current.Appearance.ColorConvention, CultureInfo.CurrentUICulture);
        var variant = ActualThemeVariant ?? ThemeVariant.Dark;
        if (variant == _paletteVariant && redUp == _paletteRedUp)
        {
            return;
        }

        if (TryGetResource("GainColor", variant, out var gain) && gain is Color gainColor
            && TryGetResource("LossColor", variant, out var loss) && loss is Color lossColor)
        {
            Resources["UpBrush"] = new SolidColorBrush(redUp ? lossColor : gainColor);
            Resources["DownBrush"] = new SolidColorBrush(redUp ? gainColor : lossColor);
            _paletteVariant = variant;
            _paletteRedUp = redUp;
        }
    }

    /// <summary>
    /// Persists the window geometry after it settled.
    /// </summary>
    /// <param name="sender">
    /// The window.
    /// </param>
    /// <param name="geometry">
    /// The new geometry.
    /// </param>
    private void OnGeometryChanged(object? sender, WindowGeometry geometry) =>
        _geometrySave?.Run(() => _settings!.UpdateAsync(s =>
        {
            s.Window.X = geometry.X;
            s.Window.Y = geometry.Y;
            s.Window.Width = geometry.Width;
            s.Window.Height = geometry.Height;
        }));

    /// <summary>
    /// Remembers whether the window is full screen, so that it opens the same way next time.
    /// </summary>
    /// <param name="sender">
    /// The window.
    /// </param>
    /// <param name="fullScreen">
    /// Whether the window is full screen now.
    /// </param>
    private async void OnFullScreenChanged(object? sender, bool fullScreen)
    {
        try
        {
            await _settings!.TryUpdateAsync(s =>
            {
                if (s.Window.FullScreen == fullScreen)
                {
                    return false;
                }

                s.Window.FullScreen = fullScreen;
                return true;
            });
        }
        catch (Exception ex)
        {
            // Called from an event handler, where an escaping exception would end the application.
            _services?.GetService<ILogger<App>>()?.LogWarning(ex, "Could not save the full screen state");
        }
    }

    /// <summary>
    /// Handles a click on the tray icon: one click lists the instruments, a double-click opens the main window. Where the
    /// list is not available, or turned off, a click shows or hides the window as before.
    /// </summary>
    /// <param name="sender">
    /// The tray icon.
    /// </param>
    /// <param name="e">
    /// The event data.
    /// </param>
    private void OnTrayClicked(object? sender, EventArgs e)
    {
        if (!TrayPopupAvailability.IsSupported)
        {
            _window?.ToggleVisibility();
            return;
        }

        _services?.GetService<ILogger<App>>()?.LogDebug("Tray icon clicked");
        _trayClicks ??= new TrayClickInterpreter(TimeProvider.System, TrayCursor.DoubleClickTime, TrayReopenGuard);
        switch (_trayClicks.Click(_trayPopup?.IsVisible == true))
        {
            case TrayClickInterpreter.TrayClickAction.ShowList:
                // A click that cannot list the instruments still does what a click did before.
                if (!ShowTrayList())
                {
                    _window?.ToggleVisibility();
                }

                break;
            case TrayClickInterpreter.TrayClickAction.HideList:
                _trayPopup?.Hide();
                break;
            case TrayClickInterpreter.TrayClickAction.OpenWindow:
                _trayPopup?.Hide();
                _window?.ToggleVisibility(showOnly: true);
                break;
        }
    }

    /// <summary>
    /// Toggles the window from the tray menu.
    /// </summary>
    /// <param name="sender">
    /// The menu item.
    /// </param>
    /// <param name="e">
    /// The event data.
    /// </param>
    private void OnToggleWindow(object? sender, EventArgs e) => _window?.ToggleVisibility();

    /// <summary>
    /// Exits the application from the tray menu.
    /// </summary>
    /// <param name="sender">
    /// The menu item.
    /// </param>
    /// <param name="e">
    /// The event data.
    /// </param>
    private void OnExit(object? sender, EventArgs e)
    {
        IsExiting = true;
        (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
    }
}
