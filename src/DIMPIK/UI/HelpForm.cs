using System.Diagnostics;

namespace DIMPIK.UI;

public sealed class HelpForm : Form
{
    public HelpForm()
    {
        Icon = AppIcon.Load(); Disposed += (_, _) => Icon?.Dispose();
        Text = UiText.Help; ClientSize = new Size(620, 480); MinimumSize = new Size(480, 360);
        AutoScaleMode = AutoScaleMode.Dpi; Font = new Font("Segoe UI", 10);
        StartPosition = FormStartPosition.CenterParent; BackColor = Color.White;
        MaximizeBox = false; MinimizeBox = false;
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 7) };
        void Page(string title, string body)
        {
            var page = new TabPage(title) { Padding = new Padding(16), BackColor = Color.White };
            var content = new RichTextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill, ScrollBars = RichTextBoxScrollBars.Vertical, BackColor = Color.White,
                ForeColor = Color.FromArgb(51, 65, 85), DetectUrls = true, Text = body.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", Environment.NewLine), AccessibleName = title };
            content.LinkClicked += (_, e) =>
            {
                if (Uri.TryCreate(e.LinkText, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                    Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            };
            page.Controls.Add(content);
            tabs.TabPages.Add(page);
        }
        Page(UiText.License, Services.LicenseInfo.Terms);
        Page(UiText.OpenSource, UiText.OpenSourceBody);
        Page("Microsoft Store", UiText.Format(UiText.StoreBody, typeof(HelpForm).Assembly.GetName().Version?.ToString(3) ?? "–"));
        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(10) };
        var close = new ChromeButton { Text = UiText.Close, DialogResult = DialogResult.Cancel, Dock = DockStyle.Right, Width = 90, Primary = true };
        bottom.Controls.Add(close); CancelButton = close;
        Shown += (_, _) => close.Focus();
        tabs.SelectedIndexChanged += (_, _) => close.Focus();
        Controls.Add(tabs); Controls.Add(bottom);
    }
}
