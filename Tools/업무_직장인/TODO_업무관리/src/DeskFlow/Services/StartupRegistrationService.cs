using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Windows.ApplicationModel;

namespace DeskFlow.Services;

public sealed record StartupRegistrationState(bool IsEnabled, bool CanChange, string? NoticeKey = null);

public sealed class StartupRegistrationService
{
    private const string StartupTaskId = "TavloStartup";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "Konsla99.Tavlo";
    private const int AppModelErrorNoPackage = 15700;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, nint packageFullName);

    public Task<StartupRegistrationState> GetStateAsync() => IsPackagedApplication()
        ? GetPackagedStateAsync()
        : Task.FromResult(GetLocalState());

    public async Task<StartupRegistrationState> SetEnabledAsync(bool enabled)
    {
        if (!IsPackagedApplication())
        {
            SetLocalEnabled(enabled);
            return GetLocalState();
        }

        var startupTask = await StartupTask.GetAsync(StartupTaskId);
        var currentState = CreateState(startupTask.State);
        if (!currentState.CanChange)
            return currentState;

        if (enabled)
            return CreateState(await startupTask.RequestEnableAsync());

        if (startupTask.State == StartupTaskState.Enabled)
            startupTask.Disable();

        return CreateState(startupTask.State);
    }

    private static bool IsPackagedApplication()
    {
        uint packageFullNameLength = 0;
        return GetCurrentPackageFullName(ref packageFullNameLength, nint.Zero) != AppModelErrorNoPackage;
    }

    private static async Task<StartupRegistrationState> GetPackagedStateAsync()
    {
        var startupTask = await StartupTask.GetAsync(StartupTaskId);
        return CreateState(startupTask.State);
    }

    private static StartupRegistrationState CreateState(StartupTaskState state) => state switch
    {
        StartupTaskState.Disabled => new(false, true),
        StartupTaskState.Enabled => new(true, true),
        StartupTaskState.DisabledByUser => new(false, false, "Startup_DisabledByUser"),
        StartupTaskState.DisabledByPolicy => new(false, false, "Startup_DisabledByPolicy"),
        StartupTaskState.EnabledByPolicy => new(true, false, "Startup_EnabledByPolicy"),
        _ => new(false, false, "Startup_DisabledByPolicy")
    };

    private static StartupRegistrationState GetLocalState()
    {
        using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        var command = runKey?.GetValue(RunValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        return new(command is string value && !string.IsNullOrWhiteSpace(value), true);
    }

    private static void SetLocalEnabled(bool enabled)
    {
        if (!enabled)
        {
            using var existingRunKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            existingRunKey?.DeleteValue(RunValueName, throwOnMissingValue: false);
            return;
        }

        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath))
            throw new InvalidOperationException("앱 실행 파일 경로를 확인할 수 없습니다.");

        var command = $"\"{executablePath}\"";
        if (command.Length > 260)
            throw new InvalidOperationException("앱 실행 경로가 Windows 시작 명령 길이 제한을 초과합니다.");

        using var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
                           ?? throw new IOException("현재 사용자 시작 설정을 열 수 없습니다.");
        runKey.SetValue(RunValueName, command, RegistryValueKind.String);
    }
}
