using Avalonia.Data;
using Avalonia.Interactivity;
using v2rayN.Desktop.Common;
using v2rayN.Desktop.ViewModels;

namespace v2rayN.Desktop.Views;

/// <summary>
/// ThemeSettingView.xaml
/// </summary>
public partial class ThemeSettingView : ReactiveUserControl<ThemeSettingViewModel>
{
    public ThemeSettingView()
    {
        InitializeComponent();
        ViewModel = new ThemeSettingViewModel();

        this.WhenActivated(disposables =>
        {
            this.WhenAnyValue(x => x.ViewModel!.CurrentTheme, x => x.ViewModel!.CurrentAccent)
                .Subscribe(_ => UpdateSelection())
                .DisposeWith(disposables);
        });

        UpdateSelection();
    }

    private void ThemeOption_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string theme } && ViewModel is not null)
        {
            ViewModel.CurrentTheme = theme;
        }
    }

    private void AccentOption_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string accent } && ViewModel is not null)
        {
            ViewModel.CurrentAccent = accent;
        }
    }

    private void UpdateSelection()
    {
        if (ViewModel is null)
        {
            return;
        }

        var isDark = XuiPalette.IsDark(ViewModel.CurrentTheme);
        btnThemeLight.Classes.Set("selected", !isDark);
        btnThemeDark.Classes.Set("selected", isDark);
        lightCheck.IsVisible = !isDark;
        darkCheck.IsVisible = isDark;
        tbThemeSummary.Text = isDark ? "深色 · " + AccentDisplayName(ViewModel.CurrentAccent) : "浅色 · " + AccentDisplayName(ViewModel.CurrentAccent);

        var accent = XuiPalette.NormalizeAccent(ViewModel.CurrentAccent);
        btnAccentGreen.Classes.Set("selected", accent == "green");
        btnAccentBlue.Classes.Set("selected", accent == "blue");
        btnAccentViolet.Classes.Set("selected", accent == "violet");
        btnAccentOrange.Classes.Set("selected", accent == "orange");

        var isChinese = Thread.CurrentThread.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        tbLightLabel.Text = isChinese ? "浅色" : nameof(ETheme.Light);
        tbDarkLabel.Text = isChinese ? "深色" : nameof(ETheme.Dark);
        tbAccentLabel.Text = isChinese ? "强调色" : "Accent";
        tbThemeNote.Text = isChinese
            ? "亮色与深色共用同一套语义色；默认绿色，切换后立即生效。"
            : "The light palette has been re-toned to share semantic colours with dark. Changes apply immediately.";

        ToolTip.SetTip(btnAccentGreen, isChinese ? "绿色（默认）" : "Green (default)");
        ToolTip.SetTip(btnAccentBlue, isChinese ? "蓝色" : "Blue");
        ToolTip.SetTip(btnAccentViolet, isChinese ? "靛紫" : "Violet");
        ToolTip.SetTip(btnAccentOrange, isChinese ? "琥珀" : "Amber");
    }

    private static string AccentDisplayName(string? accent) => accent switch
    {
        "blue" => "蓝",
        "violet" => "紫",
        "orange" => "橙",
        _ => "绿",
    };
}
