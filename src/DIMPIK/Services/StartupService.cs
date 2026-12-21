using Microsoft.Win32;
using System.Runtime.InteropServices;
using Windows.ApplicationModel;

namespace DIMPIK.Services;

public enum LoginStartupState
{
    Disabled, Enabled, DisabledByUser, DisabledByPolicy, EnabledByPolicy,
    NoLauncher, MissingTask, Unavailable
}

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

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern int GetCurrentPackageFullName(ref uint length, IntPtr name);

    // A null request only reads the current state. Never write a package-version
    // path into Run or use a virtualized registry value as proof of MSIX startup.
    public static async Task<LoginStartupState> ConfigureAsync(bool? requested)
    {
        if (!Available) return LoginStartupState.NoLauncher;
        const int noPackage = 15700, insufficientBuffer = 122;
        uint length = 0;
        int result = GetCurrentPackageFullName(ref length, IntPtr.Zero);
        if (result == insufficientBuffer) return await ConfigurePackageAsync(requested);
        if (result != noPackage) return LoginStartupState.Unavailable;

        if (requested.HasValue) SetRunKey(requested.Value);
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return string.Equals(key?.GetValue("DIMPIK") as string, Command, StringComparison.OrdinalIgnoreCase)
            && !DisabledByWindows() ? LoginStartupState.Enabled : LoginStartupState.Disabled;
    }

    private static async Task<LoginStartupState> ConfigurePackageAsync(bool? requested)
    {
        // The Store build validates a single tray task and retains its TaskId on updates.
        var tasks = await StartupTask.GetForCurrentPackageAsync();
        if (tasks.Count != 1) return LoginStartupState.MissingTask;
        var task = tasks[0];
        var state = task.State;
        if (requested == true && state == StartupTaskState.Disabled)
            state = await task.RequestEnableAsync();
        else if (requested == false && state == StartupTaskState.Enabled)
        {
            task.Disable();
            state = task.State;
        }

        return state switch
        {
            StartupTaskState.Enabled => LoginStartupState.Enabled,
            StartupTaskState.Disabled => LoginStartupState.Disabled,
            StartupTaskState.DisabledByUser => LoginStartupState.DisabledByUser,
            StartupTaskState.DisabledByPolicy => LoginStartupState.DisabledByPolicy,
            StartupTaskState.EnabledByPolicy => LoginStartupState.EnabledByPolicy,
            _ => LoginStartupState.Unavailable
        };
    }

    private static void SetRunKey(bool enabled)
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
