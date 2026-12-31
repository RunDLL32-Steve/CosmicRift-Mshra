# Plays the original Rogue Trader zone in the original client, entirely on this PC: our own zone server,
# our own login server and a local-only copy of the installed FreeInfantry client. See plan.d/local-original-zone.md.
param([string]$ClientSource, [switch]$ServersOnly)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compatRoot = Join-Path $repoRoot '.tools/compatibility'
$taskRoot = Join-Path $compatRoot 'local-working/local-original'
$zoneRoot = Join-Path $taskRoot 'rogue'
$logRoot = Join-Path $taskRoot 'logs'
$statePath = Join-Path $taskRoot 'processes.json'
$dotnetExe = Join-Path $repoRoot '.tools/dotnet10/dotnet.exe'
$zoneName = 'Rogue Trader (this PC)'
$zonePort = 43213
$loginPort = 21010
$loginUrl = "http://127.0.0.1:$loginPort/"

if (Test-Path -LiteralPath $statePath) { throw 'Already started. Run stop-local-original.ps1 first.' }
if (Get-NetUDPEndpoint -LocalPort $zonePort, ($zonePort + 1) -ErrorAction SilentlyContinue) { throw "UDP port $zonePort or $($zonePort + 1) is in use by another program." }
if (Get-NetTCPConnection -LocalPort $loginPort -State Listen -ErrorAction SilentlyContinue) { throw "TCP port $loginPort is in use by another program." }

New-Item -ItemType Directory -Path $logRoot -Force | Out-Null
# Upstream's 10-second limit drops the player while the client's welcome notice is open.
& (Join-Path $PSScriptRoot 'SessionHost/stage-zone.ps1') -TaskRoot $taskRoot -Config @{ ZoneName = $zoneName; Port = $zonePort; MaxPlayers = 4; ConnectionTimeoutMs = 180000 }

$env:DOTNET_ROOT = Split-Path $dotnetExe -Parent
$env:DOTNET_CLI_HOME = Join-Path $compatRoot 'dotnet-home'
$env:NUGET_PACKAGES = Join-Path $compatRoot 'nuget'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:MSBUILDDISABLENODEREUSE = '1'
$env:RT_COMPATIBILITY_OFFLINE = '1'
function Build-Server([string]$Name, [string]$Project) {
    & $dotnetExe build $Project --configuration Release --nologo --verbosity quiet -p:UseSharedCompilation=false --output (Join-Path $taskRoot "bin/$Name") *> (Join-Path $logRoot "$Name-build.log")
    if ($LASTEXITCODE -ne 0) { throw "The $Name server did not build; see $logRoot/$Name-build.log." }
}
Push-Location $compatRoot # its global.json selects the .NET 10 SDK
try {
    Build-Server 'zone' (Join-Path $compatRoot 'server-working/dotnetcore/ZoneServer/ZoneServer.csproj')
    Build-Server 'login' (Join-Path $PSScriptRoot 'LocalLogin/LocalLogin.csproj')
} finally { Pop-Location }

$clientRoot = Join-Path $taskRoot 'client'
if (-not $ServersOnly) {
    $arguments = @((Join-Path $PSScriptRoot 'prepare-local-client.py'), $clientRoot, '--zone-name', $zoneName, '--zone-port', $zonePort, '--login-port', $loginPort)
    if ($ClientSource) { $arguments += @('--source', $ClientSource) }
    & python @arguments
    if ($LASTEXITCODE -ne 0) { throw 'The local client copy was not prepared.' }
}

$started = @()
# No output redirection: the servers would then hold this script's own output open until they stop.
function Start-Owned([string]$Name, [string]$Path, [string[]]$Arguments, [string]$WorkingDirectory, [string]$WindowStyle) {
    $process = Start-Process -FilePath $Path -ArgumentList $Arguments -WorkingDirectory $WorkingDirectory -WindowStyle $WindowStyle -PassThru
    $script:started += [pscustomobject]@{ Name = $Name; Id = $process.Id; StartTicks = $process.StartTime.Ticks }
    ConvertTo-Json -InputObject @($script:started) | Set-Content -LiteralPath $statePath -Encoding utf8
    $process
}
function Wait-Ready([string]$Name, $Process, [scriptblock]$Ready) {
    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    while (-not (& $Ready)) {
        if ($Process.HasExited -or [DateTime]::UtcNow -gt $deadline) { throw "The $Name did not start. The zone writes its logs in $zoneRoot/logs." }
        Start-Sleep -Milliseconds 300
    }
}
try {
    $zone = Start-Owned 'zone' $dotnetExe @("`"$(Join-Path $taskRoot 'bin/zone/ZoneServer.dll')`"") $zoneRoot 'Hidden'
    $login = Start-Owned 'login' $dotnetExe @("`"$(Join-Path $taskRoot 'bin/login/LocalLogin.dll')`"", $loginPort) $taskRoot 'Hidden'
    Wait-Ready 'zone server' $zone { Get-NetUDPEndpoint -LocalPort $zonePort -ErrorAction SilentlyContinue | Where-Object OwningProcess -eq $zone.Id }
    Wait-Ready 'login server' $login { Get-NetTCPConnection -LocalPort $loginPort -State Listen -ErrorAction SilentlyContinue | Where-Object OwningProcess -eq $login.Id }
    $exposed = @(Get-NetUDPEndpoint -OwningProcess $zone.Id) + @(Get-NetTCPConnection -OwningProcess $login.Id -State Listen) | Where-Object LocalAddress -ne '127.0.0.1'
    if ($exposed) { throw 'A server is reachable from outside this PC.' }
    if ($ServersOnly) { Write-Output "LOCAL_ORIGINAL_SERVERS_READY: zone 127.0.0.1:$zonePort, login $loginUrl"; return }

    # The client will not enter a zone without a login. This account exists only until the login server stops.
    $account = @{ Username = "Pilot$(Get-Random -Minimum 100 -Maximum 1000)"; PasswordHash = [Guid]::NewGuid().ToString('N') } | ConvertTo-Json
    Invoke-RestMethod $loginUrl -Method Put -Body $account -ContentType 'application/json' | Out-Null
    $session = Invoke-RestMethod $loginUrl -Method Post -Body $account -ContentType 'application/json'
    $client = Start-Owned 'client' (Join-Path $clientRoot 'FreeInfantry.exe') @("/ticket:$($session.TicketId)", "/name:$($session.Username)") $clientRoot 'Normal'
    Start-Sleep -Seconds 5
    if ($client.HasExited) { throw 'The client closed right after it started.' }
    $outside = Get-NetTCPConnection -OwningProcess $client.Id -ErrorAction SilentlyContinue | Where-Object { $_.RemoteAddress -notin '127.0.0.1', '0.0.0.0', '::', '::1' }
    if ($outside) { throw "The client connected to $($outside[0].RemoteAddress), outside this PC." }
    Write-Output "LOCAL_ORIGINAL_READY: playing as $($session.Username). Choose Start Playing if asked, type a pilot name and press Enter Zone. Stop with stop-local-original.ps1."
} catch {
    & (Join-Path $PSScriptRoot 'stop-local-original.ps1')
    throw
}
