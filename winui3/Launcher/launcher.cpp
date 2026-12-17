#include <windows.h>
#include <urlmon.h>
#include <shlobj.h>
#include <string>
#pragma comment(lib, "urlmon.lib")
#pragma comment(lib, "shell32.lib")

static bool ArabicUI() { return PRIMARYLANGID(GetUserDefaultUILanguage()) == LANG_ARABIC; }

static void Fail(const wchar_t* ar, const wchar_t* en) {
    MessageBoxW(nullptr, ArabicUI() ? ar : en, L"SlimBrave Neo", MB_OK | MB_ICONERROR);
}

static bool Exists(const std::wstring& p) { return GetFileAttributesW(p.c_str()) != INVALID_FILE_ATTRIBUTES; }

static std::wstring EnvVar(const wchar_t* name) {
    wchar_t buf[MAX_PATH];
    DWORD n = GetEnvironmentVariableW(name, buf, MAX_PATH);
    return (n > 0 && n < MAX_PATH) ? std::wstring(buf) : L"";
}

static bool RootHasDotNet8(const std::wstring& root) {
    if (root.empty()) return false;
    std::wstring pattern = root + L"\\shared\\Microsoft.WindowsDesktop.App\\8.*";
    WIN32_FIND_DATAW fd; HANDLE h = FindFirstFileW(pattern.c_str(), &fd);
    if (h == INVALID_HANDLE_VALUE) return false;
    FindClose(h); return true;
}

// Returns the dotnet root that holds the .NET 8 Windows Desktop runtime, or empty.
// Checks DOTNET_ROOT, the machine install, and per-user installs.
static std::wstring FindDotNet8Root() {
    std::wstring candidates[] = {
        EnvVar(L"DOTNET_ROOT_X64"),
        EnvVar(L"DOTNET_ROOT(x64)"),
        EnvVar(L"DOTNET_ROOT"),
    };
    for (const auto& root : candidates)
        if (RootHasDotNet8(root)) return root;
    std::wstring pf = EnvVar(L"ProgramFiles");
    if (!pf.empty() && RootHasDotNet8(pf + L"\\dotnet")) return pf + L"\\dotnet";
    std::wstring local = EnvVar(L"LOCALAPPDATA");
    if (!local.empty() && RootHasDotNet8(local + L"\\Microsoft\\dotnet"))
        return local + L"\\Microsoft\\dotnet";
    std::wstring profile = EnvVar(L"USERPROFILE");
    if (!profile.empty() && RootHasDotNet8(profile + L"\\.dotnet"))
        return profile + L"\\.dotnet";
    return L"";
}

static bool HasDotNet8() { return !FindDotNet8Root().empty(); }

static bool HasWinAppRuntime16In(HKEY root) {
    const wchar_t* subKey =
        L"SOFTWARE\\Classes\\Local Settings\\Software\\Microsoft\\Windows\\CurrentVersion\\AppModel\\Repository\\Packages";
    HKEY key;
    if (RegOpenKeyExW(root, subKey, 0, KEY_READ, &key) != ERROR_SUCCESS) return false;
    const std::wstring prefix = L"Microsoft.WindowsAppRuntime.1.6_";
    bool found = false;
    for (DWORD i = 0;; i++) {
        wchar_t name[512]; DWORD len = 512;
        LONG r = RegEnumKeyExW(key, i, name, &len, nullptr, nullptr, nullptr, nullptr);
        if (r != ERROR_SUCCESS) break;
        std::wstring package(name, len);
        if (package.rfind(prefix, 0) == 0 && package.find(L"_x64__") != std::wstring::npos) {
            found = true;
            break;
        }
    }
    RegCloseKey(key);
    return found;
}

static bool HasWinAppRuntime16() {
    return HasWinAppRuntime16In(HKEY_LOCAL_MACHINE) || HasWinAppRuntime16In(HKEY_CURRENT_USER);
}

static bool DownloadAndRun(const wchar_t* url, const wchar_t* fileName, const wchar_t* args) {
    wchar_t temp[MAX_PATH]; GetTempPathW(MAX_PATH, temp);
    std::wstring path = std::wstring(temp) + fileName;
    if (FAILED(URLDownloadToFileW(nullptr, url, path.c_str(), 0, nullptr))) return false;
    SHELLEXECUTEINFOW sei{}; sei.cbSize = sizeof(sei); sei.fMask = SEE_MASK_NOCLOSEPROCESS;
    sei.lpFile = path.c_str(); sei.lpParameters = args; sei.nShow = SW_HIDE;
    if (!ShellExecuteExW(&sei)) return false;
    WaitForSingleObject(sei.hProcess, INFINITE);
    DWORD code = 1; GetExitCodeProcess(sei.hProcess, &code);
    CloseHandle(sei.hProcess);
    return code == 0 || code == 3010;
}

static bool EnsureRuntimes() {
    std::wstring dotnetRoot = FindDotNet8Root();
    if (dotnetRoot.empty()) {
        if (!DownloadAndRun(L"https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe",
                            L"windowsdesktop-runtime-win-x64.exe", L"/install /quiet /norestart") ||
            (dotnetRoot = FindDotNet8Root()).empty()) {
            Fail(L"تعذر تثبيت .NET 8 Desktop Runtime من مايكروسوفت. تحقق من الاتصال بالإنترنت ثم حاول مرة أخرى.",
                 L"Could not install the .NET 8 Desktop Runtime from Microsoft. Check your internet connection and try again.");
            return false;
        }
    }
    // A per-user runtime is not where the app host looks by default, so point
    // the child process at the root we actually found.
    if (EnvVar(L"DOTNET_ROOT").empty())
        SetEnvironmentVariableW(L"DOTNET_ROOT", dotnetRoot.c_str());
    // Only the standalone Microsoft.WindowsAppRuntime.1.6 package counts here.
    // The CBS variant (Microsoft.WindowsAppRuntime.CBS.1.6) does not satisfy
    // the app, so when the standalone package is absent it gets installed.
    if (!HasWinAppRuntime16()) {
        if (!DownloadAndRun(L"https://aka.ms/windowsappsdk/1.6/latest/windowsappruntimeinstall-x64.exe",
                            L"windowsappruntimeinstall-x64.exe", L"--quiet --force") || !HasWinAppRuntime16()) {
            Fail(L"تعذر تثبيت Windows App SDK 1.6 من مايكروسوفت. تحقق من الاتصال بالإنترنت ثم حاول مرة أخرى.",
                 L"Could not install Windows App SDK 1.6 from Microsoft. Check your internet connection and try again.");
            return false;
        }
    }
    return true;
}

static std::wstring ExtractApp() {
    wchar_t local[MAX_PATH];
    if (FAILED(SHGetFolderPathW(nullptr, CSIDL_LOCAL_APPDATA, nullptr, 0, local))) return L"";
    std::wstring dir = std::wstring(local) + L"\\SlimBraveNeo\\app-1.5.0";
    CreateDirectoryW((std::wstring(local) + L"\\SlimBraveNeo").c_str(), nullptr);
    CreateDirectoryW(dir.c_str(), nullptr);
    std::wstring exe = dir + L"\\SlimBraveNeo.exe";
    HRSRC res = FindResourceW(nullptr, MAKEINTRESOURCEW(101), RT_RCDATA);
    if (!res) return L"";
    DWORD size = SizeofResource(nullptr, res);
    WIN32_FILE_ATTRIBUTE_DATA attr{};
    if (GetFileAttributesExW(exe.c_str(), GetFileExInfoStandard, &attr) && attr.nFileSizeLow == size)
        return exe;
    HGLOBAL loaded = LoadResource(nullptr, res);
    const void* data = LockResource(loaded);
    HANDLE file = CreateFileW(exe.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (file == INVALID_HANDLE_VALUE) return exe;
    DWORD written = 0; WriteFile(file, data, size, &written, nullptr); CloseHandle(file);
    return written == size ? exe : L"";
}

int WINAPI wWinMain(HINSTANCE, HINSTANCE, LPWSTR cmdLine, int) {
    if (!EnsureRuntimes()) return 1;
    std::wstring exe = ExtractApp();
    if (exe.empty()) {
        Fail(L"تعذر تجهيز ملفات التطبيق.", L"Could not prepare the app files.");
        return 1;
    }
    std::wstring command = L"\"" + exe + L"\"";
    if (cmdLine && *cmdLine) command += L" " + std::wstring(cmdLine);
    STARTUPINFOW si{}; si.cb = sizeof(si); PROCESS_INFORMATION pi{};
    if (!CreateProcessW(nullptr, command.data(), nullptr, nullptr, FALSE, 0, nullptr, nullptr, &si, &pi)) {
        Fail(L"تعذر تشغيل التطبيق.", L"Could not start the app.");
        return 1;
    }
    CloseHandle(pi.hThread); CloseHandle(pi.hProcess);
    return 0;
}
