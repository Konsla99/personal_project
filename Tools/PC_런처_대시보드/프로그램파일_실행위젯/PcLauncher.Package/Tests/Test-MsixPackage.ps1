[CmdletBinding()]
param(
    [string]$UploadPath = (Join-Path $PSScriptRoot '..\bin\Release\DeskNest-x64.msixupload'),
    [string]$ExpectedPublisherDisplayName = 'Konsla99'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing

$resolvedUploadPath = (Resolve-Path -LiteralPath $UploadPath).Path
$uploadArchive = [System.IO.Compression.ZipFile]::OpenRead($resolvedUploadPath)
$failures = [System.Collections.Generic.List[string]]::new()

try {
    $msixEntries = @($uploadArchive.Entries | Where-Object { $_.FullName.EndsWith('.msix', [StringComparison]::OrdinalIgnoreCase) })
    if ($msixEntries.Count -ne 1) {
        throw "Expected exactly one MSIX inside '$resolvedUploadPath'; found $($msixEntries.Count)."
    }

    $msixStream = $msixEntries[0].Open()
    $msixArchive = [System.IO.Compression.ZipArchive]::new(
        $msixStream,
        [System.IO.Compression.ZipArchiveMode]::Read)

    try {
        $manifestEntry = $msixArchive.GetEntry('AppxManifest.xml')
        if ($null -eq $manifestEntry) {
            throw 'The MSIX does not contain AppxManifest.xml.'
        }

        $manifestStream = $manifestEntry.Open()
        $manifestReader = [System.IO.StreamReader]::new($manifestStream)
        try {
            [xml]$manifest = $manifestReader.ReadToEnd()
        }
        finally {
            $manifestReader.Dispose()
        }

        $publisherDisplayName = $manifest.SelectSingleNode("//*[local-name()='PublisherDisplayName']").InnerText
        if ($publisherDisplayName -cne $ExpectedPublisherDisplayName) {
            $failures.Add("PublisherDisplayName is '$publisherDisplayName'; expected '$ExpectedPublisherDisplayName'.")
        }

        $visualElements = $manifest.SelectSingleNode("//*[local-name()='VisualElements']")
        $defaultTile = $visualElements.SelectSingleNode("./*[local-name()='DefaultTile']")
        $splashScreen = $visualElements.SelectSingleNode("./*[local-name()='SplashScreen']")
        $declaredAssets = @(
            $manifest.SelectSingleNode("//*[local-name()='Properties']/*[local-name()='Logo']").InnerText
            $visualElements.GetAttribute('Square150x150Logo')
            $visualElements.GetAttribute('Square44x44Logo')
            $defaultTile.GetAttribute('Wide310x150Logo')
            $splashScreen.GetAttribute('Image')
        ) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

        foreach ($assetPath in $declaredAssets) {
            $entryPath = $assetPath.Replace('\', '/')
            if ($null -eq $msixArchive.GetEntry($entryPath)) {
                $failures.Add("Manifest image '$assetPath' is missing from the MSIX.")
            }
        }

        $expectedImageSizes = [ordered]@{
            'Images/StoreLogo.png' = @(50, 50)
            'Images/Square150x150Logo.png' = @(150, 150)
            'Images/Square150x150Logo.scale-200.png' = @(300, 300)
            'Images/Square150x150Logo.scale-400.png' = @(600, 600)
            'Images/Square44x44Logo.png' = @(44, 44)
            'Images/Square44x44Logo.scale-200.png' = @(88, 88)
            'Images/Square44x44Logo.scale-400.png' = @(176, 176)
            'Images/Square44x44Logo.targetsize-24_altform-unplated.png' = @(24, 24)
            'Images/Wide310x150Logo.png' = @(310, 150)
            'Images/Wide310x150Logo.scale-200.png' = @(620, 300)
            'Images/SplashScreen.png' = @(620, 300)
            'Images/SplashScreen.scale-200.png' = @(1240, 600)
        }

        foreach ($expectedAsset in $expectedImageSizes.GetEnumerator()) {
            $imageEntry = $msixArchive.GetEntry($expectedAsset.Key)
            if ($null -eq $imageEntry) {
                $failures.Add("Required image '$($expectedAsset.Key)' is missing from the MSIX.")
                continue
            }

            $imageStream = $imageEntry.Open()
            $image = [System.Drawing.Image]::FromStream($imageStream)
            try {
                $expectedWidth = $expectedAsset.Value[0]
                $expectedHeight = $expectedAsset.Value[1]
                if ($image.Width -ne $expectedWidth -or $image.Height -ne $expectedHeight) {
                    $failures.Add(
                        "Image '$($expectedAsset.Key)' is $($image.Width)x$($image.Height); expected ${expectedWidth}x${expectedHeight}.")
                }
            }
            finally {
                $image.Dispose()
                $imageStream.Dispose()
            }
        }
    }
    finally {
        $msixArchive.Dispose()
    }
}
finally {
    $uploadArchive.Dispose()
}

if ($failures.Count -gt 0) {
    foreach ($failure in $failures) {
        Write-Error $failure -ErrorAction Continue
    }
    exit 1
}

Write-Output "PASS: PublisherDisplayName is '$ExpectedPublisherDisplayName'."
Write-Output "PASS: All $($declaredAssets.Count) manifest image paths exist in the MSIX."
Write-Output "PASS: All $($expectedImageSizes.Count) package images have their required pixel dimensions."
