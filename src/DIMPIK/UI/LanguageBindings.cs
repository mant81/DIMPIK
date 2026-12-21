using System.Runtime.InteropServices;

namespace DIMPIK.UI;

// Capture resource keys once, before any documents or user input are displayed.
internal sealed class LanguageBindings
{
    private readonly List<Action> updates = [];

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string? title);
    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    public static void NotifyTray(int preference)
    {
        var window = FindWindow("DIMPIK.Tray", null);
        if (window != IntPtr.Zero) PostMessage(window, 0x8000 + 3, (IntPtr)preference, IntPtr.Zero);
    }

    private void Bind(string? initial, Action<string> set)
    {
        if (UiText.KeyFor(initial) is string key)
            updates.Add(() => set(UiText.Get(key)));
    }

    public void Capture(Control control, ToolTip? tips = null)
    {
        if (control is DocumentTabHost) return;
        Bind(control.AccessibleName, value => control.AccessibleName = value);
        if (control is Label or ButtonBase or TabPage or Form)
            Bind(control.Text, value => control.Text = value);
        if (tips != null)
            Bind(tips.GetToolTip(control), value => tips.SetToolTip(control, value));
        if (control is ToolStrip strip) CaptureItems(strip.Items);
        if (control is ComboBox combo)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                int index = i;
                Bind(combo.Items[index] as string, value => combo.Items[index] = value);
            }
            return;
        }
        if (control is TextBoxBase or NumericUpDown) return;
        foreach (Control child in control.Controls) Capture(child, tips);
    }

    private void CaptureItems(ToolStripItemCollection items)
    {
        foreach (ToolStripItem item in items)
        {
            Bind(item.Text, value => item.Text = value);
            Bind(item.AccessibleName, value => item.AccessibleName = value);
            Bind(item.ToolTipText, value => item.ToolTipText = value);
            if (item is ToolStripDropDownItem { HasDropDownItems: true } menu)
                CaptureItems(menu.DropDownItems);
        }
    }

    public void Apply()
    {
        foreach (var update in updates) update();
    }
}
