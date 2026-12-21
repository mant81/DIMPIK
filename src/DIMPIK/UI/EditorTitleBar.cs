using System.Runtime.InteropServices;

namespace DIMPIK.UI;

internal sealed class EditorTitleBar : Panel
{
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    // MainForm sets the title height in device pixels. Only docking owns the
    // child bounds, including during the Framework's second DPI scaling pass.
    protected override bool ScaleChildren => false;

    public EditorTitleBar(Form owner)
    {
        SuspendLayout();
        Dock = DockStyle.Top; BackColor = Color.FromArgb(218, 234, 254);
        Height = 32;
        DoubleBuffered = true;
        SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
        var version = typeof(EditorTitleBar).Assembly.GetName().Version;
        var brand = new Label { Dock = DockStyle.Fill, AutoEllipsis = true, Text = version is null ? "딤픽" : $"딤픽 v{version.ToString(3)}", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("맑은 고딕", 10.5f, FontStyle.Regular), ForeColor = Color.Black };
        var mark = new PictureBox { Dock = DockStyle.Left, SizeMode = PictureBoxSizeMode.Zoom, Image = owner.Icon?.ToBitmap() };
        Disposed += (_, _) => { mark.Image?.Dispose(); brand.Font.Dispose(); };
        void Maximize() { owner.WindowState = owner.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; }
        bool pendingDrag = false;
        Point dragStart = Point.Empty;
        foreach (Control caption in new Control[] { this, brand, mark })
        {
            caption.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                if (e.Clicks > 1) { pendingDrag = false; Maximize(); return; }
                pendingDrag = true;
                dragStart = caption.PointToScreen(e.Location);
            };
            caption.MouseUp += (_, _) => pendingDrag = false;
            caption.MouseMove += (_, e) =>
            {
                if (!pendingDrag || (MouseButtons & MouseButtons.Left) == 0) return;
                var current = caption.PointToScreen(e.Location);
                var threshold = SystemInformation.DragSize;
                if (Math.Abs(current.X - dragStart.X) < threshold.Width / 2 &&
                    Math.Abs(current.Y - dragStart.Y) < threshold.Height / 2) return;
                pendingDrag = false;
                ReleaseCapture();
                SendMessage(owner.Handle, 0xA1, (IntPtr)2,
                    (IntPtr)unchecked((current.Y << 16) | (current.X & 0xffff)));
            };
        }
        var minimize = Command("−", "최소화", () => owner.WindowState = FormWindowState.Minimized);
        var maximize = Command("□", "최대화 / 복원", Maximize);
        var close = Command("×", "닫기", owner.Close);
        // WinForms docks in reverse collection order. Reserve the right edge
        // for the three buttons before the label fills the remaining space.
        Controls.AddRange([brand, mark, minimize, maximize, close]);
        Layout += (_, _) =>
        {
            var metrics = new TitleBarMetrics(ClientSize);
            minimize.Width = maximize.Width = close.Width = metrics.ButtonWidth;
            mark.Width = metrics.LogoWidth;
            mark.Padding = new Padding(metrics.LogoLeft, metrics.LogoInset, metrics.LogoRight, metrics.LogoInset);
        };
        DpiChangedAfterParent += (_, _) => PerformLayout();
        VisibleChanged += (_, _) => { if (Visible) PerformLayout(); };
        ResumeLayout(true);
    }

    private Button Command(string text, string name, Action action)
    {
        var button = new WindowControlButton(text) { Dock = DockStyle.Right, AccessibleName = name, FlatStyle = FlatStyle.Flat,
            BackColor = BackColor, ForeColor = Color.FromArgb(15, 23, 42), TabStop = false };
        button.FlatAppearance.BorderSize = 0; button.Click += (_, _) => action(); return button;
    }

    private sealed class WindowControlButton(string glyph) : Button
    {
        private bool hovered, pressed;
        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = e.Button == MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            // The native flat-button painter adds a dark focus/default border.
            bool highlightClose = glyph == "×" && (hovered || pressed);
            e.Graphics.Clear(highlightClose ? (pressed ? Color.FromArgb(180, 24, 36) : Color.FromArgb(196, 43, 28))
                : pressed ? Color.FromArgb(170, 201, 240)
                : hovered || Focused && ShowFocusCues ? Color.FromArgb(191, 216, 250) : BackColor);
            float scale = ClientSize.Height / 32f;
            float size = 11 * scale;
            float cx = (ClientSize.Width - 1) / 2f, cy = (ClientSize.Height - 1) / 2f;
            float half = size / 2;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(highlightClose ? Color.White : ForeColor, Math.Max(1.5f, 1.5f * scale));
            if (glyph == "−") e.Graphics.DrawLine(pen, cx - half, cy, cx + half, cy);
            else if (glyph == "□") e.Graphics.DrawRectangle(pen, cx - half, cy - half, size, size);
            else
            {
                e.Graphics.DrawLine(pen, cx - half, cy - half, cx + half, cy + half);
                e.Graphics.DrawLine(pen, cx + half, cy - half, cx - half, cy + half);
            }
        }
    }
}

internal readonly struct TitleBarMetrics
{
    public int ButtonWidth { get; }
    public int LogoWidth { get; }
    public int LogoLeft { get; }
    public int LogoRight { get; }
    public int LogoInset { get; }

    public TitleBarMetrics(Size client)
    {
        // Height already includes the current monitor scale. Avoid applying DPI twice.
        int Scale(int value) => (int)Math.Round(value * client.Height / 32d);
        ButtonWidth = Math.Min(Scale(46), client.Width / 3);
        LogoWidth = Math.Min(Scale(52), client.Width - 3 * ButtonWidth);
        LogoLeft = Scale(20);
        LogoRight = Scale(10);
        LogoInset = Scale(5);
    }
}
