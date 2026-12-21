#define UNICODE
#define _UNICODE
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <shellapi.h>
#include <shlobj.h>
#include <string.h>
#include <wchar.h>
// Never silently truncate or overflow paths.
static void CopyTextChecked(WCHAR* target, size_t capacity, const WCHAR* source) {
    size_t length = (size_t)lstrlenW(source);
    if (length >= capacity) ExitProcess(ERROR_BUFFER_OVERFLOW);
    for (size_t i = 0; i <= length; i++) target[i] = source[i];
}
static void AppendTextChecked(WCHAR* target, size_t capacity, const WCHAR* source) {
    size_t used = (size_t)lstrlenW(target), length = (size_t)lstrlenW(source);
    if (used >= capacity || length >= capacity - used) ExitProcess(ERROR_BUFFER_OVERFLOW);
    for (size_t i = 0; i <= length; i++) target[used + i] = source[i];
}
#define TEXT_CAPACITY(target) (sizeof(target) / sizeof((target)[0]))
#define CopyText(target, source) CopyTextChecked(target, TEXT_CAPACITY(target), source)
#define AppendText(target, source) AppendTextChecked(target, TEXT_CAPACITY(target), source)

static const WCHAR CLASS_NAME[] = L"DIMPIK.Tray";
static HWND window;
static HANDLE editorProcess;
static DWORD editorPid;
static WCHAR basePath[1024], editorPath[1024], command[2200], settingsPath[1024], sessionPath[1024];
static NOTIFYICONDATAW tray;
static UINT taskbarCreated;
static BOOL quitting;
static UINT trayRetryTicks;

static void EnsureTrayIcon(void) {
    // Explorer may still be starting, or a timed-out add may already have succeeded.
    trayRetryTicks = 0;
    if (!Shell_NotifyIconW(NIM_ADD, &tray) && !Shell_NotifyIconW(NIM_MODIFY, &tray)) {
        OutputDebugStringW(L"DIMPIK: tray unavailable, retrying in 2 seconds.");
        trayRetryTicks = 4;
    }
}
static BOOL regionRegistered, fullRegistered;
static HWND editorWindow;
static BOOL FileExists(const WCHAR* path) {
    DWORD attributes = GetFileAttributesW(path);
    return attributes != INVALID_FILE_ATTRIBUTES && !(attributes & FILE_ATTRIBUTE_DIRECTORY);
}

static BOOL CALLBACK FindEditor(HWND candidate, LPARAM unused) {
    DWORD pid; WCHAR title[32]; (void)unused;
    GetWindowThreadProcessId(candidate, &pid);
    GetWindowTextW(candidate, title, 32);
    if (pid == editorPid && GetWindow(candidate, GW_OWNER) == NULL &&
        (wcsncmp(title, L"딤픽", 2) == 0 || wcsncmp(title, L"DIMPIK", 6) == 0 || wcsncmp(title, L"ASnapdo", 7) == 0)) { editorWindow = candidate; return FALSE; }
    return TRUE;
}
static DWORD ReadKey(const char* json, const char* key, DWORD fallback) {
    const char* p; const char* a; const char* b;
    for (p = json; *p; p++) {
        a = p; b = key; while (*b && *a == *b) { a++; b++; }
        if (!*b) {
            DWORD value = 0;
            while (*a && *a != ':') a++;
            if (!*a) return fallback;
            a++; while (*a == ' ' || *a == '\r' || *a == '\n') a++;
            if (*a < '0' || *a > '9') return fallback;
            while (*a >= '0' && *a <= '9') value = value * 10 + (*a++ - '0');
            return value;
        }
    }
    return fallback;
}
static BOOL RegisterOne(int id, DWORD keys) {
    UINT modifiers = MOD_NOREPEAT;
    if (keys & 0x10000) modifiers |= MOD_SHIFT;
    if (keys & 0x20000) modifiers |= MOD_CONTROL;
    if (keys & 0x40000) modifiers |= MOD_ALT;
    return RegisterHotKey(window, id, modifiers, keys & 0xffff);
}
static WCHAR trayLabels[8][128];
static void LoadLanguage(DWORD preference) {
    static const char* keys[] = { "DIMPIK", "OpenDIMPIK", "CaptureRegion", "CaptureFullScreenLabel", "Settings", "Exit", "TrayConflict", "TrayError" };
    static const WCHAR* ko[] = { L"딤픽", L"딤픽 열기", L"영역 캡처", L"전체 화면 캡처", L"설정", L"종료", L"딤픽 - 캡처 단축키 충돌: 설정에서 변경하세요", L"편집기를 실행할 수 없습니다. 설치 파일을 다시 확인하세요." };
    static const WCHAR* en[] = { L"DIMPIK", L"Open DIMPIK", L"Capture region", L"Capture full screen", L"Settings", L"Exit", L"DIMPIK - Shortcut conflict. Change shortcuts in Settings.", L"Could not launch the editor. Check the installation." };
    WCHAR path[1100], language[16];
    CopyText(path, basePath); AppendText(path, L"\\language.ini");
    GetPrivateProfileStringW(L"UI", L"Language", L"korean", language, TEXT_CAPACITY(language), path);
    BOOL english = preference == 2 || (preference != 1 && !lstrcmpiW(language, L"english"));
    for (int i = 0; i < 8; ++i) CopyText(trayLabels[i], english ? en[i] : ko[i]);
    CopyText(path, basePath); AppendText(path, english ? L"\\langs\\en.ini" : L"\\langs\\ko.ini");
    HANDLE file = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ, NULL, OPEN_EXISTING, 0, NULL);
    if (file == INVALID_HANDLE_VALUE) return;
    // Language packs are UTF-8. Windows profile APIs would decode them using the system code page.
    DWORD count;
    char* data = HeapAlloc(GetProcessHeap(), 0, 65537);
    if (data && ReadFile(file, data, 65536, &count, NULL)) {
        data[count] = 0;
        char* context = NULL;
        for (char* line = strtok_s(data, "\r\n", &context); line; line = strtok_s(NULL, "\r\n", &context)) {
            char* value = strchr(line, '=');
            if (!value || !value[1]) continue;
            *value++ = 0;
            for (int i = 0; i < 8; ++i) {
                if (strcmp(line, keys[i])) continue;
                WCHAR translated[128];
                if (MultiByteToWideChar(CP_UTF8, MB_ERR_INVALID_CHARS, value, -1, translated, TEXT_CAPACITY(translated)))
                    CopyText(trayLabels[i], translated);
                break;
            }
        }
    }
    if (data) HeapFree(GetProcessHeap(), 0, data);
    CloseHandle(file);
}
static void RefreshLanguage(DWORD preference) {
    LoadLanguage(preference);
    CopyText(tray.szTip, trayLabels[regionRegistered && fullRegistered ? 0 : 6]);
    Shell_NotifyIconW(NIM_MODIFY, &tray);
}
static void RegisterKeys(void) {
    DWORD preference = 0;
    DWORD region = VK_SNAPSHOT, full = 0x30031, count = 0;
    WCHAR legacyPath[1024];
    HANDLE file = CreateFileW(settingsPath, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, NULL, OPEN_EXISTING, 0, NULL);
    if (file == INVALID_HANDLE_VALUE && !FileExists(settingsPath)) {
        DWORD length = ExpandEnvironmentStringsW(L"%LOCALAPPDATA%\\ASnapdo\\settings.json", legacyPath, TEXT_CAPACITY(legacyPath));
        if (length && length <= TEXT_CAPACITY(legacyPath)) file = CreateFileW(legacyPath, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, NULL, OPEN_EXISTING, 0, NULL);
        if (file == INVALID_HANDLE_VALUE) {
            length = ExpandEnvironmentStringsW(L"%LOCALAPPDATA%\\ACapdo\\settings.json", legacyPath, TEXT_CAPACITY(legacyPath));
            if (length && length <= TEXT_CAPACITY(legacyPath)) file = CreateFileW(legacyPath, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, NULL, OPEN_EXISTING, 0, NULL);
        }
    }
    if (file != INVALID_HANDLE_VALUE) {
        char* json = HeapAlloc(GetProcessHeap(), HEAP_ZERO_MEMORY, 65537);
        if (json) {
            if (ReadFile(file, json, 65536, &count, NULL)) {
                region = ReadKey(json, "\"RegionHotkey\"", region);
                full = ReadKey(json, "\"FullscreenHotkey\"", full);
                WCHAR languagePath[1100];
                CopyText(languagePath, basePath); AppendText(languagePath, L"\\language.ini");
                DWORD installId = GetPrivateProfileIntW(L"UI", L"LanguageInstallId", 0, languagePath);
                if (ReadKey(json, "\"LanguageInstallId\"", 0) == installId)
                    preference = ReadKey(json, "\"Language\"", 0);
            }
            HeapFree(GetProcessHeap(), 0, json);
        }
        CloseHandle(file);
    }
    regionRegistered = RegisterOne(1, region); fullRegistered = RegisterOne(2, full);
    RefreshLanguage(preference);
}
static void ReleaseKeys(void) { UnregisterHotKey(window, 1); UnregisterHotKey(window, 2); }
static void Launch(int action) {
    STARTUPINFOW startup = { sizeof(startup) }; PROCESS_INFORMATION process;
    if (editorProcess && WaitForSingleObject(editorProcess, 0) == WAIT_TIMEOUT) {
        editorWindow = NULL; EnumWindows(FindEditor, 0);
        if (editorWindow) { AllowSetForegroundWindow(editorPid); PostMessageW(editorWindow, WM_APP + 41, action, 0); }
        return;
    }
    if (editorProcess) { CloseHandle(editorProcess); editorProcess = NULL; }
    ReleaseKeys();
    CopyText(command, L"\""); AppendText(command, editorPath); AppendText(command, L"\" --managed-tray ");
    AppendText(command, action == 1 ? L"--capture-region" : action == 2 ? L"--capture-full" : action == 3 ? L"--settings" : L"");
    if (CreateProcessW(editorPath, command, NULL, NULL, FALSE, 0, NULL, basePath, &startup, &process)) {
        editorProcess = process.hProcess; editorPid = process.dwProcessId; CloseHandle(process.hThread);
    } else { RegisterKeys(); MessageBoxW(window, trayLabels[7], L"DIMPIK", MB_OK | MB_ICONERROR); }
}
static void Quit(void) {
    quitting = TRUE;
    if (editorProcess && WaitForSingleObject(editorProcess, 0) == WAIT_TIMEOUT) {
        editorWindow = NULL; EnumWindows(FindEditor, 0);
        if (editorWindow) PostMessageW(editorWindow, WM_APP + 42, 0, 0);
    } else { DeleteFileW(sessionPath); DestroyWindow(window); }
}
static LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM w, LPARAM l) {
    if (taskbarCreated && message == taskbarCreated) { EnsureTrayIcon(); return 0; }
    switch (message) {
    case WM_APP + 1: if (!quitting) Launch((int)w); return 0;
    case WM_APP + 2: Quit(); return 0;
    case WM_APP + 3:
        if (w <= 2 && !quitting) RefreshLanguage((DWORD)w);
        return 0;
    case WM_HOTKEY: if (!quitting) Launch((int)w); return 0;
    case WM_TIMER:
        if (w == 1 && !quitting && trayRetryTicks && --trayRetryTicks == 0) EnsureTrayIcon();
        if (quitting && editorProcess && WaitForSingleObject(editorProcess, 0) == WAIT_TIMEOUT) {
            editorWindow = NULL; EnumWindows(FindEditor, 0);
            if (editorWindow) PostMessageW(editorWindow, WM_APP + 42, 0, 0);
        }
        if (editorProcess && WaitForSingleObject(editorProcess, 0) != WAIT_TIMEOUT) {
            CloseHandle(editorProcess); editorProcess = NULL;
            if (quitting) { DeleteFileW(sessionPath); DestroyWindow(window); } else RegisterKeys();
        }
        return 0;
    case WM_APP + 10:
        if (l == WM_LBUTTONDBLCLK) Launch(0);
        if (l == WM_RBUTTONUP || l == WM_CONTEXTMENU) {
            POINT point; HMENU menu = CreatePopupMenu(); UINT selected;
            for (int i = 1; i <= 4; ++i) AppendMenuW(menu, MF_STRING, 9 + i, trayLabels[i]);
            AppendMenuW(menu, MF_SEPARATOR, 0, NULL); AppendMenuW(menu, MF_STRING, 14, trayLabels[5]);
            GetCursorPos(&point); SetForegroundWindow(hwnd);
            selected = TrackPopupMenu(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON, point.x, point.y, 0, hwnd, NULL);
            DestroyMenu(menu); PostMessageW(hwnd, WM_NULL, 0, 0);
            if (selected == 14) Quit(); else if (selected >= 10 && selected <= 13) Launch(selected - 10);
        }
        return 0;
    case WM_CLOSE: Quit(); return 0;
    case WM_DESTROY: ReleaseKeys(); Shell_NotifyIconW(NIM_DELETE, &tray); PostQuitMessage(0); return 0;
    }
    return DefWindowProcW(hwnd, message, w, l);
}
int WINAPI wWinMain(HINSTANCE instance, HINSTANCE previous, PWSTR arguments, int showCommand) {
    (void)instance; (void)previous; (void)arguments; (void)showCommand;
    WNDCLASSW wc = { 0 }; MSG message; WCHAR* last; HWND existing; int argc = 0; WCHAR** argv;
    BOOL background = FALSE; BOOL enableStartup = FALSE; BOOL testStartup = FALSE; DWORD mutexStatus, legacyMutexStatus;
    HANDLE mutex, legacyMutex; DWORD pathLength;
    // Exclude the working directory and PATH from subsequent DLL searches.
    if (!SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_DEFAULT_DIRS)) ExitProcess(GetLastError());
    argv = CommandLineToArgvW(GetCommandLineW(), &argc);
    if (!argv) ExitProcess(GetLastError());
    for (int i = 1; i < argc; i++) {
        if (!lstrcmpW(argv[i], L"--background")) background = TRUE;
        if (!lstrcmpW(argv[i], L"--enable-startup")) enableStartup = TRUE;
        if (!lstrcmpW(argv[i], L"--enable-startup-test")) { enableStartup = TRUE; testStartup = TRUE; }
    }
    LocalFree(argv);
    if (enableStartup) {
        HKEY key; LONG result;
        pathLength = GetModuleFileNameW(NULL, editorPath, TEXT_CAPACITY(editorPath));
        if (!pathLength || pathLength >= TEXT_CAPACITY(editorPath)) ExitProcess(ERROR_BUFFER_OVERFLOW);
        CopyText(command, L"\""); AppendText(command, editorPath); AppendText(command, L"\" --background");
        const WCHAR* name = testStartup ? L"DIMPIK-InstallSmoke" : L"DIMPIK";
        if (lstrlenW(command) > 260) ExitProcess(ERROR_FILENAME_EXCED_RANGE);
        result = RegCreateKeyExW(HKEY_CURRENT_USER, L"Software\\Microsoft\\Windows\\CurrentVersion\\Run", 0, NULL, 0, KEY_SET_VALUE | KEY_QUERY_VALUE, NULL, &key, NULL);
        if (result != ERROR_SUCCESS) ExitProcess(result);
        DWORD size = (lstrlenW(command) + 1) * sizeof(WCHAR);
        result = RegSetValueExW(key, name, 0, REG_SZ, (BYTE*)command, size);
        DWORD actual = sizeof(basePath);
        if (result == ERROR_SUCCESS)
            result = RegGetValueW(key, NULL, name, RRF_RT_REG_SZ, NULL, basePath, &actual);
        if (result == ERROR_SUCCESS && (actual != size || lstrcmpW(basePath, command)))
            result = ERROR_INVALID_DATA;
        if (result == ERROR_SUCCESS && !testStartup) RegDeleteValueW(key, L"ASnapdo");
        RegCloseKey(key);
        if (result != ERROR_SUCCESS) ExitProcess(result);

        // Read only. Never override the user's Windows startup preference.
        BYTE approval[64];
        actual = sizeof(approval);
        result = RegGetValueW(HKEY_CURRENT_USER,
            L"Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run",
            name, RRF_RT_REG_BINARY, NULL, approval, &actual);
        if (result == ERROR_SUCCESS && actual >= 4 && (approval[0] == 3 || approval[0] == 7))
            ExitProcess(10001); // Installer: registered but disabled in Windows.
        ExitProcess(0);
    }
    mutex = CreateMutexW(NULL, TRUE, L"Local\\DIMPIK.NativeTray"); mutexStatus = GetLastError();
    legacyMutex = CreateMutexW(NULL, TRUE, L"Local\\ASnapdo.NativeTray"); legacyMutexStatus = GetLastError();
    if (mutexStatus == ERROR_ALREADY_EXISTS || legacyMutexStatus == ERROR_ALREADY_EXISTS || (existing = FindWindowW(CLASS_NAME, NULL)) != NULL) {
        existing = FindWindowW(CLASS_NAME, NULL); if (existing && !background) PostMessageW(existing, WM_APP + 1, 0, 0);
        if (mutex) CloseHandle(mutex); if (legacyMutex) CloseHandle(legacyMutex); ExitProcess(0);
    }
    pathLength = GetModuleFileNameW(NULL, basePath, TEXT_CAPACITY(basePath));
    if (!pathLength || pathLength >= TEXT_CAPACITY(basePath)) ExitProcess(ERROR_BUFFER_OVERFLOW);
    last = basePath;
    for (WCHAR* p = basePath; *p; p++) if (*p == L'\\') last = p;
    *last = 0; CopyText(editorPath, basePath); AppendText(editorPath, L"\\editor\\DIMPIK.exe");
    pathLength = GetEnvironmentVariableW(L"DIMPIK_DATA_DIR", settingsPath, TEXT_CAPACITY(settingsPath));
    if (!pathLength) pathLength = GetEnvironmentVariableW(L"ASNAPDO_DATA_DIR", settingsPath, TEXT_CAPACITY(settingsPath));
    if (pathLength >= TEXT_CAPACITY(settingsPath)) ExitProcess(ERROR_BUFFER_OVERFLOW);
    if (!pathLength) {
        pathLength = ExpandEnvironmentStringsW(L"%LOCALAPPDATA%", settingsPath, TEXT_CAPACITY(settingsPath));
        if (!pathLength || pathLength > TEXT_CAPACITY(settingsPath)) ExitProcess(ERROR_BUFFER_OVERFLOW);
        AppendText(settingsPath, L"\\DIMPIK");
    }
    CreateDirectoryW(settingsPath, NULL);
    CopyText(sessionPath, settingsPath); AppendText(sessionPath, L"\\session.json"); AppendText(settingsPath, L"\\settings.json");
    // A new tray process starts a fresh app session; discard tabs left by a previous run.
    DeleteFileW(sessionPath);
    wc.lpfnWndProc = WindowProc; wc.hInstance = GetModuleHandleW(NULL); wc.lpszClassName = CLASS_NAME;
    wc.hIcon = LoadIconW(wc.hInstance, MAKEINTRESOURCEW(1)); RegisterClassW(&wc);
    window = CreateWindowExW(0, CLASS_NAME, L"DIMPIK", WS_OVERLAPPED, 0, 0, 0, 0, NULL, NULL, wc.hInstance, NULL);
    if (!window) ExitProcess(GetLastError());
    taskbarCreated = RegisterWindowMessageW(L"TaskbarCreated");
    tray.cbSize = sizeof(tray); tray.hWnd = window; tray.uID = 1; tray.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
    tray.uCallbackMessage = WM_APP + 10;
    tray.hIcon = (HICON)LoadImageW(wc.hInstance, MAKEINTRESOURCEW(1), IMAGE_ICON, GetSystemMetrics(SM_CXSMICON), GetSystemMetrics(SM_CYSMICON), LR_SHARED);
    if (!tray.hIcon) tray.hIcon = wc.hIcon;
    RegisterKeys(); EnsureTrayIcon(); SetTimer(window, 1, 500, NULL);
    if (!background) Launch(0);
    while (GetMessageW(&message, NULL, 0, 0) > 0) { TranslateMessage(&message); DispatchMessageW(&message); }
    if (editorProcess) CloseHandle(editorProcess); if (mutex) CloseHandle(mutex); if (legacyMutex) CloseHandle(legacyMutex); ExitProcess(0);
}
