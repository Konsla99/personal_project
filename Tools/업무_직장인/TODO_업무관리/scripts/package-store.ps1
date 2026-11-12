[CmdletBinding()]
param(
    [string]$DotNetExe = 'dotnet'
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$packageProject = Join-Path $repositoryRoot 'src\DeskFlow.Package\DeskFlow.Package.wapproj'
$sourceManifestPath = Join-Path $repositoryRoot 'src\DeskFlow.Package\Package.appxmanifest'
$artifactRoot = Join-Path $repositoryRoot 'artifacts\microsoft-store'
$buildOutput = Join-Path $artifactRoot '.build'
$expectedPublisher = 'CN=06409E94-4485-4E9D-9EE1-3749DB747A79'

if (-not (Test-Path $sourceManifestPath)) {
    throw "Package manifest not found: $sourceManifestPath"
}

[xml]$sourceManifest = Get-Content $sourceManifestPath -Raw
$sourceIdentity = $sourceManifest.SelectSingleNode('//*[local-name()="Identity"]')
if ($sourceIdentity.Name -ne 'Konsla99.Tavlo' -or $sourceIdentity.Publisher -ne $expectedPublisher) {
    throw 'The package manifest identity does not match the reserved Tavlo Store identity.'
}

$packageVersion = $sourceIdentity.Version
$uploadName = "Tavlo_${packageVersion}_x64.msixupload"
$uploadPath = Join-Path $artifactRoot $uploadName

if (-not (Test-Path $packageProject)) {
    throw "Windows Application Packaging Project not found: $packageProject"
}

$sdkList = & $DotNetExe --list-sdks 2>&1 | Out-String
if ($LASTEXITCODE -ne 0 -or $sdkList -notmatch '(?m)^\s*8\.\d+\.\d+') {
    throw ".NET 8 SDK is required. Pass its dotnet.exe path with -DotNetExe. Installed SDKs:`n$sdkList"
}

$vswhere = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path $vswhere)) {
    throw "Visual Studio Installer's vswhere.exe was not found: $vswhere"
}

$visualStudioRoot = (& $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -property installationPath | Select-Object -First 1).Trim()
if (-not $visualStudioRoot) {
    throw 'A Visual Studio installation with MSBuild is required for Windows Application Packaging Project targets.'
}

$desktopBridgePath = Join-Path $visualStudioRoot 'MSBuild\Microsoft\DesktopBridge'
$appxTargets = Get-ChildItem (Join-Path $visualStudioRoot 'MSBuild\Microsoft\VisualStudio') -Directory -ErrorAction SilentlyContinue |
    Where-Object { Test-Path (Join-Path $_.FullName 'AppxPackage\Microsoft.AppxPackage.targets') } |
    Sort-Object Name -Descending |
    Select-Object -First 1

if (-not (Test-Path (Join-Path $desktopBridgePath 'Microsoft.DesktopBridge.targets')) -or -not $appxTargets) {
    throw 'The Visual Studio MSIX Packaging Tools are required. Install the MSIX Packaging Tools component and retry.'
}

$windowsKitsBin = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Windows Kits\10\bin'
$makeAppx = Get-ChildItem $windowsKitsBin -Directory -ErrorAction SilentlyContinue |
    Sort-Object Name -Descending |
    ForEach-Object { Join-Path $_.FullName 'x64\MakeAppx.exe' } |
    Where-Object { Test-Path $_ } |
    Select-Object -First 1

if (-not $makeAppx) {
    throw 'MakeAppx.exe was not found in the installed Windows SDK.'
}

New-Item -ItemType Directory -Path $artifactRoot -Force | Out-Null
New-Item -ItemType Directory -Path $buildOutput -Force | Out-Null
$buildOutputWithSlash = $buildOutput.TrimEnd('\') + '/'
$generatedUploadPath = Join-Path $buildOutput "DeskFlow.Package_${packageVersion}_x64.msixupload"
if (Test-Path $generatedUploadPath) {
    Remove-Item -LiteralPath $generatedUploadPath -Force
}
$appxTargetsPath = Join-Path $appxTargets.FullName 'AppxPackage'
$appxTargetsPathWithSlash = $appxTargetsPath.TrimEnd('\') + '/'
$msbuild = Join-Path $visualStudioRoot 'MSBuild\Current\Bin\MSBuild.exe'
if (-not (Test-Path $msbuild)) {
    throw "Visual Studio MSBuild.exe was not found: $msbuild"
}

$msbuildProperties = @(
    '-p:Configuration=Release'
    '-p:Platform=x64'
    '-p:RuntimeIdentifier=win-x64'
    '-p:SelfContained=true'
    '-p:AppxPackageSigningEnabled=false'
    '-p:GenerateAppxPackageOnBuild=true'
    '-p:BuildAppxUploadPackageForUap=true'
    '-p:UapAppxPackageBuildMode=StoreAndSideload'
    '-p:AppxPackageValidationEnabled=false'
    '-p:AppxBundle=Never'
    '-p:ImportMicrosoftAppxPackageTargets=false'
    '-p:TargetFramework=net8.0-windows10.0.19041.0'
    "-p:TargetFrameworkSDKToolsDirectory=$appxTargetsPath"
    "-p:WapProjPath=$desktopBridgePath"
    "-p:AppxMSBuildToolsPath=$appxTargetsPathWithSlash"
    "-p:AppxPackageDir=$buildOutputWithSlash"
)

Write-Host 'Building the self-contained x64 Store package with Visual Studio MSBuild and .NET 8...'
& $msbuild $packageProject '-t:Clean;Build' -restore @msbuildProperties '-v:minimal'
if ($LASTEXITCODE -ne 0) {
    throw "MSIX build failed with exit code $LASTEXITCODE."
}

$generatedUpload = Get-Item -LiteralPath $generatedUploadPath -ErrorAction SilentlyContinue
if (-not $generatedUpload) {
    throw "The WAP build completed without producing the expected package for version ${packageVersion}: $generatedUploadPath"
}

Copy-Item -LiteralPath $generatedUpload.FullName -Destination $uploadPath -Force

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($uploadPath)
try {
    $packageEntry = $archive.Entries | Where-Object { $_.FullName -match '\.msix$' } | Select-Object -First 1
    $symbolsEntry = $archive.Entries | Where-Object { $_.FullName -match '\.appxsym$' } | Select-Object -First 1
    if (-not $packageEntry -or -not $symbolsEntry) {
        throw 'The Store upload archive must contain both the x64 MSIX and its symbols package.'
    }

    $temporaryRoot = Join-Path ([IO.Path]::GetTempPath()) ('Tavlo-Store-Verify-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $temporaryRoot | Out-Null
    $embeddedPackage = Join-Path $temporaryRoot $packageEntry.Name
    $sourceStream = $packageEntry.Open()
    $destinationStream = [IO.File]::Create($embeddedPackage)
    try {
        $sourceStream.CopyTo($destinationStream)
    }
    finally {
        $destinationStream.Dispose()
        $sourceStream.Dispose()
    }
}
finally {
    $archive.Dispose()
}

$unpackDirectory = Join-Path $temporaryRoot 'unpacked'
$unpackOutput = & $makeAppx unpack /p $embeddedPackage /d $unpackDirectory /o 2>&1
if ($LASTEXITCODE -ne 0) {
    $unpackOutput | ForEach-Object { Write-Host $_ }
    throw "MakeAppx could not unpack the generated Store package (exit code $LASTEXITCODE)."
}

[xml]$manifest = Get-Content (Join-Path $unpackDirectory 'AppxManifest.xml') -Raw
$identity = $manifest.SelectSingleNode('//*[local-name()="Identity"]')
$application = $manifest.SelectSingleNode('//*[local-name()="Application"]')
$packageLanguages = @($manifest.SelectNodes('//*[local-name()="Resource"]') | ForEach-Object { $_.Language })
$expectedPublisher = 'CN=06409E94-4485-4E9D-9EE1-3749DB747A79'
if ($identity.Name -ne $sourceIdentity.Name -or
    $identity.Publisher -ne $expectedPublisher -or
    $identity.Version -ne $packageVersion -or
    $identity.ProcessorArchitecture -ne 'x64' -or
    $packageLanguages -notcontains 'ko-KR' -or
    $packageLanguages -notcontains 'en-US' -or
    -not (Test-Path (Join-Path $unpackDirectory $application.Executable))) {
    throw "The unpacked package identity, version, architecture, supported languages, or executable does not match the Store listing. Languages: $($packageLanguages -join ', ')"
}

$temporaryPrefix = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$temporaryFullPath = [IO.Path]::GetFullPath($temporaryRoot)
if (-not $temporaryFullPath.StartsWith($temporaryPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to remove a verification path outside the temp directory: $temporaryFullPath"
}
Remove-Item -LiteralPath $temporaryFullPath -Recurse -Force

Write-Host "Package verified: $uploadPath"
Write-Host "Identity: $($identity.Name), version $($identity.Version), architecture $($identity.ProcessorArchitecture)"
Write-Host "Supported package languages: $($packageLanguages -join ', ')"
Write-Host "MSIX upload includes: $($packageEntry.Name), $($symbolsEntry.Name)"
