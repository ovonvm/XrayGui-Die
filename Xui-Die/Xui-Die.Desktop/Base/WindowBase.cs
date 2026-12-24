namespace v2rayN.Desktop.Base;

public class WindowBase<TViewModel> : ReactiveWindow<TViewModel> where TViewModel : class
{
    public WindowBase()
    {
        Loaded += OnLoaded;
        Loaded += (s, e) =>
        {
            if (Owner != null && !ShowInTaskbar)
            {
                CanMinimize = false;
            }
        };
    }

    private void ReactiveWindowBase_Closed(object? sender, EventArgs e)
    {
        throw new NotImplementedException();
    }

    protected virtual void OnLoaded(object? sender, RoutedEventArgs e)
    {
        try
        {
            var sizeItem = ConfigHandler.GetWindowSizeItem(AppManager.Instance.Config, GetType().Name);
            var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
            if (screen is null)
            {
                return;
            }

            var scaling = screen.Scaling > 0 ? screen.Scaling : 1.0;
            var workingArea = screen.WorkingArea;

            // Clamp the first-run (unsaved) size as well as saved sizes.  At a
            // non-100% display scale, a logical size such as 1440x900 may not
            // fit the working area; this prevents the footer and buttons from
            // being pushed off-screen before the user has saved a window size.
            var targetWidth = sizeItem?.Width ?? Width;
            var targetHeight = sizeItem?.Height ?? Height;
            if (double.IsNaN(targetWidth) || double.IsNaN(targetHeight) || targetWidth <= 0 || targetHeight <= 0)
            {
                return;
            }

            // Width/Height are client dimensions, so leave room for the native
            // title bar and borders as well.  Otherwise a clamped window still
            // ends up a few pixels taller/wider than the working area.
            var frameDiff = (FrameSize ?? ClientSize) - ClientSize;
            var availableWidth = Math.Max(1, (workingArea.Width / scaling) - frameDiff.Width);
            var availableHeight = Math.Max(1, (workingArea.Height / scaling) - frameDiff.Height);
            var width = Math.Min(targetWidth, availableWidth);
            var height = Math.Min(targetHeight, availableHeight);

            Width = width;
            Height = height;

            var totalWidth = (width + frameDiff.Width) * scaling;
            var totalHeight = (height + frameDiff.Height) * scaling;

            var x = workingArea.X + ((workingArea.Width - totalWidth) / 2);
            var y = workingArea.Y + ((workingArea.Height - totalHeight) / 2);
            Position = new PixelPoint((int)x, (int)y);
        }
        catch { }
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        try
        {
            ConfigHandler.SaveWindowSizeItem(AppManager.Instance.Config, GetType().Name, Width, Height);
        }
        catch { }
    }
}
