param([switch]$Build, [switch]$Start, [ValidateRange(10,120)][int]$DurationSeconds=120)
$ErrorActionPreference = 'Stop'
# Every execution compiles current source; a source hash cannot authenticate an old DLL.
$Build = $Build -or $Start
$repoRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compatRoot = Join-Path $repoRoot '.tools/compatibility'
$taskRoot = Join-Path $compatRoot 'local-working/session-host'
$zoneRoot = Join-Path $taskRoot 'rogue'
$reportRoot = Join-Path $taskRoot 'reports'
$logRoot = Join-Path $taskRoot 'logs'
$dotnetExe = Join-Path $repoRoot '.tools/dotnet10/dotnet.exe'
$project = Join-Path $PSScriptRoot 'SessionHost/LegacySessionHost.csproj'
$probeDll = Join-Path $PSScriptRoot 'SessionHost/bin/Release/net10.0/LegacySessionHost.dll'
if (Test-Path -LiteralPath (Join-Path $taskRoot 'owned-process.json')) {
    $previous = Get-Content -LiteralPath (Join-Path $taskRoot 'owned-process.json') -Raw | ConvertFrom-Json
    if (Get-Process -Id $previous.ProcessId -ErrorAction SilentlyContinue) { throw 'Previously recorded helper PID is still running; stop that owned session before restaging.' }
}
New-Item -ItemType Directory -Path $reportRoot, $logRoot -Force | Out-Null
& (Join-Path $PSScriptRoot 'SessionHost/stage-zone.ps1') -TaskRoot $taskRoot
$env:DOTNET_ROOT = Split-Path $dotnetExe -Parent
$env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
$env:DOTNET_CLI_HOME = Join-Path $compatRoot 'dotnet-home'
$env:NUGET_PACKAGES = Join-Path $compatRoot 'nuget'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:MSBUILDDISABLENODEREUSE = '1'
$env:RT_COMPATIBILITY_OFFLINE = '1'
Push-Location $compatRoot
try {
    if ($Build) {
        & $dotnetExe build $project --configuration Release --nologo --verbosity quiet -p:UseSharedCompilation=false *> (Join-Path $logRoot 'build.log')
        if ($LASTEXITCODE -ne 0) { throw 'SessionHost build failed; inspect local-working/session-host/logs/build.log.' }
    }
    if ($Start) {
        # Starts backend only. Native UI launch remains separate under its authorization.
        $stopPath = Join-Path $taskRoot 'stop.request'
        foreach ($stale in @($stopPath, (Join-Path $reportRoot 'ready.json'), (Join-Path $reportRoot 'exit.json'))) {
            if (Test-Path -LiteralPath $stale) { Remove-Item -LiteralPath $stale }
        }
        $owned = Start-Process -FilePath $dotnetExe -ArgumentList @($probeDll, $reportRoot, $stopPath, $DurationSeconds) -WorkingDirectory $zoneRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $logRoot 'host.stdout.log') -RedirectStandardError (Join-Path $logRoot 'host.stderr.log') -PassThru
        $null = $owned.Handle  # PS 5.1: cache the handle so ExitCode is populated after WaitForExit
        $deadline = [DateTime]::UtcNow.AddSeconds(20)
        while (-not (Test-Path -LiteralPath (Join-Path $reportRoot 'ready.json')) -and -not $owned.HasExited -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 200; $owned.Refresh() }
        if ($owned.HasExited) { Get-Content -LiteralPath (Join-Path $logRoot 'host.stderr.log') -Tail 12; throw "Controlled session startup exit $($owned.ExitCode)." }
        if (-not (Test-Path -LiteralPath (Join-Path $reportRoot 'ready.json'))) { $owned.Kill(); throw 'Owned session startup exceeded readiness deadline and was stopped.' }
        [pscustomobject]@{ProcessId=$owned.Id; BackendReady=$true; DurationLimitSeconds=$DurationSeconds; ReadyReport=(Join-Path $reportRoot 'ready.json'); ExitReport=(Join-Path $reportRoot 'exit.json'); StopMarker=$stopPath; NativeUiLaunched=$false} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskRoot 'owned-process.json') -Encoding utf8
        Get-Content -LiteralPath (Join-Path $taskRoot 'owned-process.json')
    } else { Write-Output 'SESSION_HOST_PREPARED: 12 original core/help files + 89 canonical BLO copies + authentic shared soccer.blo; no server or native process started.' }
} finally { Pop-Location }
