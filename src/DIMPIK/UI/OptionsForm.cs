using DIMPIK.Services;

namespace DIMPIK.UI;

public sealed class OptionsForm : Form
{
    internal event Action<int>? PreviewLanguage;

    public OptionsForm(AppSettings settings, Func<AppSettings, string?> apply, Func<Keys, HotkeyAvailability> checkHotkey, Func<bool?, Task<LoginStartupState>>? configureStartup = null)
    {
        Icon = AppIcon.Load(); Disposed += (_, _) => Icon?.Dispose();
        Text = UiText.DIMPIKSettings; ClientSize = new Size(580, 560);
        AutoScaleMode = AutoScaleMode.Dpi; Font = new Font("Segoe UI", 10);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent; BackColor = Color.White;
        var heading = new Panel { Dock = DockStyle.Top, Height = 78, Padding = new Padding(24, 12, 24, 8), BackColor = Color.White };
        heading.Controls.Add(new Label { Text = UiText.CaptureShortcutsArePausedWhileSettings, Dock = DockStyle.Bottom, Height = 24, ForeColor = Color.FromArgb(100, 116, 139) });
        heading.Controls.Add(new Label { Text = UiText.CapturePreferences, Dock = DockStyle.Top, Height = 30, Font = new Font("Segoe UI", 15, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) });
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 8) };
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 0, 20, 0) };
        body.Controls.Add(tabs);
        Controls.Add(body); Controls.Add(heading);
        FlowLayoutPanel Page(string title)
        {
            var page = new TabPage(title) { BackColor = Color.White };
            var content = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(18, 12, 18, 12), AutoScroll = true, BackColor = Color.White };
            page.Controls.Add(content); tabs.TabPages.Add(page);
            content.Resize += (_, _) =>
            {
                int available = Math.Max(100, content.ClientSize.Width - content.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4);
                foreach (Control control in content.Controls)
                {
                    if (control is Label label) label.MaximumSize = new Size(available, 0);
                    else if (control is TextBox or ComboBox or HotkeySelector or TableLayoutPanel) control.Width = available;
                }
            };
            return content;
        }
        var layout = Page(UiText.CaptureLabel);
        var capturePage = layout;
        void Label(string text, int top = 10, int bottom = 8) => layout.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(460, 0), ForeColor = Color.FromArgb(71, 85, 105), Margin = new Padding(0, top, 0, bottom) });
        Label(UiText.DefaultCaptureMode);
        var mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 400, AccessibleName = UiText.DefaultCaptureModeLabel };
        mode.Items.AddRange([UiText.RegionDragToSelect, UiText.FullScreenMonitorUnderThePointer]);
        mode.SelectedIndex = settings.NewCaptureSelectRegion ? 0 : 1; layout.Controls.Add(mode);
        layout = Page(UiText.Shortcuts);
        var shortcutsPage = layout;
        Label(UiText.ChooseYourCaptureShortcuts);
        (HotkeySelector Input, Label Status) Hotkey(string label, Keys keys)
        {
            Label(label);
            var input = new HotkeySelector(keys) { AccessibleName = label };
            var status = new Label { AutoSize = true, MaximumSize = new Size(440, 0), Margin = new Padding(3, 1, 0, 3) };
            layout.Controls.Add(input); layout.Controls.Add(status); return (input, status);
        }
        var region = Hotkey(UiText.CaptureRegionLabel, settings.RegionHotkey);
        var full = Hotkey(UiText.CaptureFullScreenLabel, settings.FullscreenHotkey);
        var autoCopy = new CheckBox { Text = UiText.CopyAfterCapture, Checked = settings.AutoCopy, AutoSize = true, Margin = new Padding(0, 16, 0, 8) };
        capturePage.Controls.Add(autoCopy);
        capturePage.Controls.Add(new Label { Text = UiText.CopyTheOriginalImageToThe, AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139), Margin = new Padding(0, 0, 0, 10) });
        layout = Page(UiText.Save);
        var autoSave = new CheckBox { Text = UiText.AutoSaveOriginalCapturesPNG, Checked = settings.AutoSave, AutoSize = true, AccessibleName = UiText.AutoSave };
        layout.Controls.Add(autoSave);
        Label(UiText.AutoSaveFolder);
        var folder = new TextBox { Text = settings.AutoSaveFolder, Width = 330, Dock = DockStyle.Fill, AccessibleName = UiText.AutoSaveFolder };
        var browse = new ChromeButton { Text = UiText.Browse, IconKey = "open", Dock = DockStyle.Fill, Height = 34 };
        var folderRow = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Width = 460, Height = 40, Margin = Padding.Empty };
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116));
        folderRow.Controls.Add(folder, 0, 0); folderRow.Controls.Add(browse, 1, 0);
        layout.Controls.Add(folderRow);
        browse.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { Description = UiText.SelectAFolderForOriginalCaptures };
            if (Directory.Exists(folder.Text)) dialog.SelectedPath = folder.Text;
            if (dialog.ShowDialog(this) == DialogResult.OK) folder.Text = dialog.SelectedPath;
        };
        void UpdateFolderState() { folder.Enabled = browse.Enabled = autoSave.Checked; }
        autoSave.CheckedChanged += (_, _) => UpdateFolderState(); UpdateFolderState();
        Label(UiText.OriginalsAreSavedImmediatelyPressCtrl);
        layout = Page(UiText.General);
        var startup = new CheckBox { Text = UiText.StartDIMPIKWhenISignIn, AutoSize = true, Enabled = false, AccessibleName = UiText.Startup };
        layout.Controls.Add(startup);
        var startupHint = new Label { AutoSize = true, MaximumSize = new Size(460, 0), ForeColor = Color.FromArgb(71, 85, 105), Margin = new Padding(0, 3, 0, 8) };
        layout.Controls.Add(startupHint);
        var showGallery = new CheckBox { Text = UiText.ShowGalleryAtTheBottom, Checked = settings.ShowGallery, AutoSize = true, AccessibleName = UiText.Gallery };
        layout.Controls.Add(showGallery);
        Label(UiText.ClickAThumbnailToSwitchTabs, top: 3);
        Label(UiText.Language, top: 12, bottom: 3);
        var language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 400, AccessibleName = UiText.Language };
        language.Items.AddRange([UiText.DefaultLanguage, "한국어", "English"]);
        language.SelectedIndex = settings.Language is 1 or 2 ? settings.Language : 0;
        layout.Controls.Add(language);
        var error = new Label { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(24, 5, 24, 0), ForeColor = Color.Firebrick };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 62, Padding = new Padding(16, 10, 16, 10), FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.FromArgb(248, 250, 252) };
        var save = new ChromeButton { Text = UiText.SaveLabel, AccessibleName = UiText.SaveLabel, Primary = true, Width = 110, Height = 36 };
        var recheck = new ChromeButton { Text = UiText.CheckAgain, AccessibleName = UiText.CheckAgain, Width = 110, Height = 34, Margin = new Padding(0, 12, 0, 0) };
        shortcutsPage.Controls.Add(recheck);
        var cancel = new ChromeButton { Text = UiText.Cancel, Width = 90, Height = 36, DialogResult = DialogResult.Cancel };
        actions.Controls.AddRange([cancel, save]); Controls.Add(error); Controls.Add(actions);
        actions.BringToFront(); error.BringToFront(); body.BringToFront();
        CancelButton = cancel;
        LoginStartupState startupState = LoginStartupState.NoLauncher;
        bool updatingStartup = false;
        void ShowStartupState()
        {
            startup.Enabled = startupState is LoginStartupState.Enabled or LoginStartupState.Disabled;
            startup.Checked = startupState is LoginStartupState.Enabled or LoginStartupState.EnabledByPolicy;
            startupHint.Text = startupState switch
            {
                LoginStartupState.NoLauncher => UiText.InstallDIMPIKToEnableStartupAt,
                LoginStartupState.DisabledByUser => UiText.EnableDIMPIKInWindowsSettingsApps,
                LoginStartupState.DisabledByPolicy or LoginStartupState.EnabledByPolicy => UiText.StartupManaged,
                LoginStartupState.MissingTask => UiText.StartupTaskMissing,
                LoginStartupState.Unavailable => UiText.CouldNotVerifyStartupRegistration,
                _ => UiText.AppliesImmediatelyDIMPIKStartsInThe
            };
        }
        async Task UpdateStartupAsync(bool? requested)
        {
            if (updatingStartup) return;
            updatingStartup = true;
            startup.Enabled = false;
            try
            {
                startupState = configureStartup == null ? LoginStartupState.NoLauncher : await configureStartup(requested);
                if (IsDisposed || Disposing) return;
                if (requested.HasValue)
                {
                    bool enabled = startupState is LoginStartupState.Enabled or LoginStartupState.EnabledByPolicy;
                    error.Text = requested.Value == enabled ? "" : UiText.CouldNotVerifyStartupRegistration;
                }
            }
            catch (Exception e)
            {
                if (IsDisposed || Disposing) return;
                if (requested == null) startupState = LoginStartupState.Unavailable;
                else error.Text = UiText.CouldNotChangeStartupSettings + e.Message;
            }
            finally
            {
                if (!IsDisposed && !Disposing) ShowStartupState();
                updatingStartup = false;
            }
        }
        // Re-read when returning from Windows Settings. Programmatic refreshes must
        // never request permission or undo a user's choice.
        Shown += async (_, _) =>
        {
            Activated += async (_, _) => await UpdateStartupAsync(null);
            await UpdateStartupAsync(null);
        };
        startup.CheckedChanged += async (_, _) =>
        {
            if (!updatingStartup && startup.Enabled) await UpdateStartupAsync(startup.Checked);
        };
        bool CheckHotkeys()
        {
            bool duplicate = region.Input.SelectedKeys == full.Input.SelectedKeys;
            bool available = true;
            foreach (var (input, status) in new[] { region, full })
            {
                var result = duplicate ? new HotkeyAvailability(false, UiText.TheTwoCaptureShortcutsAreIdentical) : checkHotkey(input.SelectedKeys);
                status.Text = result.Message; status.ForeColor = result.Available ? Color.FromArgb(21, 128, 61) : Color.Firebrick;
                available &= result.Available;
            }
            string unavailable = UiText.ShortcutUnavailableCheckTheShortcutsTab;
            if (!available) error.Text = unavailable;
            else if (error.Text == unavailable) error.Text = "";
            save.Enabled = available; return available;
        }
        region.Input.SelectionChanged += (_, _) => { error.Text = ""; CheckHotkeys(); };
        full.Input.SelectionChanged += (_, _) => { error.Text = ""; CheckHotkeys(); };
        recheck.Click += (_, _) => CheckHotkeys();
        var bindings = new LanguageBindings();
        bindings.Capture(this);
        bool refreshingLanguage = false;
        language.SelectedIndexChanged += (_, _) =>
        {
            if (refreshingLanguage || language.SelectedIndex < 0 || PreviewLanguage == null) return;
            refreshingLanguage = true;
            SuspendLayout();
            try
            {
                PreviewLanguage(language.SelectedIndex);
                bindings.Apply();
                if (!updatingStartup) ShowStartupState();
                region.Input.RefreshLanguage();
                full.Input.RefreshLanguage();
                error.Text = "";
                CheckHotkeys();
            }
            finally { refreshingLanguage = false; ResumeLayout(true); }
        };
        Shown += (_, _) =>
        {
            var area = Screen.FromControl(this).WorkingArea;
            Size = new Size(Math.Min(Width, area.Width - 24), Math.Min(Height, area.Height - 24));
            Location = new Point(Numeric.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width)), Numeric.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height)));
            CheckHotkeys();
        };
        save.Click += (_, _) =>
        {
            if (!CheckHotkeys()) { tabs.SelectedIndex = 1; return; }
            string saveFolder = folder.Text.Trim();
            if (autoSave.Checked)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(saveFolder) || !FileOperations.IsFullyQualified(saveFolder))
                        throw new ArgumentException(UiText.EnterTheFullPathToThe);
                    saveFolder = Path.GetFullPath(saveFolder);
                    Directory.CreateDirectory(saveFolder);
                }
                catch (Exception e) { tabs.SelectedIndex = 2; error.Text = UiText.CouldNotVerifySaveFolder + e.Message; return; }
            }
            var updated = new AppSettings
            {
                Language = language.SelectedIndex,
                RegionHotkey = region.Input.SelectedKeys, FullscreenHotkey = full.Input.SelectedKeys,
                NewCaptureSelectRegion = mode.SelectedIndex == 0, AutoCopy = autoCopy.Checked, ShowGallery = showGallery.Checked, ShowRulers = settings.ShowRulers,
                ShowGrid = settings.ShowGrid, ShowStatusBar = settings.ShowStatusBar, ShowToolbar = settings.ShowToolbar,
                AutoSave = autoSave.Checked, AutoSaveFolder = saveFolder
            };
            if (updated.RegionHotkey == updated.FullscreenHotkey) { error.Text = UiText.ChooseTwoDifferentShortcuts; return; }
            error.Text = apply(updated) ?? "";
            if (error.Text.Length == 0) { DialogResult = DialogResult.OK; Close(); }
        };
    }
}
