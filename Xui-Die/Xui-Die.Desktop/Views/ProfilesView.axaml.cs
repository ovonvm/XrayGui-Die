using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.VisualTree;
using DialogHostAvalonia;
using v2rayN.Desktop.Common;

namespace v2rayN.Desktop.Views;

public partial class ProfilesView : ReactiveUserControl<ProfilesViewModel>
{
    private sealed class ActionDisposable(Action dispose) : IDisposable
    {
        private Action? _dispose = dispose;

        public void Dispose() => Interlocked.Exchange(ref _dispose, null)?.Invoke();
    }

    private const int PageSize = 10;
    private static Config _config;
    private static readonly string _tag = "ProfilesView";
    private readonly ObservableCollection<ProfileItemModel> _pageItems = [];
    private bool _isUpdatingPage;
    private bool _compactDensity;
    private int _currentPage = 1;
    private static readonly (string Name, int Width)[] DefaultColumns =
    [
        ("ConfigType", 80),
        ("Remarks", 0),
        ("DelayVal", 70),
        ("SpeedVal", 86),
        ("TodayDown", 96),
        ("TodayUp", 96),
        ("TotalUp", 96),
        ("TotalDown", 96),
        ("Address", -1),
        ("Port", -1),
        ("Network", -1),
        ("StreamSecurity", -1),
        ("SubRemarks", -1),
        ("IpInfo", -1),
    ];

    public ProfilesView()
    {
        InitializeComponent();

        _config = AppManager.Instance.Config;
        lstProfiles.ItemsSource = _pageItems;

        menuSelectAll.Click += menuSelectAll_Click;
        btnRestartService.Click += BtnRestartService_Click;
        btnAutofitColumnWidth.Click += BtnAutofitColumnWidth_Click;
        btnColumnSettings.Click += (_, _) => SyncColumnChecks();
        txtServerFilter.KeyDown += TxtServerFilter_KeyDown;
        lstProfiles.KeyDown += LstProfiles_KeyDown;
        lstProfiles.SelectionChanged += lstProfiles_SelectionChanged;
        lstProfiles.DoubleTapped += LstProfiles_DoubleTapped;
        lstProfiles.LoadingRow += LstProfiles_LoadingRow;
        lstProfiles.Sorting += LstProfiles_Sorting;
        drawerBackdrop.PointerPressed += DrawerBackdrop_PointerPressed;
        AddHandler(KeyDownEvent, ProfilesView_KeyDown, RoutingStrategies.Tunnel);
        this.Loaded += (_, _) => UpdateCompactDensity();
        this.SizeChanged += (_, _) => UpdateCompactDensity();
        if (_config.UiItem.EnableDragDropSort)
        {
            lstProfiles.SetValue(DragDrop.AllowDropProperty, true);

            lstProfiles.AddHandler(PointerPressedEvent, LstProfiles_PointerPressed, RoutingStrategies.Bubble, true);
            lstProfiles.AddHandler(PointerMovedEvent, LstProfiles_PointerMoved, RoutingStrategies.Bubble, true);
            lstProfiles.AddHandler(PointerReleasedEvent, LstProfiles_PointerReleased, RoutingStrategies.Bubble, true);
            lstProfiles.AddHandler(DragDrop.DragOverEvent, LstProfiles_DragOver, RoutingStrategies.Bubble);
            lstProfiles.AddHandler(DragDrop.DropEvent, LstProfiles_Drop, RoutingStrategies.Bubble);
        }

        this.WhenActivated(disposables =>
        {
            var vm = ViewModel;
            if (vm == null)
            {
                return;
            }

            void OnProfileItemsChanged(object? sender, NotifyCollectionChangedEventArgs args)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (ViewModel == null)
                    {
                        return;
                    }
                    RefreshPageAfterItemsChanged();
                }, DispatcherPriority.Background);
            }
            vm.ProfileItems.CollectionChanged += OnProfileItemsChanged;
            new ActionDisposable(() => vm.ProfileItems.CollectionChanged -= OnProfileItemsChanged).DisposeWith(disposables);

            vm.WhenAnyValue(x => x.SelectedProfile)
                .Subscribe(OnViewModelSelectedProfileChanged)
                .DisposeWith(disposables);
            RenderPage();

            this.Bind(ViewModel, vm => vm.SelectedSub, v => v.lstGroup.SelectedItem).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ServerFilter, v => v.txtServerFilter.Text).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddSubCmd, v => v.btnAddSub).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.EditSubCmd, v => v.btnEditSub).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.EditSubCmd, v => v.menuSubEdit).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddSubCmd, v => v.menuSubAdd).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.DeleteSubCmd, v => v.menuSubDelete).DisposeWith(disposables);

            //servers delete
            this.BindCommand(ViewModel, vm => vm.EditServerCmd, v => v.menuEditServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveServerCmd, v => v.menuRemoveServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveDuplicateServerCmd, v => v.menuRemoveDuplicateServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.CopyServerCmd, v => v.menuCopyServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SetDefaultServerCmd, v => v.menuSetDefaultServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ShareServerCmd, v => v.menuShareServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GenGroupAllServerCmd, v => v.menuGenGroupAllServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GenGroupRegionServerCmd, v => v.menuGenGroupRegionServer).DisposeWith(disposables);

            //servers move
            //this.OneWayBind(ViewModel, vm => vm.SubItems, v => v.cmbMoveToGroup.ItemsSource).DisposeWith(disposables);
            //this.Bind(ViewModel, vm => vm.SelectedMoveToGroup, v => v.cmbMoveToGroup.SelectedItem).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.MoveTopCmd, v => v.menuMoveTop).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveUpCmd, v => v.menuMoveUp).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveDownCmd, v => v.menuMoveDown).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveBottomCmd, v => v.menuMoveBottom).DisposeWith(disposables);

            //servers ping
            this.BindCommand(ViewModel, vm => vm.MixedTestServerCmd, v => v.menuMixedTestServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.TcpingServerCmd, v => v.menuTcpingServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RealPingServerCmd, v => v.menuRealPingServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.UdpTestServerCmd, v => v.menuUdpTestServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SpeedServerCmd, v => v.menuSpeedServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SortServerResultCmd, v => v.menuSortServerResult).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveInvalidServerResultCmd, v => v.menuRemoveInvalidServerResult).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.FastRealPingCmd, v => v.btnFastRealPing).DisposeWith(disposables);

            //servers export
            this.BindCommand(ViewModel, vm => vm.Export2ClientConfigCmd, v => v.menuExport2ClientConfig).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ClientConfigClipboardCmd, v => v.menuExport2ClientConfigClipboard).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ShareUrlCmd, v => v.menuExport2ShareUrl).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ShareUrlBase64Cmd, v => v.menuExport2ShareUrlBase64).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2InnerUriCmd, v => v.menuExport2InnerUri).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.SetDefaultServerCmd, v => v.btnDrawerSetDefault).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.EditServerCmd, v => v.btnDrawerEdit).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.CopyServerCmd, v => v.btnDrawerCopy).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveServerCmd, v => v.btnDrawerRemove).DisposeWith(disposables);

            ViewModel.ShowYesNoInteraction.RegisterHandler(async interaction =>
            {
                var message = interaction.Input;
                var result = await UI.ShowYesNo(message);
                interaction.SetOutput(result == ButtonResult.Yes);
            }).DisposeWith(disposables);

            ViewModel.SaveFileDialogInteraction.RegisterHandler(async interaction =>
            {
                var viewModel = ViewModel;
                if (viewModel is null)
                {
                    interaction.SetOutput(false);
                    return;
                }
                var profileItem = interaction.Input;
                var fileName = await UI.SaveFileDialog("");
                if (fileName.IsNullOrEmpty())
                {
                    interaction.SetOutput(false);
                    return;
                }
                await viewModel.Export2ClientConfigResult(fileName, profileItem);
                interaction.SetOutput(true);
            }).DisposeWith(disposables);

            ViewModel.SetClipboardDataInteraction.RegisterHandler(async interaction =>
            {
                var strData = interaction.Input;
                await AvaUtils.SetClipboardData(this, strData);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.ProfilesFocusInteraction.RegisterHandler(interaction =>
            {
                lstProfiles.Focus();
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.ShareServerInteraction.RegisterHandler(async interaction =>
            {
                var url = interaction.Input;
                if (url.IsNullOrEmpty())
                {
                    interaction.SetOutput(RxVoid.Default);
                    return;
                }
                await ShareServer(url);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.DispatcherRefreshServersBizInteraction.RegisterHandler(interaction =>
            {
                Dispatcher.UIThread.Post(RefreshServersBiz, DispatcherPriority.Default);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.AdjustMainLvColWidthInteraction.RegisterHandler(interaction =>
            {
                //AutofitColumnWidth();
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            AppEvents.AppExitRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(_ => StorageUI())
              .DisposeWith(disposables);
        });

        RestoreUI();
        SyncColumnChecks();
    }

    private void UpdateCompactDensity()
    {
        // Keep the full page of ten rows visible at the 1120×800 reference size.
        // Below this height 38px rows plus the header no longer fit; use the
        // compact density from the design reference instead of a scrollbar.
        var compact = Bounds.Height > 0 && Bounds.Height < 550;
        if (compact == _compactDensity)
        {
            return;
        }
        _compactDensity = compact;
        lstProfiles.RowHeight = compact ? 24 : 38;
        lstProfiles.ColumnHeaderHeight = compact ? 28 : 34;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (drawerLayer.Parent == rootGrid && TopLevel.GetTopLevel(this) is MainWindow mainWindow)
        {
            rootGrid.Children.Remove(drawerLayer);
            drawerLayer.Margin = default;
            drawerLayer.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
            drawerLayer.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
            drawerLayer.DataContext = DataContext;
            drawerLayer.IsVisible = false;
            mainWindow.DrawerHost.Children.Add(drawerLayer);
            mainWindow.DrawerHost.IsHitTestVisible = false;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (drawerLayer.Parent is Grid host && host != rootGrid)
        {
            host.Children.Remove(drawerLayer);
            host.IsHitTestVisible = false;
            drawerLayer.IsVisible = false;
            drawerLayer.Margin = default;
            drawerLayer.DataContext = null;
            rootGrid.Children.Add(drawerLayer);
        }
    }

    private async void LstProfiles_Sorting(object? sender, DataGridColumnEventArgs e)
    {
        e.Handled = true;

        if (ViewModel != null && e.Column?.Tag?.ToString() != null)
        {
            await ViewModel.SortServer(e.Column.Tag.ToString());
        }

        e.Handled = false;
    }

    #region Event

    private void RenderPage(ProfileItemModel? preferred = null)
    {
        if (ViewModel == null)
        {
            return;
        }

        _isUpdatingPage = true;
        try
        {
            var total = ViewModel.ProfileItems.Count;
            var totalPages = Math.Max(1, (total + PageSize - 1) / PageSize);
            _currentPage = Math.Clamp(_currentPage, 1, totalPages);

            var start = (_currentPage - 1) * PageSize;
            _pageItems.Clear();
            for (var i = start; i < Math.Min(start + PageSize, total); i++)
            {
                _pageItems.Add(ViewModel.ProfileItems[i]);
            }

            var selected = preferred ?? ViewModel.SelectedProfile;
            if (selected == null || !_pageItems.Contains(selected))
            {
                selected = _pageItems.FirstOrDefault();
            }

            lstProfiles.SelectedItems.Clear();
            if (selected != null)
            {
                lstProfiles.SelectedItem = selected;
            }
            ViewModel.SelectedProfile = selected;
            ViewModel.SelectedProfiles = selected == null
                ? new List<ProfileItemModel>()
                : new List<ProfileItemModel> { selected };
            UpdatePager(total, totalPages);
        }
        finally
        {
            _isUpdatingPage = false;
        }
    }

    private void OnViewModelSelectedProfileChanged(ProfileItemModel? item)
    {
        if (_isUpdatingPage || ViewModel == null)
        {
            return;
        }

        if (item == null)
        {
            _isUpdatingPage = true;
            try
            {
                lstProfiles.SelectedItems.Clear();
            }
            finally
            {
                _isUpdatingPage = false;
            }
            return;
        }

        var index = ViewModel.ProfileItems.IndexOf(item);
        if (index < 0)
        {
            return;
        }

        var targetPage = index / PageSize + 1;
        if (targetPage != _currentPage || !_pageItems.Contains(item))
        {
            _currentPage = targetPage;
            RenderPage(item);
            return;
        }

        if (ReferenceEquals(lstProfiles.SelectedItem, item) && lstProfiles.SelectedItems.Count == 1)
        {
            return;
        }

        _isUpdatingPage = true;
        try
        {
            lstProfiles.SelectedItems.Clear();
            lstProfiles.SelectedItem = item;
            ViewModel.SelectedProfiles = new List<ProfileItemModel> { item };
        }
        finally
        {
            _isUpdatingPage = false;
        }
    }

    private void RefreshPageAfterItemsChanged()
    {
        if (ViewModel == null)
        {
            return;
        }

        var selected = ViewModel.SelectedProfile;
        var index = selected == null ? -1 : ViewModel.ProfileItems.IndexOf(selected);
        var totalPages = Math.Max(1, (ViewModel.ProfileItems.Count + PageSize - 1) / PageSize);
        _currentPage = index >= 0 ? index / PageSize + 1 : Math.Min(_currentPage, totalPages);
        RenderPage(selected);
    }

    private void UpdatePager(int total, int totalPages)
    {
        if (total == 0)
        {
            tbPageSummary.Text = $"共 0 条 · 每页 {PageSize} 条";
        }
        else
        {
            var start = (_currentPage - 1) * PageSize + 1;
            var end = Math.Min(_currentPage * PageSize, total);
            tbPageSummary.Text = $"第 {start}–{end} 条 · 共 {total} 条 · 每页 {PageSize} 条";
        }

        btnPrevPage.IsEnabled = _currentPage > 1;
        btnNextPage.IsEnabled = _currentPage < totalPages;
        txtJumpPage.Text = _currentPage.ToString();

        spPageNumbers.Children.Clear();
        foreach (var page in BuildPageNumbers(totalPages))
        {
            if (page == 0)
            {
                spPageNumbers.Children.Add(new TextBlock
                {
                    Text = "…",
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    FontSize = 12
                });
                continue;
            }

            var button = new Button { Content = page.ToString(), Tag = page };
            button.Classes.Add("pager-num");
            if (page == _currentPage)
            {
                button.Classes.Add("active");
            }
            button.Click += PageNumber_Click;
            spPageNumbers.Children.Add(button);
        }
    }

    private IEnumerable<int> BuildPageNumbers(int totalPages)
    {
        if (totalPages <= 7)
        {
            for (var page = 1; page <= totalPages; page++)
            {
                yield return page;
            }
            yield break;
        }

        var pages = new SortedSet<int> { 1, totalPages, _currentPage - 1, _currentPage, _currentPage + 1 };
        if (_currentPage <= 4)
        {
            pages.UnionWith([2, 3, 4, 5]);
        }
        if (_currentPage >= totalPages - 3)
        {
            pages.UnionWith([totalPages - 4, totalPages - 3, totalPages - 2, totalPages - 1]);
        }

        var previous = 0;
        foreach (var page in pages.Where(page => page >= 1 && page <= totalPages))
        {
            if (previous > 0 && page > previous + 1)
            {
                yield return 0;
            }
            yield return page;
            previous = page;
        }
    }

    private void GoToPage(int page)
    {
        if (ViewModel == null)
        {
            return;
        }

        var totalPages = Math.Max(1, (ViewModel.ProfileItems.Count + PageSize - 1) / PageSize);
        _currentPage = Math.Clamp(page, 1, totalPages);
        CloseDrawer();
        RenderPage();
    }

    private void PrevPage_Click(object? sender, RoutedEventArgs e) => GoToPage(_currentPage - 1);

    private void NextPage_Click(object? sender, RoutedEventArgs e) => GoToPage(_currentPage + 1);

    private void PageNumber_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int page })
        {
            GoToPage(page);
        }
    }

    private void JumpPage_Click(object? sender, RoutedEventArgs e)
    {
        if (int.TryParse(txtJumpPage.Text, out var page))
        {
            GoToPage(page);
        }
    }

    private void RowMore_Click(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is Button { DataContext: ProfileItemModel item })
        {
            OpenDrawer(item);
        }
    }

    private void OpenDrawer(ProfileItemModel item)
    {
        if (ViewModel == null || !_pageItems.Contains(item))
        {
            return;
        }

        if (!ReferenceEquals(lstProfiles.SelectedItem, item) || lstProfiles.SelectedItems.Count != 1)
        {
            _isUpdatingPage = true;
            try
            {
                lstProfiles.SelectedItems.Clear();
                lstProfiles.SelectedItem = item;
                ViewModel.SelectedProfile = item;
                ViewModel.SelectedProfiles = new List<ProfileItemModel> { item };
            }
            finally
            {
                _isUpdatingPage = false;
            }
        }

        if (drawerLayer.Parent is Control drawerHost && drawerHost != rootGrid)
        {
            drawerHost.IsHitTestVisible = true;
        }
        drawerLayer.IsVisible = true;
        btnCloseDrawer.Focus();
    }

    private void CloseDrawer()
    {
        if (!drawerLayer.IsVisible)
        {
            return;
        }
        drawerLayer.IsVisible = false;
        if (drawerLayer.Parent is Control drawerHost && drawerHost != rootGrid)
        {
            drawerHost.IsHitTestVisible = false;
        }
        lstProfiles.Focus();
    }

    private void CloseDrawer_Click(object? sender, RoutedEventArgs e) => CloseDrawer();

    private void DrawerBackdrop_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
        CloseDrawer();
    }

    private void ProfilesView_KeyDown(object? sender, KeyEventArgs e)
    {
        if (drawerLayer.IsVisible && e.Key == Key.Escape)
        {
            CloseDrawer();
            e.Handled = true;
        }
    }

    private void BtnRestartService_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.DataContext is MainWindowViewModel main)
        {
            main.ReloadCmd.Execute().Subscribe();
        }
    }

    private void NewServerMenu_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string commandName })
        {
            return;
        }
        if (TopLevel.GetTopLevel(this)?.DataContext is not MainWindowViewModel main)
        {
            return;
        }

        System.Windows.Input.ICommand? command = commandName switch
        {
            nameof(MainWindowViewModel.AddServerViaClipboardCmd) => main.AddServerViaClipboardCmd,
            nameof(MainWindowViewModel.AddServerViaScanCmd) => main.AddServerViaScanCmd,
            nameof(MainWindowViewModel.AddServerViaImageCmd) => main.AddServerViaImageCmd,
            nameof(MainWindowViewModel.AddCustomServerCmd) => main.AddCustomServerCmd,
            nameof(MainWindowViewModel.AddPolicyGroupServerCmd) => main.AddPolicyGroupServerCmd,
            nameof(MainWindowViewModel.AddProxyChainServerCmd) => main.AddProxyChainServerCmd,
            nameof(MainWindowViewModel.AddCustomOutboundServerCmd) => main.AddCustomOutboundServerCmd,
            nameof(MainWindowViewModel.AddVmessServerCmd) => main.AddVmessServerCmd,
            nameof(MainWindowViewModel.AddVlessServerCmd) => main.AddVlessServerCmd,
            nameof(MainWindowViewModel.AddShadowsocksServerCmd) => main.AddShadowsocksServerCmd,
            nameof(MainWindowViewModel.AddTrojanServerCmd) => main.AddTrojanServerCmd,
            nameof(MainWindowViewModel.AddHysteria2ServerCmd) => main.AddHysteria2ServerCmd,
            nameof(MainWindowViewModel.AddWireguardServerCmd) => main.AddWireguardServerCmd,
            nameof(MainWindowViewModel.AddMasqueServerCmd) => main.AddMasqueServerCmd,
            nameof(MainWindowViewModel.AddSocksServerCmd) => main.AddSocksServerCmd,
            nameof(MainWindowViewModel.AddHttpServerCmd) => main.AddHttpServerCmd,
            nameof(MainWindowViewModel.AddTuicServerCmd) => main.AddTuicServerCmd,
            nameof(MainWindowViewModel.AddAnytlsServerCmd) => main.AddAnytlsServerCmd,
            nameof(MainWindowViewModel.AddNaiveServerCmd) => main.AddNaiveServerCmd,
            _ => null
        };
        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }
    }

    public async Task ShareServer(string url)
    {
        if (url.IsNullOrEmpty())
        {
            return;
        }

        var dialog = new QrcodeView(url);
        await DialogHost.Show(dialog);
    }

    public void RefreshServersBiz()
    {
        if (ViewModel == null)
        {
            return;
        }

        var selected = ViewModel.SelectedProfile;
        var selectedIndex = selected == null ? -1 : ViewModel.ProfileItems.IndexOf(selected);
        if (selectedIndex >= 0)
        {
            _currentPage = selectedIndex / PageSize + 1;
        }
        RenderPage(selected);
        if (lstProfiles.SelectedIndex >= 0)
        {
            lstProfiles.ScrollIntoView(lstProfiles.SelectedItem, null);
        }
    }

    private void lstProfiles_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingPage || ViewModel == null)
        {
            return;
        }

        _isUpdatingPage = true;
        try
        {
            ViewModel.SelectedProfiles = lstProfiles.SelectedItems.Cast<ProfileItemModel>().ToList();
            ViewModel.SelectedProfile = lstProfiles.SelectedItem as ProfileItemModel;
        }
        finally
        {
            _isUpdatingPage = false;
        }
    }

    private void LstProfiles_DoubleTapped(object? sender, Avalonia.Input.TappedEventArgs e)
    {
        var source = e.Source as Border;
        if (source?.Name == "HeaderBackground")
        {
            return;
        }
        if (e.Source is Visual visual && visual.FindAncestorOfType<Button>(true) != null)
        {
            return;
        }

        if (_config.UiItem.DoubleClick2Activate)
        {
            ViewModel?.SetDefaultServer();
        }
        else
        {
            ViewModel?.EditServerAsync();
        }
    }

    private void LstProfiles_LoadingRow(object? sender, DataGridRowEventArgs e)
    {
        e.Row.Header = $" {(_currentPage - 1) * PageSize + e.Row.Index + 1}";
    }

    //private void LstProfiles_ColumnHeader_Click(object? sender, RoutedEventArgs e)
    //{
    //    var colHeader = sender as DataGridColumnHeader;
    //    if (colHeader == null || colHeader.TabIndex < 0 || colHeader.Column == null)
    //    {
    //        return;
    //    }

    //    var colName = ((MyDGTextColumn)colHeader.Column).ExName;
    //    ViewModel?.SortServer(colName);
    //}

    private void menuSelectAll_Click(object? sender, RoutedEventArgs e)
    {
        lstProfiles.SelectAll();
    }

    private void LstProfiles_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers is KeyModifiers.Control or KeyModifiers.Meta)
        {
            switch (e.Key)
            {
                case Key.A:
                    menuSelectAll_Click(null, null);
                    break;

                case Key.C:
                    ViewModel?.Export2ShareUrlAsync(false);
                    break;

                case Key.D:
                    ViewModel?.EditServerAsync();
                    break;

                case Key.F:
                    ViewModel?.ShareServerAsync();
                    break;

                case Key.O:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Tcping);
                    break;

                case Key.R:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Realping);
                    break;

                case Key.T:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Speedtest);
                    break;

                case Key.E:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Mixedtest);
                    break;
            }
        }
        else
        {
            switch (e.Key)
            {
                case Key.Enter:
                    //case Key.Return:
                    ViewModel?.SetDefaultServer();
                    break;

                case Key.Delete:
                case Key.Back:
                    ViewModel?.RemoveServerAsync();
                    break;

                case Key.T:
                    ViewModel?.MoveServer(EMove.Top);
                    break;

                case Key.U:
                    ViewModel?.MoveServer(EMove.Up);
                    break;

                case Key.D:
                    ViewModel?.MoveServer(EMove.Down);
                    break;

                case Key.B:
                    ViewModel?.MoveServer(EMove.Bottom);
                    break;

                case Key.Escape:
                    ViewModel?.ServerSpeedtestStop();
                    break;
            }
        }
    }

    private void BtnAutofitColumnWidth_Click(object? sender, RoutedEventArgs e)
    {
        AutofitColumnWidth();
    }

    private void ColumnOption_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { Tag: string tag } checkBox)
        {
            return;
        }

        var column = lstProfiles.Columns.FirstOrDefault(column =>
            string.Equals(column.Tag as string, tag, StringComparison.Ordinal));
        if (column == null)
        {
            return;
        }

        var visible = checkBox.IsChecked == true;
        column.IsVisible = visible;
        if (visible)
        {
            var width = tag switch
            {
                "Port" => 64,
                "Address" => 128,
                "Network" => 100,
                "StreamSecurity" => 104,
                "SubRemarks" => 100,
                "IpInfo" => 112,
                _ => 100,
            };
            column.Width = new DataGridLength(width, DataGridLengthUnitType.Pixel);
            column.DisplayIndex = Math.Max(0, lstProfiles.Columns.Count - 2);
        }

        StorageUI();
        _ = ConfigHandler.SaveConfig(_config);
    }

    private void SyncColumnChecks()
    {
        foreach (var checkBox in new[]
                 {
                     chkColumnAddress, chkColumnPort, chkColumnNetwork,
                     chkColumnStreamSecurity, chkColumnSubRemarks, chkColumnIpInfo,
                 })
        {
            var column = lstProfiles.Columns.FirstOrDefault(column =>
                string.Equals(column.Tag as string, checkBox.Tag as string, StringComparison.Ordinal));
            if (column != null)
            {
                checkBox.IsChecked = column.IsVisible;
            }
        }
    }

    private void AutofitColumnWidth()
    {
        try
        {
            //First scroll horizontally to the initial position to avoid the control crash bug
            if (lstProfiles.SelectedIndex >= 0)
            {
                lstProfiles.ScrollIntoView(lstProfiles.SelectedItem, lstProfiles.Columns[0]);
            }
            else
            {
                var model = _pageItems;
                if (model.Any())
                {
                    lstProfiles.ScrollIntoView(model.First(), lstProfiles.Columns[0]);
                }
                else
                {
                    return;
                }
            }

            foreach (var it in lstProfiles.Columns)
            {
                it.Width = new DataGridLength(1, DataGridLengthUnitType.Auto);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private void TxtServerFilter_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Return)
        {
            ViewModel?.RefreshServers();
        }
    }

    #endregion Event

    #region UI

    private void EnsureColumnLayout()
    {
        var columns = _config.UiItem.MainColumnItem;
        if (_config.UiItem.MainColumnLayoutVersion < 1 || columns == null || columns.Count == 0)
        {
            _config.UiItem.MainColumnItem = DefaultColumns
                .Select((column, index) => new ColumnItem
                {
                    Name = column.Name,
                    Width = column.Width,
                    Index = index
                })
                .ToList();
            _config.UiItem.MainColumnLayoutVersion = 1;
            return;
        }

        foreach (var column in DefaultColumns)
        {
            if (columns.All(item => item.Name != column.Name))
            {
                columns.Add(new ColumnItem
                {
                    Name = column.Name,
                    Width = -1,
                    Index = columns.Count
                });
            }
        }
    }

    private void RestoreUI()
    {
        try
        {
            EnsureColumnLayout();
            var lvColumnItem = _config.UiItem.MainColumnItem.OrderBy(t => t.Index).ToList();
            var displayIndex = 0;
            foreach (var item in lvColumnItem)
            {
                foreach (var item2 in lstProfiles.Columns)
                {
                    if (item2.Tag == null)
                    {
                        continue;
                    }
                    if (item2.Tag.Equals(item.Name))
                    {
                        if (item.Width < 0)
                        {
                            item2.IsVisible = false;
                        }
                        else
                        {
                            item2.IsVisible = true;
                            item2.Width = item.Width == 0
                                ? new DataGridLength(1, DataGridLengthUnitType.Star)
                                : new DataGridLength(item.Width, DataGridLengthUnitType.Pixel);
                            item2.DisplayIndex = displayIndex++;
                        }
                        if (item.Name.Equals("IpInfo", StringComparison.CurrentCultureIgnoreCase))
                        {
                            item2.IsVisible = _config.SpeedTestItem.IPAPIUrl.IsNotEmpty() && !_config.UiItem.HideColumnIpInfo;
                        }
                    }
                }
            }

            var moreColumn = lstProfiles.Columns.FirstOrDefault(column => column.Tag == null);
            if (moreColumn != null)
            {
                moreColumn.DisplayIndex = lstProfiles.Columns.Count - 1;
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private void StorageUI()
    {
        try
        {
            List<ColumnItem> lvColumnItem = [];
            foreach (var item2 in lstProfiles.Columns)
            {
                if (item2.Tag == null)
                {
                    continue;
                }
                lvColumnItem.Add(new()
                {
                    Name = (string)item2.Tag,
                    Width = item2.IsVisible != true
                        ? -1
                        : (string)item2.Tag == "Remarks" ? 0 : (int)item2.ActualWidth,
                    Index = item2.DisplayIndex
                });
            }
            _config.UiItem.MainColumnItem = lvColumnItem;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    #endregion UI

    #region Drag and Drop

    private static readonly DataFormat<ProfileItemModel> LstProfilesRowFormat =
        DataFormat.CreateInProcessFormat<ProfileItemModel>("LstProfilesRow");

    private (Point, PointerPressedEventArgs)? _dragStartPoint;

    private void LstProfiles_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var properties = e.GetCurrentPoint(this).Properties;
        if (properties.IsLeftButtonPressed)
        {
            _dragStartPoint = (e.GetPosition(this), e);
        }
    }

    private async void LstProfiles_PointerMoved(object? sender, PointerEventArgs e)
    {
        try
        {
            if (_dragStartPoint == null)
            {
                return;
            }

            var properties = e.GetCurrentPoint(this).Properties;
            if (!properties.IsLeftButtonPressed)
            {
                _dragStartPoint = null;
                return;
            }

            var currentPoint = e.GetPosition(this);
            var startPoint = _dragStartPoint.Value.Item1;
            var delta = startPoint - currentPoint;

            var threshold = new Vector(4, 4);

            if (!(Math.Abs(delta.X) >= threshold.X) && !(Math.Abs(delta.Y) >= threshold.Y))
            {
                return;
            }
            var dragStartEventArgs = _dragStartPoint.Value.Item2;
            _dragStartPoint = null;

            if (e.Source is not Visual visualSource)
            {
                return;
            }
            var row = visualSource.FindAncestorOfType<DataGridRow>(true);
            if (row?.DataContext == null)
            {
                return;
            }

            e.Handled = true;

            var dragData = new DataTransfer();
            var item = DataTransferItem.Create(LstProfilesRowFormat, row.DataContext as ProfileItemModel);

            dragData.Add(item);

            await DragDrop.DoDragDropAsync(dragStartEventArgs, dragData, DragDropEffects.Move);
        }
        catch
        {
            // Ignore
        }
    }

    private void LstProfiles_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _dragStartPoint = null;
    }

    private void LstProfiles_DragOver(object? sender, DragEventArgs e)
    {
        if (!e.DataTransfer.Contains(LstProfilesRowFormat))
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }
        e.DragEffects = DragDropEffects.Move;
    }

    private void LstProfiles_Drop(object? sender, DragEventArgs e)
    {
        if (!e.DataTransfer.Contains(LstProfilesRowFormat))
        {
            return;
        }
        ProfileItemModel? sourceItem = null;
        foreach (var item in e.DataTransfer.Items)
        {
            if (!item.Formats.Contains(LstProfilesRowFormat))
            {
                continue;
            }
            if (item.TryGetRaw(LstProfilesRowFormat) is not ProfileItemModel model)
            {
                continue;
            }
            sourceItem = model;
            break;
        }
        if (sourceItem == null)
        {
            return;
        }
        if (e.Source is not Visual visualTarget)
        {
            return;
        }

        var targetRow = visualTarget.FindAncestorOfType<DataGridRow>(true);
        if (targetRow is not { DataContext: ProfileItemModel targetItem })
        {
            return;
        }
        if (ReferenceEquals(sourceItem, targetItem))
        {
            return;
        }
        if (ViewModel == null)
        {
            return;
        }
        var oldIndex = ViewModel.ProfileItems.IndexOf(sourceItem);
        var newIndex = ViewModel.ProfileItems.IndexOf(targetItem);
        if (oldIndex >= 0 && newIndex >= 0)
        {
            ViewModel?.MoveServerTo(oldIndex, targetItem);
        }
    }

    #endregion Drag and Drop
}
