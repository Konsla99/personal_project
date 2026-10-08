[CmdletBinding()]
param(
    [string]$DotnetPath = 'dotnet',
    [string]$WindowsSdkVersion
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$packageProjectDirectory = $PSScriptRoot
$appProjectPath = Join-Path $packageProjectDirectory '..\PcLauncher.App\PcLauncher.App.csproj'
$sourceManifestPath = Join-Path $packageProjectDirectory 'Package.appxmanifest'
$sourceImagesPath = Join-Path $packageProjectDirectory 'Images'
$artifactDirectory = Join-Path $packageProjectDirectory 'bin\Release'
$buildId = [Guid]::NewGuid().ToString('N')
$publishDirectory = Join-Path $artifactDirectory "publish-$buildId"
$stageDirectory = Join-Path ([IO.Path]::GetTempPath()) "pc-launcher-msix-$buildId"
$packagePath = Join-Path $artifactDirectory 'DeskNest-x64.msix'
$uploadPath = Join-Path $artifactDirectory 'DeskNest-x64.msixupload'
$uploadZipPath = Join-Path $artifactDirectory "DeskNest-x64-$buildId.zip"

function New-ScaledPngAsset {
    param(
        [Parameter(Mandatory)]
        [string]$SourcePath,
        [Parameter(Mandatory)]
        [string]$DestinationPath,
        [Parameter(Mandatory)]
        [int]$Width,
        [Parameter(Mandatory)]
        [int]$Height
    )

    $sourceImage = [System.Drawing.Image]::FromFile($SourcePath)
    $bitmap = [System.Drawing.Bitmap]::new(
        $Width,
        $Height,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)

    try {
        $graphics.Clear([System.Drawing.Color]::Transparent)
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $graphics.DrawImage($sourceImage, 0, 0, $Width, $Height)
        $bitmap.Save($DestinationPath, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
        $sourceImage.Dispose()
    }
}

if ([string]::IsNullOrWhiteSpace($WindowsSdkVersion)) {
    $windowsSdkBinRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $sdkDirectory = Get-ChildItem -LiteralPath $windowsSdkBinRoot -Directory |
        Where-Object {
            $parsedVersion = $null
            [Version]::TryParse($_.Name, [ref]$parsedVersion) -and
            $parsedVersion -ge [Version]'10.0.22621.0' -and
            (Test-Path -LiteralPath (Join-Path $_.FullName 'x64\makepri.exe')) -and
            (Test-Path -LiteralPath (Join-Path $_.FullName 'x64\makeappx.exe'))
        } |
        Sort-Object { [Version]$_.Name } -Descending |
        Select-Object -First 1
    if ($null -eq $sdkDirectory) {
        throw 'Windows SDK 10.0.22621 이상에서 x64 MakePri/MakeAppx를 찾지 못했습니다.'
    }
    $sdkBinDirectory = Join-Path $sdkDirectory.FullName 'x64'
}
else {
    $sdkBinDirectory = Join-Path ${env:ProgramFiles(x86)} "Windows Kits\10\bin\$WindowsSdkVersion\x64"
}

$makePriPath = Join-Path $sdkBinDirectory 'makepri.exe'
$makeAppxPath = Join-Path $sdkBinDirectory 'makeappx.exe'

if (-not (Test-Path -LiteralPath $appProjectPath -PathType Leaf)) {
    throw "WPF 프로젝트를 찾을 수 없습니다: $appProjectPath"
}
if (-not (Test-Path -LiteralPath $sourceManifestPath -PathType Leaf)) {
    throw "MSIX 매니페스트를 찾을 수 없습니다: $sourceManifestPath"
}
if (-not (Test-Path -LiteralPath $sourceImagesPath -PathType Container)) {
    throw "MSIX 이미지 폴더를 찾을 수 없습니다: $sourceImagesPath"
}
if (-not (Test-Path -LiteralPath $makePriPath -PathType Leaf) -or -not (Test-Path -LiteralPath $makeAppxPath -PathType Leaf)) {
    throw "Windows SDK $WindowsSdkVersion x64의 MakePri/MakeAppx 도구를 찾을 수 없습니다. WindowsSdkVersion 매개 변수를 확인하세요."
}

if (Test-Path -LiteralPath $DotnetPath -PathType Leaf) {
    $dotnetCommand = (Resolve-Path -LiteralPath $DotnetPath).Path
}
else {
    $dotnetCommand = (Get-Command $DotnetPath -ErrorAction Stop).Source
}

$sdkVersionText = (& $dotnetCommand --version).Trim()
if ($LASTEXITCODE -ne 0 -or [Version]$sdkVersionText -lt [Version]'10.0.100') {
    throw ".NET 10 SDK 이상이 필요합니다. 현재 SDK: $sdkVersionText"
}

New-Item -ItemType Directory -Path $artifactDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $publishDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $stageDirectory -Force | Out-Null

try {
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    & $dotnetCommand publish $appProjectPath `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        --output $publishDirectory `
        -p:PublishSingleFile=false `
        -p:DebugSymbols=false `
        -p:DebugType=None
    if ($LASTEXITCODE -ne 0) {
        throw ".NET 앱 게시에 실패했습니다 (exit code $LASTEXITCODE)."
    }

    Get-ChildItem -LiteralPath $publishDirectory -Force | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination $stageDirectory -Recurse -Force
    }

    $stagedImagesPath = Join-Path $stageDirectory 'Images'
    New-Item -ItemType Directory -Path $stagedImagesPath -Force | Out-Null
    Get-ChildItem -LiteralPath $sourceImagesPath -File | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination $stagedImagesPath -Force
    }

    Add-Type -AssemblyName System.Drawing
    $iconMasterPath = Join-Path $packageProjectDirectory 'Branding\DeskNest-icon-master.png'
    if (Test-Path -LiteralPath $iconMasterPath -PathType Leaf) {
        $squareIconSourcePath = $iconMasterPath
    }
    else {
        $squareIconSourcePath = Join-Path $stagedImagesPath 'Square150x150Logo.scale-200.png'
        Write-Warning 'Branding\DeskNest-icon-master.png was not found; high-density square icons will be derived from the packaged 200% logo.'
    }

    $generatedAssets = @(
        [pscustomobject]@{ Source = $squareIconSourcePath; Name = 'Square150x150Logo.png'; Width = 150; Height = 150 }
        [pscustomobject]@{ Source = $squareIconSourcePath; Name = 'Square150x150Logo.scale-400.png'; Width = 600; Height = 600 }
        [pscustomobject]@{ Source = $squareIconSourcePath; Name = 'Square44x44Logo.png'; Width = 44; Height = 44 }
        [pscustomobject]@{ Source = $squareIconSourcePath; Name = 'Square44x44Logo.scale-400.png'; Width = 176; Height = 176 }
        [pscustomobject]@{ Source = (Join-Path $stagedImagesPath 'Wide310x150Logo.scale-200.png'); Name = 'Wide310x150Logo.png'; Width = 310; Height = 150 }
        [pscustomobject]@{ Source = (Join-Path $stagedImagesPath 'SplashScreen.scale-200.png'); Name = 'SplashScreen.png'; Width = 620; Height = 300 }
    )
    foreach ($asset in $generatedAssets) {
        New-ScaledPngAsset `
            -SourcePath $asset.Source `
            -DestinationPath (Join-Path $stagedImagesPath $asset.Name) `
            -Width $asset.Width `
            -Height $asset.Height
    }

    $stagedManifestPath = Join-Path $stageDirectory 'AppxManifest.xml'
    Copy-Item -LiteralPath $sourceManifestPath -Destination $stagedManifestPath -Force

    $priConfigPath = Join-Path $publishDirectory 'priconfig.xml'
    $resourcesPriPath = Join-Path $stageDirectory 'resources.pri'
    & $makePriPath createconfig /cf $priConfigPath /dq ko-KR /pv 10.0.0 /o
    if ($LASTEXITCODE -ne 0) {
        throw "MakePri createconfig에 실패했습니다 (exit code $LASTEXITCODE)."
    }

    & $makePriPath new /pr $stageDirectory /cf $priConfigPath /mn $stagedManifestPath /of $resourcesPriPath /o
    if ($LASTEXITCODE -ne 0) {
        throw "MakePri 리소스 인덱싱에 실패했습니다 (exit code $LASTEXITCODE)."
    }

    & $makeAppxPath pack /d $stageDirectory /p $packagePath /h SHA256 /o
    if ($LASTEXITCODE -ne 0) {
        throw "MakeAppx 패키징에 실패했습니다 (exit code $LASTEXITCODE)."
    }

    Compress-Archive -LiteralPath $packagePath -DestinationPath $uploadZipPath -CompressionLevel Optimal
    Move-Item -LiteralPath $uploadZipPath -Destination $uploadPath -Force

    Write-Output "MSIX 생성 완료: $packagePath"
    Write-Output "Microsoft Store 업로드 파일 생성 완료: $uploadPath"
    Write-Output '패키지는 Partner Center identity를 사용하며 서명하지 않았습니다. Microsoft Store가 제출 과정에서 패키지를 서명합니다.'
}
finally {
    if (Test-Path -LiteralPath $uploadZipPath -PathType Leaf) {
        Remove-Item -LiteralPath $uploadZipPath -Force
    }
    if (Test-Path -LiteralPath $stageDirectory -PathType Container) {
        Remove-Item -LiteralPath $stageDirectory -Recurse -Force
    }
    if (Test-Path -LiteralPath $publishDirectory -PathType Container) {
        Remove-Item -LiteralPath $publishDirectory -Recurse -Force
    }
}
