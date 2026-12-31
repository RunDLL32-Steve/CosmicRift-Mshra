# Stops what start-local-original.ps1 started. -Clean also removes the client copy, its settings and its registry entries.
param([switch]$Clean)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$taskRoot = Join-Path $repoRoot '.tools/compatibility/local-working/local-original'
$statePath = Join-Path $taskRoot 'processes.json'
if (Test-Path -LiteralPath $statePath) {
    foreach ($entry in (Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json)) {
        $process = Get-Process -Id $entry.Id -ErrorAction SilentlyContinue
        # The start time tells our process from a later one that was given the same number.
        if ($process -and $process.StartTime.Ticks -eq $entry.StartTicks) {
            Stop-Process -InputObject $process -Force
            $process.WaitForExit()
        }
    }
    Remove-Item -LiteralPath $statePath
}
if ($Clean) {
    foreach ($path in $taskRoot, 'HKCU:\Software\RTLocalClient') {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
    }
}
Write-Output 'LOCAL_ORIGINAL_STOPPED'
