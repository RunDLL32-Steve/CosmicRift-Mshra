# Stages the unchanged original Rogue Trader zone under TaskRoot. Shared by the bounded session host and the local original zone.
param([Parameter(Mandatory)][string]$TaskRoot, [hashtable]$Config = @{})
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) -Parent
$compatRoot = Join-Path $repoRoot '.tools/compatibility'
$zoneRoot = Join-Path $TaskRoot 'rogue'
$assetRoot = Join-Path $zoneRoot 'assets'
$referenceRoot = Join-Path $repoRoot '.tools/references/cosmic-rift-assets'
$sourceZone = Join-Path $compatRoot 'working-zones/rogue-pristine'
# Fail closed before backend launch if required derived loopback/offline/parser patches changed.
$manifest = Get-Content -LiteralPath (Join-Path $compatRoot 'compatibility-manifest.json') -Raw | ConvertFrom-Json
foreach ($required in @('server-working/dotnetcore/ZoneServer/Game/ZoneServer.cs', 'server-working/dotnetcore/ZoneServer/Game/Assets/AssetManager.cs', 'server-working/dotnetcore/Assets/Itm/ItmInfo.VehicleMaker.cs', 'server-working/dotnetcore/ZoneServer/Logic/Packets/Login/Login.cs', 'server-working/dotnetcore/ZoneServer/Game/Arena/ScriptArena.cs')) {
    $patch = @($manifest.Patches | Where-Object Path -eq $required)
    if ($patch.Count -ne 1 -or (Get-FileHash -LiteralPath (Join-Path $compatRoot $required) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $patch[0].DerivedSha256) { throw "Required derived patch provenance mismatch: $required" }
}
& (Join-Path $repoRoot 'scripts/verify-reference-assets.ps1')
if ((& git -C $referenceRoot rev-parse HEAD).Trim() -ne 'eb1514eaae7f9b9425307d9cc043c74ecdd15e35') { throw 'Canonical commit mismatch.' }
New-Item -ItemType Directory -Path $assetRoot, (Join-Path $zoneRoot 'scripts'), (Join-Path $TaskRoot 'Global') -Force | Out-Null
$copied = @()
function Copy-Unchanged([string]$sourcePath) {
    $destination = Join-Path $assetRoot (Split-Path $sourcePath -Leaf)
    $sourceHash = (Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash
    Copy-Item -LiteralPath $sourcePath -Destination $destination -Force
    if ((Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -ne $sourceHash) { throw "Byte mismatch copying $sourcePath" }
    $script:copied += [pscustomobject]@{Name=(Split-Path $sourcePath -Leaf); Sha256=$sourceHash.ToLowerInvariant(); Source=$sourcePath}
}
# Seven proven canonical core records plus five separately pinned original help files.
Get-ChildItem -LiteralPath (Join-Path $sourceZone 'assets') -File | ForEach-Object { Copy-Unchanged $_.FullName }
$blobs = @(Get-ChildItem -LiteralPath (Join-Path $referenceRoot 'BLO') -Filter '*.blo' -File)
if ($blobs.Count -ne 89) { throw "Expected 89 canonical BLO files, found $($blobs.Count)." }
foreach ($blob in $blobs) {
    $pointer = (& git -C $referenceRoot show "HEAD:BLO/$($blob.Name)") -join "`n"
    $oid = [regex]::Match($pointer, 'oid sha256:([0-9a-f]{64})').Groups[1].Value
    if ($oid.Length -ne 64 -or (Get-FileHash -LiteralPath $blob.FullName -Algorithm SHA256).Hash.ToLowerInvariant() -ne $oid) { throw "Canonical BLO LFS mismatch: $($blob.Name)" }
    Copy-Unchanged $blob.FullName
}
# Shared engine dependency, separate from the 89 immutable canonical Rogue archives.
$sharedSoccer = Join-Path $repoRoot '.tools/native-client-inspection/native-generic-support/$_0_/soccer.blo'
if ((Get-FileHash -LiteralPath $sharedSoccer -Algorithm SHA256).Hash.ToLowerInvariant() -ne '93ec29ba6ea7618b6f298253fa75ef397ec934911231370d961a960f7d050784') { throw 'Authentic shared soccer.blo provenance mismatch.' }
Copy-Unchanged $sharedSoccer
$copied | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $TaskRoot 'copied-source-hashes.json') -Encoding utf8
# NEW local diagnostic host config. Original Rogue CFG/data names/values never edited.
& (Join-Path $PSScriptRoot 'write-session-config.ps1') -OutputPath (Join-Path $zoneRoot 'server.xml') @Config
'<xml><scripts /></xml>' | Set-Content -LiteralPath (Join-Path $zoneRoot 'scripts.xml') -Encoding utf8
'127.0.0.1' | Set-Content -LiteralPath (Join-Path $zoneRoot 'loopback-allowlist.txt') -Encoding utf8
'<xml />' | Set-Content -LiteralPath (Join-Path $TaskRoot 'Global/assets.xml') -Encoding utf8
