param(
  [string]$LauncherPath = (Join-Path $PSScriptRoot '..\..\dist\launcher\AutoResume.exe')
)

$launcherInfo = Resolve-Path -LiteralPath $LauncherPath -ErrorAction SilentlyContinue
$resolvedLauncher = if ($launcherInfo) { $launcherInfo.Path } else { $null }
if (-not $resolvedLauncher) {
  throw "AutoResume launcher not found: $LauncherPath"
}

$existingListener = Get-NetTCPConnection -LocalPort 4173 -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
if ($existingListener) {
  throw 'Port 4173 is already in use. Stop the existing preview before running this smoke test.'
}

$launcher = Start-Process -FilePath $resolvedLauncher -ArgumentList '--no-browser' -PassThru -WindowStyle Hidden
$root = $null
try {
  for ($attempt = 0; $attempt -lt 40; $attempt += 1) {
    if ($launcher.HasExited) { throw "Launcher exited early with code $($launcher.ExitCode)." }
    try {
      $root = Invoke-WebRequest -UseBasicParsing 'http://localhost:4173/' -TimeoutSec 1
      if ([int]$root.StatusCode -eq 200 -and $root.Content -match '<title>AutoResume') { break }
    } catch { }
    Start-Sleep -Milliseconds 250
  }
  if (-not $root -or [int]$root.StatusCode -ne 200 -or $root.Content -notmatch '<title>AutoResume') {
    throw 'Launcher did not serve the AutoResume page at localhost:4173.'
  }

  $sourceResponse = Invoke-WebRequest -UseBasicParsing 'http://localhost:4173/__autoresume/sources' -TimeoutSec 5
  $sources = $sourceResponse.Content | ConvertFrom-Json
  $sourceCount = $sources.Count
  $siteResponse = Invoke-WebRequest -UseBasicParsing 'http://localhost:4173/__autoresume/site-urls' -TimeoutSec 5
  $siteUrls = $siteResponse.Content | ConvertFrom-Json
  $foreignStatus = 0
  try {
    Invoke-WebRequest -UseBasicParsing 'http://localhost:4173/__autoresume/site-urls' -Headers @{ Origin = 'https://example.test' } | Out-Null
  } catch { $foreignStatus = [int]$_.Exception.Response.StatusCode }
  if ([int]$sourceResponse.StatusCode -ne 200 -or $sourceResponse.Headers['Cache-Control'] -notmatch 'no-store' -or $sourceCount -ne 4 -or $siteResponse.Headers['Cache-Control'] -notmatch 'no-store' -or @($siteUrls.PSObject.Properties).Count -ne 5 -or $foreignStatus -ne 403) {
    throw "Launcher endpoint checks failed (source-status=$([int]$sourceResponse.StatusCode), source-count=$sourceCount, site-count=$(@($siteUrls.PSObject.Properties).Count), foreign-origin=$foreignStatus)."
  }
  'Launcher smoke test passed: page 200, 4 local sources, 5 site settings, no-store, foreign Origin 403.'
} finally {
  if (-not $launcher.HasExited) {
    Stop-Process -Id $launcher.Id -Force -ErrorAction SilentlyContinue
    $launcher.WaitForExit()
  }
}
