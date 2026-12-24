using v2rayN.Desktop.Common;
using v2rayN.Desktop.Views;

namespace v2rayN.Desktop;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var viewLocator = SimpleViewLocator.Instance;
        DataTemplates.Add(viewLocator);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (!Design.IsDesignMode)
            {
                AppManager.Instance.InitComponents();
                DataContext = StatusBarViewModel.Instance;
                BindTrayItemMenus(StatusBarViewModel.Instance);
            }

            var mainWindowViewModel = new MainWindowViewModel();
            var mainWindow = (MainWindow)viewLocator.Build(mainWindowViewModel);
            mainWindow.ViewModel = mainWindowViewModel;
            desktop.MainWindow = mainWindow;

            if (OperatingSystem.IsMacOS())
            {
                Current?.TryGetFeature<IActivatableLifetime>()?.Activated += OnMacOSActivated;
            }

        }

        base.OnFrameworkInitializationCompleted();
    }

    #region MacOS Activation

    private void OnMacOSActivated(object? sender, ActivatedEventArgs args)
    {
        if (args.Kind != ActivationKind.Reopen)
        {
            return;
        }

        if ((ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow is not MainWindow mainWindow)
        {
            return;
        }

        var isMiniaturized = MacAppUtils.IsWindowMiniaturized(mainWindow);

        Dispatcher.UIThread.Post(() =>
        {
            if (isMiniaturized)
            {
                RestoreMacOSAccessoryPolicyAfterMiniaturize(mainWindow);
                mainWindow.ShowHideWindow(true);
                return;
            }

            if (!AppManager.Instance.Config.UiItem.MacOSShowInDock)
            {
                MacAppUtils.SetActivationPolicyAccessory();
            }

            mainWindow.ShowHideWindow(true);
        });
    }

    private static void RestoreMacOSAccessoryPolicyAfterMiniaturize(MainWindow mainWindow)
    {
        if (AppManager.Instance.Config.UiItem.MacOSShowInDock)
        {
            return;
        }

        mainWindow
            .GetObservable(Window.WindowStateProperty)
            .Skip(1)
            .Where(state => state != WindowState.Minimized)
            .Take(1)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => QueueMacOSAccessoryPolicyRestore(mainWindow));
    }

    private static void QueueMacOSAccessoryPolicyRestore(MainWindow mainWindow)
    {
        // AppKit may keep isMiniaturized set until the Dock restore animation finishes.
        DispatcherTimer.RunOnce(() => RestoreMacOSAccessoryPolicy(mainWindow), TimeSpan.FromMilliseconds(300));
    }

    private static void RestoreMacOSAccessoryPolicy(MainWindow mainWindow)
    {
        if (AppManager.Instance.Config.UiItem.MacOSShowInDock || MacAppUtils.IsWindowMiniaturized(mainWindow))
        {
            return;
        }

        MacAppUtils.SetActivationPolicyAccessory();
        mainWindow.Activate();
        mainWindow.Focus();
    }

    #endregion MacOS Activation

    #region App Event

    private NativeMenuItem? _trayRoutingRoot;
    private NativeMenuItem? _trayServersRoot;
    private NativeMenu? _trayRoutingMenu;
    private NativeMenu? _trayServersMenu;

    private bool EnsureTrayItemMenus()
    {
        if (_trayRoutingRoot != null && _trayServersRoot != null
            && _trayRoutingMenu != null && _trayServersMenu != null)
        {
            return true;
        }

        var icons = TrayIcon.GetIcons(this);
        if (icons == null || icons.Count == 0 || icons[0].Menu == null)
        {
            return false;
        }

        var items = icons[0].Menu.Items.OfType<NativeMenuItem>().ToList();
        _trayRoutingRoot = items.FirstOrDefault(item =>
            item.Menu != null && item.Header == ResUI.menuRouting);
        _trayServersRoot = items.FirstOrDefault(item =>
            item.Menu != null && item.Header == ResUI.menuServers);
        _trayRoutingMenu = _trayRoutingRoot?.Menu;
        _trayServersMenu = _trayServersRoot?.Menu;

        return _trayRoutingRoot != null && _trayServersRoot != null
            && _trayRoutingMenu != null && _trayServersMenu != null;
    }

    private void BindTrayItemMenus(StatusBarViewModel viewModel)
    {
        if (!EnsureTrayItemMenus())
        {
            return;
        }

        viewModel.RoutingItems.CollectionChanged += (_, _) => RebuildTrayRoutingMenu(viewModel);
        viewModel.Servers.CollectionChanged += (_, _) => RebuildTrayServersMenu(viewModel);
        viewModel.PropertyChanged += (_, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(StatusBarViewModel.BlRouting):
                    _trayRoutingRoot!.IsVisible = viewModel.BlRouting;
                    break;
                case nameof(StatusBarViewModel.BlServers):
                    _trayServersRoot!.IsVisible = viewModel.BlServers;
                    break;
                case nameof(StatusBarViewModel.SelectedRouting):
                    Dispatcher.UIThread.Post(() => RebuildTrayRoutingMenu(viewModel));
                    break;
                case nameof(StatusBarViewModel.SelectedServer):
                    Dispatcher.UIThread.Post(() => RebuildTrayServersMenu(viewModel));
                    break;
            }
        };

        _trayRoutingRoot!.IsVisible = viewModel.BlRouting;
        _trayServersRoot!.IsVisible = viewModel.BlServers;
        RebuildTrayRoutingMenu(viewModel);
        RebuildTrayServersMenu(viewModel);
    }

    private void RebuildTrayRoutingMenu(StatusBarViewModel viewModel)
    {
        if (_trayRoutingMenu == null)
        {
            return;
        }

        _trayRoutingMenu.Items.Clear();
        foreach (var routing in viewModel.RoutingItems)
        {
            var item = new NativeMenuItem
            {
                Header = routing.Remarks,
                ToggleType = MenuItemToggleType.Radio,
                IsChecked = routing.IsActive
            };
            item.Click += (_, _) => viewModel.SelectedRouting = routing;
            _trayRoutingMenu.Items.Add(item);
        }

        if (_trayRoutingMenu.Items.Count == 0)
        {
            _trayRoutingMenu.Items.Add(new NativeMenuItem
            {
                Header = "无可用路由",
                IsEnabled = false
            });
        }
    }

    private void RebuildTrayServersMenu(StatusBarViewModel viewModel)
    {
        if (_trayServersMenu == null)
        {
            return;
        }

        _trayServersMenu.Items.Clear();
        foreach (var server in viewModel.Servers)
        {
            var item = new NativeMenuItem
            {
                Header = server.Text,
                ToggleType = MenuItemToggleType.Radio,
                IsChecked = server.ID == viewModel.SelectedServer?.ID
            };
            item.Click += (_, _) => viewModel.SelectedServer = server;
            _trayServersMenu.Items.Add(item);
        }

        if (_trayServersMenu.Items.Count == 0)
        {
            _trayServersMenu.Items.Add(new NativeMenuItem
            {
                Header = "无可用配置",
                IsEnabled = false
            });
        }
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject != null)
        {
            Logging.SaveLog("CurrentDomain_UnhandledException", (Exception)e.ExceptionObject);
        }
    }

    private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Logging.SaveLog("TaskScheduler_UnobservedTaskException", e.Exception);
    }

    private async void MenuAddServerViaClipboardClick(object? sender, EventArgs e)
    {
        try
        {
            if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: not null })
            {
                AppEvents.AddServerViaClipboardRequested.Publish();
                await Task.Delay(1000);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog("MenuAddServerViaClipboardClick", ex);
        }
    }

    private async void MenuExit_Click(object? sender, EventArgs e)
    {
        await AppManager.Instance.AppExitAsync(false);
        AppManager.Instance.Shutdown(true);
    }

    #endregion App Event
}
