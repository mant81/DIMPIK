namespace DIMPIK.UI;

// Monitor and work area are already in screen pixels, including any taskbar offset.
// Only the logical minimum window size needs DPI scaling.
internal readonly struct WindowLayout
{
    public Rectangle Area { get; }
    public Point MaxPosition { get; }

    public WindowLayout(Rectangle monitor, Rectangle workArea, bool fullScreen)
    {
        Area = fullScreen ? monitor : workArea;
        // WM_GETMINMAXINFO expects a monitor-relative position, even for a
        // monitor to the left of or above the primary display.
        MaxPosition = new Point(Area.Left - monitor.Left, Area.Top - monitor.Top);
    }

    public Size Limit(Size size) => new(Math.Min(size.Width, Area.Width), Math.Min(size.Height, Area.Height));

    public Rectangle Fit(Rectangle bounds)
    {
        var size = Limit(bounds.Size);
        return new Rectangle(Numeric.Clamp(bounds.X, Area.Left, Area.Right - size.Width),
            Numeric.Clamp(bounds.Y, Area.Top, Area.Bottom - size.Height), size.Width, size.Height);
    }
}
