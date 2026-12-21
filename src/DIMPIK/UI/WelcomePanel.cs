namespace DIMPIK.UI;

internal sealed class WelcomePanel : Panel
{
    public WelcomePanel(Button region, Button full, Button open)
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(241, 245, 249);
        var title = new Label
        {
            Text = "캡처하고, 바로 편집하세요", TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Semibold", 19, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42)
        };
        var subtitle = new Label
        {
            Text = "Capture · Edit · Share   |   화면을 캡처하고, 편집해 공유하세요.",
            TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(100, 116, 139)
        };
        Controls.AddRange([title, subtitle, region, full, open]);

        // The panel can return at the same size after the last tab closes.
        // Recompute from its current client pixels, never from previously scaled child bounds.
        Layout += (_, _) =>
        {
            var layout = new WelcomeLayout(ClientSize, DeviceDpi);
            title.Bounds = layout.Title;
            subtitle.Bounds = layout.Subtitle;
            region.Bounds = layout.Button(0);
            full.Bounds = layout.Button(1);
            open.Bounds = layout.Button(2);
        };
        VisibleChanged += (_, _) => { if (Visible) PerformLayout(); };
        DpiChangedAfterParent += (_, _) => PerformLayout();
    }
}

internal readonly struct WelcomeLayout
{
    public Rectangle Title { get; }
    public Rectangle Subtitle { get; }
    private readonly Rectangle firstButton;
    private readonly int stride;

    public WelcomeLayout(Size client, int dpi)
    {
        int Scale(int value) => (int)Math.Round(value * dpi / 96d);
        int width = Math.Min(Scale(640), Math.Max(0, client.Width - Scale(32)));
        int titleHeight = Scale(48), subtitleHeight = Scale(36), gap = Scale(8), buttonHeight = Scale(36);
        int left = (client.Width - width) / 2;
        int top = (client.Height - titleHeight - subtitleHeight - gap - buttonHeight) / 2;
        Title = new Rectangle(left, top, width, titleHeight);
        Subtitle = new Rectangle(left, Title.Bottom, width, subtitleHeight);

        int spacing = Scale(6);
        int buttonWidth = Math.Min(Scale(132), Math.Max(0, (width - 2 * spacing) / 3));
        stride = buttonWidth + spacing;
        int rowWidth = 2 * stride + buttonWidth;
        firstButton = new Rectangle((client.Width - rowWidth) / 2, Subtitle.Bottom + gap, buttonWidth, buttonHeight);
    }

    public Rectangle Button(int index) => new(firstButton.X + index * stride, firstButton.Y, firstButton.Width, firstButton.Height);
}
