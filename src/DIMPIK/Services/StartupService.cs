using Microsoft.Win32;

namespace DIMPIK.Services;

public static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static string LauncherPath => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "DIMPIK.exe"));
    public static bool Available => File.Exists(LauncherPath);
    private static string Command => $"\"{LauncherPath}\" --background";
    private const string ApprovalKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    // StartupApproved is undocumented. Only recognize known disabled states.
    private static bool DisabledByWindows()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(ApprovalKey);
            return key?.GetValue("DIMPIK") is byte[] { Length: >= 4 } data && data[0] is 3 or 7;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return false;
        }
    }

    public static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return string.Equals(key?.GetValue("DIMPIK") as string, Command, StringComparison.OrdinalIgnoreCase)
                && !DisabledByWindows();
        }
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
        {
            if (!Available) throw new InvalidOperationException(UiText.InstallDIMPIKToConfigureStartup);
            if (Command.Length > 260) throw new InvalidOperationException(UiText.InstallationPathTooLong);
            key.SetValue("DIMPIK", Command);
            if (key.GetValue("DIMPIK") as string != Command)
                throw new IOException(UiText.CouldNotVerifyStartupRegistration);
            key.DeleteValue("ASnapdo", false);
            if (DisabledByWindows())
                throw new InvalidOperationException(UiText.EnableDIMPIKInWindowsSettingsApps);
        }
        else { key.DeleteValue("DIMPIK", false); key.DeleteValue("ASnapdo", false); }
    }
}
