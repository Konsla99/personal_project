$ErrorActionPreference = 'Stop'

$repositoryRoot = (Get-Location).Path
$dataDirectory = Join-Path $env:LOCALAPPDATA 'DeskFlow'
$workspacePath = Join-Path $dataDirectory 'workspace.json'
$settingsPath = Join-Path $dataDirectory 'user-settings.json'
$applicationPath = Join-Path $repositoryRoot 'src\DeskFlow\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\DeskFlow.exe'
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backupDirectory = Join-Path $env:TEMP "Tavlo-Store-Original-$timestamp"
$sampleDirectory = Join-Path $env:TEMP "Tavlo-Store-Sample-$timestamp"
$koreanScreenshot = Join-Path $repositoryRoot 'artifacts\store-listing\ko-KR\01-calendar.png'
$englishScreenshot = Join-Path $repositoryRoot 'artifacts\store-listing\en-US\01-calendar.png'

if (-not (Test-Path -LiteralPath $workspacePath) -or -not (Test-Path -LiteralPath $settingsPath)) {
    throw 'The existing Tavlo workspace or settings file is missing.'
}
if (-not (Test-Path -LiteralPath $applicationPath)) {
    throw "The built Tavlo executable is missing: $applicationPath"
}

function Stop-TavloForCapture {
    $running = @(Get-Process -Name 'DeskFlow' -ErrorAction SilentlyContinue)
    foreach ($process in $running) {
        $process.Refresh()
        if ($process.MainWindowHandle -ne 0) {
            $null = $process.CloseMainWindow()
        }
    }

    $deadline = [DateTime]::UtcNow.AddSeconds(15)
    do {
        Start-Sleep -Milliseconds 300
        $remaining = @(Get-Process -Name 'DeskFlow' -ErrorAction SilentlyContinue)
    } while ($remaining.Count -gt 0 -and [DateTime]::UtcNow -lt $deadline)

    if ($remaining.Count -gt 0) {
        throw 'Tavlo did not close normally. No workspace files were changed.'
    }
}

Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

public static class TavloPrintWindowCapture
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left; public int Top; public int Right; public int Bottom; }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool ShowWindow(IntPtr hWnd, int command);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("gdi32.dll", SetLastError = true)]
    public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll", SetLastError = true)]
    public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int width, int height);

    [DllImport("gdi32.dll", SetLastError = true)]
    public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

    [DllImport("gdi32.dll", SetLastError = true)]
    public static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll", SetLastError = true)]
    public static extern bool DeleteDC(IntPtr hdc);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint flags);
}
'@

function New-SampleTask {
    param(
        [string]$Id,
        [string]$Title,
        [string]$Detail,
        [string]$Status,
        [string]$Type,
        [int]$DueOffset,
        [string[]]$Labels,
        [AllowNull()][string]$ParentId = $null
    )

    $today = [DateTime]::Today
    $normalizedParentId = if ([string]::IsNullOrWhiteSpace($ParentId)) { $null } else { $ParentId }
    return [ordered]@{
        Id = $Id
        Title = $Title
        Detail = $Detail
        Status = $Status
        Type = $Type
        StartDate = $today.ToString('yyyy-MM-ddTHH:mm:ss')
        DueDate = $today.AddDays($DueOffset).ToString('yyyy-MM-ddTHH:mm:ss')
        ModifiedAt = [DateTime]::Now.ToString('O')
        CompletedAt = $null
        ParentId = $normalizedParentId
        Labels = @($Labels)
        DeadlinePhases = @()
        References = @()
    }
}

function New-SampleWorkspace {
    param([ValidateSet('ko', 'en')][string]$Language)

    $isKorean = $Language -eq 'ko'
    $today = [DateTime]::Today
    $rootId = '2389dfaa-8125-4cf9-9fa5-2c4a2b3d0101'
    $childId = '2389dfaa-8125-4cf9-9fa5-2c4a2b3d0102'
    $task1 = New-SampleTask $rootId $(if ($isKorean) { 'Tavlo 1.0.3 업데이트 준비' } else { 'Prepare Tavlo 1.0.3 update' }) $(if ($isKorean) { "# 업데이트 체크리스트`n`n- [x] 언어별 화면 확인`n- [ ] 릴리스 문구 최종 검토" } else { "# Update checklist`n`n- [x] Review both interface languages`n- [ ] Finalize release copy" }) 'in-progress' '업무' 2 @($(if ($isKorean) { '출시' } else { 'Release' }))
    $task1.DeadlinePhases = @(
        [ordered]@{ Id = '2389dfaa-8125-4cf9-9fa5-2c4a2b3d1101'; Name = $(if ($isKorean) { '작성' } else { 'Draft' }); StartDate = $today.ToString('yyyy-MM-ddTHH:mm:ss'); EndDate = $today.AddDays(1).ToString('yyyy-MM-ddTHH:mm:ss'); Color = '#4968E8' },
        [ordered]@{ Id = '2389dfaa-8125-4cf9-9fa5-2c4a2b3d1102'; Name = $(if ($isKorean) { '검토' } else { 'Review' }); StartDate = $today.AddDays(2).ToString('yyyy-MM-ddTHH:mm:ss'); EndDate = $today.AddDays(4).ToString('yyyy-MM-ddTHH:mm:ss'); Color = '#35A66F' }
    )
    $task1.References = @(
        [ordered]@{ Id = '2389dfaa-8125-4cf9-9fa5-2c4a2b3d2101'; Kind = 0; Description = $(if ($isKorean) { '출시 점검표' } else { 'Release checklist' }); Location = (Join-Path $sampleDirectory 'Release-checklist.txt') },
        [ordered]@{ Id = '2389dfaa-8125-4cf9-9fa5-2c4a2b3d2102'; Kind = 1; Description = $(if ($isKorean) { '참고 자료 폴더' } else { 'Reference folder' }); Location = (Join-Path $sampleDirectory 'Reference') }
    )

    $task2 = New-SampleTask $childId $(if ($isKorean) { '한국어·영어 문구 검토' } else { 'Review Korean and English copy' }) $(if ($isKorean) { '목록과 상세 화면의 문구를 확인합니다.' } else { 'Review the wording in the list and detail views.' }) 'not-started' '검토' 1 @($(if ($isKorean) { '문서' } else { 'Copy' })) $rootId
    $task3 = New-SampleTask '2389dfaa-8125-4cf9-9fa5-2c4a2b3d0103' $(if ($isKorean) { '출시 일정 확인' } else { 'Review the release schedule' }) $(if ($isKorean) { '주요 날짜와 단계별 진행 상황을 확인합니다.' } else { 'Check key dates and progress phases.' }) 'waiting' '회의' 4 @($(if ($isKorean) { '일정' } else { 'Schedule' }))
    $task4 = New-SampleTask '2389dfaa-8125-4cf9-9fa5-2c4a2b3d0104' $(if ($isKorean) { '내보내기 흐름 점검' } else { 'Review the export flow' }) $(if ($isKorean) { 'JSON 백업과 CSV 내보내기를 확인했습니다.' } else { 'JSON backup and CSV export are ready.' }) 'completed' '검토' 0 @($(if ($isKorean) { '완료' } else { 'Done' }))
    $task4.CompletedAt = $today.AddDays(-1).ToString('yyyy-MM-ddTHH:mm:ss')
    $task5 = New-SampleTask '2389dfaa-8125-4cf9-9fa5-2c4a2b3d0105' $(if ($isKorean) { 'Store 화면 자료 준비' } else { 'Prepare Store screenshots' }) $(if ($isKorean) { '공개용 화면을 점검합니다.' } else { 'Review the public-facing app screens.' }) 'in-progress' '문서작성' 6 @($(if ($isKorean) { 'Store' } else { 'Store' }))

    $labelNames = if ($isKorean) { @('출시', '문서', '일정', '완료', 'Store') } else { @('Release', 'Copy', 'Schedule', 'Done', 'Store') }
    $labelColors = @('#4968E8', '#8B5CF6', '#D97706', '#35A66F', '#0EA5E9')
    $labels = for ($index = 0; $index -lt $labelNames.Count; $index++) {
        [ordered]@{ Id = ([guid]::NewGuid().ToString()); Name = $labelNames[$index]; Color = $labelColors[$index] }
    }

    return [ordered]@{
        SchemaVersion = 1
        SubtaskDisplayDepth = 2
        WorkItems = @($task1, $task2, $task3, $task4, $task5)
        WorkTypes = @('업무', '회의', '문서작성', '검토', '학습', '개인 프로젝트')
        Labels = @($labels)
        ViewTabs = @()
        Statuses = @(
            [ordered]@{ Id = 'not-started'; Name = '미착수'; Color = '#64748B'; IsCompleted = $false },
            [ordered]@{ Id = 'in-progress'; Name = '진행 중'; Color = '#4968E8'; IsCompleted = $false },
            [ordered]@{ Id = 'waiting'; Name = '대기'; Color = '#D97706'; IsCompleted = $false },
            [ordered]@{ Id = 'completed'; Name = '완료'; Color = '#35A66F'; IsCompleted = $true }
        )
    }
}

function Write-SampleFiles {
    param([ValidateSet('ko', 'en')][string]$Language)

    $workspace = New-SampleWorkspace -Language $Language
    $workspaceJson = ConvertTo-Json -InputObject $workspace -Depth 25
    [IO.File]::WriteAllText($workspacePath, $workspaceJson, [Text.UTF8Encoding]::new($false))

    $settings = [ordered]@{
        LanguageCode = $Language
        IsWorkspaceContextPanelCollapsed = $false
        IsTaskDetailsPanelCollapsed = $false
    }
    $settingsJson = ConvertTo-Json -InputObject $settings -Depth 5
    [IO.File]::WriteAllText($settingsPath, $settingsJson, [Text.UTF8Encoding]::new($false))
}

function Start-And-Capture {
    param([ValidateSet('ko', 'en')][string]$Language, [string]$ScreenshotPath)

    $process = Start-Process -FilePath $applicationPath -WorkingDirectory (Split-Path -Parent $applicationPath) -WindowStyle Normal -PassThru
    $deadline = [DateTime]::UtcNow.AddSeconds(20)
    do {
        Start-Sleep -Milliseconds 400
        $process.Refresh()
    } while ($process.MainWindowHandle -eq 0 -and [DateTime]::UtcNow -lt $deadline)

    if ($process.MainWindowHandle -eq 0) {
        throw "Tavlo did not open a main window for the $Language capture."
    }

    $windowHandle = $process.MainWindowHandle
    $null = [TavloPrintWindowCapture]::ShowWindow($windowHandle, 3)
    $null = [TavloPrintWindowCapture]::SetForegroundWindow($windowHandle)
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    do {
        Start-Sleep -Milliseconds 250
        $bounds = [TavloPrintWindowCapture+Rect]::new()
        $boundsAvailable = [TavloPrintWindowCapture]::GetWindowRect($windowHandle, [ref]$bounds)
        $width = if ($boundsAvailable) { $bounds.Right - $bounds.Left } else { 0 }
        $height = if ($boundsAvailable) { $bounds.Bottom - $bounds.Top } else { 0 }
    } while (($width -lt 1366 -or $height -lt 768) -and [DateTime]::UtcNow -lt $deadline)

    $bounds = [TavloPrintWindowCapture+Rect]::new()
    if ($width -lt 1366 -or $height -lt 768 -or -not [TavloPrintWindowCapture]::GetWindowRect($windowHandle, [ref]$bounds)) {
        throw "Could not read the Tavlo window bounds for the $Language capture."
    }

    $width = $bounds.Right - $bounds.Left
    $height = $bounds.Bottom - $bounds.Top
    if ($width -lt 1366 -or $height -lt 768) {
        throw "Window size ${width}x${height} is below 1366x768."
    }

    $screenDc = [TavloPrintWindowCapture]::GetDC([IntPtr]::Zero)
    $memoryDc = [TavloPrintWindowCapture]::CreateCompatibleDC($screenDc)
    $bitmapHandle = [TavloPrintWindowCapture]::CreateCompatibleBitmap($screenDc, $width, $height)
    $previousBitmap = [IntPtr]::Zero
    try {
        if ($screenDc -eq [IntPtr]::Zero -or $memoryDc -eq [IntPtr]::Zero -or $bitmapHandle -eq [IntPtr]::Zero) {
            throw 'Windows could not allocate a bitmap for the Tavlo screenshot.'
        }
        $previousBitmap = [TavloPrintWindowCapture]::SelectObject($memoryDc, $bitmapHandle)
        if (-not [TavloPrintWindowCapture]::PrintWindow($windowHandle, $memoryDc, 2)) {
            throw "Windows could not capture the Tavlo window for the $Language screenshot."
        }

        $bitmapSource = [System.Windows.Interop.Imaging]::CreateBitmapSourceFromHBitmap(
            $bitmapHandle,
            [IntPtr]::Zero,
            [System.Windows.Int32Rect]::Empty,
            [System.Windows.Media.Imaging.BitmapSizeOptions]::FromEmptyOptions())
        $bitmapSource.Freeze()
        $encoder = [System.Windows.Media.Imaging.PngBitmapEncoder]::new()
        $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmapSource))
        $stream = [IO.File]::Create($ScreenshotPath)
        try { $encoder.Save($stream) }
        finally { $stream.Dispose() }

        if ($bitmapSource.PixelWidth -lt 1366 -or $bitmapSource.PixelHeight -lt 768) {
            throw "The $Language screenshot is below 1366x768."
        }
        Write-Output ("{0}: {1}x{2}, {3} bytes" -f $Language, $bitmapSource.PixelWidth, $bitmapSource.PixelHeight, (Get-Item -LiteralPath $ScreenshotPath).Length)
    }
    finally {
        if ($previousBitmap -ne [IntPtr]::Zero -and $memoryDc -ne [IntPtr]::Zero) { $null = [TavloPrintWindowCapture]::SelectObject($memoryDc, $previousBitmap) }
        if ($bitmapHandle -ne [IntPtr]::Zero) { $null = [TavloPrintWindowCapture]::DeleteObject($bitmapHandle) }
        if ($memoryDc -ne [IntPtr]::Zero) { $null = [TavloPrintWindowCapture]::DeleteDC($memoryDc) }
        if ($screenDc -ne [IntPtr]::Zero) { $null = [TavloPrintWindowCapture]::ReleaseDC([IntPtr]::Zero, $screenDc) }
    }

    Stop-TavloForCapture
}

New-Item -ItemType Directory -Path $backupDirectory -Force | Out-Null
New-Item -ItemType Directory -Path (Split-Path -Parent $koreanScreenshot) -Force | Out-Null
New-Item -ItemType Directory -Path (Split-Path -Parent $englishScreenshot) -Force | Out-Null

$wasRunning = @(Get-Process -Name 'DeskFlow' -ErrorAction SilentlyContinue).Count -gt 0
Stop-TavloForCapture
Copy-Item -LiteralPath $workspacePath -Destination (Join-Path $backupDirectory 'workspace.json')
Copy-Item -LiteralPath $settingsPath -Destination (Join-Path $backupDirectory 'user-settings.json')
$originalWorkspaceHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $workspacePath).Hash
$originalSettingsHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $settingsPath).Hash
$backupWorkspaceHash = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $backupDirectory 'workspace.json')).Hash
$backupSettingsHash = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $backupDirectory 'user-settings.json')).Hash
if ($originalWorkspaceHash -ne $backupWorkspaceHash -or $originalSettingsHash -ne $backupSettingsHash) {
    throw 'The byte-exact backup did not match the original workspace and settings files.'
}

New-Item -ItemType Directory -Path $sampleDirectory -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $sampleDirectory 'Reference') -Force | Out-Null
Set-Content -LiteralPath (Join-Path $sampleDirectory 'Release-checklist.txt') -Value 'Synthetic screenshot sample only.' -Encoding utf8

try {
    Write-SampleFiles -Language 'ko'
    $appAssemblyPath = Join-Path (Split-Path -Parent $applicationPath) 'DeskFlow.dll'
    $appAssembly = [Reflection.Assembly]::LoadFrom($appAssemblyPath)
    $workspaceType = $appAssembly.GetType('DeskFlow.Models.WorkspaceData', $true)
    $sampleJson = [IO.File]::ReadAllText($workspacePath)
    try {
        $null = [System.Text.Json.JsonSerializer]::Deserialize(
            $sampleJson,
            $workspaceType,
            [System.Text.Json.JsonSerializerOptions]::new())
    }
    catch {
        throw "Synthetic workspace did not match Tavlo's data model: $($_.Exception.ToString())"
    }
    Start-And-Capture -Language 'ko' -ScreenshotPath $koreanScreenshot
    Write-SampleFiles -Language 'en'
    Start-And-Capture -Language 'en' -ScreenshotPath $englishScreenshot
}
finally {
    try { Stop-TavloForCapture } catch { }
    Copy-Item -LiteralPath (Join-Path $backupDirectory 'workspace.json') -Destination $workspacePath -Force
    Copy-Item -LiteralPath (Join-Path $backupDirectory 'user-settings.json') -Destination $settingsPath -Force
    $restoredWorkspaceHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $workspacePath).Hash
    $restoredSettingsHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $settingsPath).Hash
    if ($restoredWorkspaceHash -ne $originalWorkspaceHash -or $restoredSettingsHash -ne $originalSettingsHash) {
        throw 'The original workspace and settings could not be restored byte-for-byte.'
    }

    $safeSampleDirectory = [IO.Path]::GetFullPath($sampleDirectory)
    $safeTempPrefix = [IO.Path]::GetFullPath($env:TEMP).TrimEnd('\') + '\'
    if (-not $safeSampleDirectory.StartsWith($safeTempPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove a sample path outside TEMP: $safeSampleDirectory"
    }
    Remove-Item -LiteralPath $safeSampleDirectory -Recurse -Force

    if ($wasRunning) {
        $null = Start-Process -FilePath $applicationPath -WorkingDirectory (Split-Path -Parent $applicationPath) -WindowStyle Normal -PassThru
    }
    Write-Output "Restored workspace SHA256: $restoredWorkspaceHash"
    Write-Output "Restored settings SHA256: $restoredSettingsHash"
    Write-Output "Original data backup: $backupDirectory"
}
