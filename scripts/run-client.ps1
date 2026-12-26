[CmdletBinding()]
param([switch]$NoBuild)
. (Join-Path $PSScriptRoot 'environment.ps1')
Push-Location $repoRoot
try {
    if (-not (Test-Path -LiteralPath (Join-Path $repoRoot 'client/OriginalContent/runtime.json')) -and
        (Test-Path -LiteralPath (Join-Path $repoRoot '.tools/references/cosmic-rift-assets/BLO/TerranShipsSmall.blo'))) {
        # Original ship sprites; without them ships are drawn as plain NEW arrows.
        & python (Join-Path $PSScriptRoot 'original-assets/decode_blo.py')
        if ($LASTEXITCODE -eq 0) { & python (Join-Path $PSScriptRoot 'original-assets/stage_original_assets.py') }
        if ($LASTEXITCODE -ne 0) { Write-Warning 'Original ship sprites were not staged; run scripts/sync-reference-assets.ps1, then try again.' }
    }
    $levelArt = Join-Path $repoRoot 'client/OriginalContent/level/level.json'
    # Re-stage missing, unreadable or incompatible derived level art.
    $levelArtCurrent = $false
    if (Test-Path -LiteralPath $levelArt -PathType Leaf) {
        try {
            $staged = Get-Content -LiteralPath $levelArt -Raw | ConvertFrom-Json
            $levelArtCurrent = $staged.schemaVersion -eq 5 -and $staged.entityStride -eq 19 -and
                $staged.canonicalCommit -ceq 'eb1514eaae7f9b9425307d9cc043c74ecdd15e35'
        } catch { $levelArtCurrent = $false }
    }
    if (-not $levelArtCurrent -and (Test-Path -LiteralPath (Join-Path $repoRoot '.tools/references/cosmic-rift-assets/LVL/Rogue.lvl'))) {
        # Original map art (asteroids, stations, walls); without it the game draws its plain NEW tiles.
        & python (Join-Path $PSScriptRoot 'original-assets/stage_level_art.py')
        if ($LASTEXITCODE -ne 0) { Write-Warning 'Original map art was not staged; run scripts/sync-reference-assets.ps1, then try again.' }
    }
    $uiArt = Join-Path $repoRoot 'client/OriginalContent/ui/ui.json'
    # Re-stage when ui.json is missing or was written for another schema or canonical commit (OriginalUiArt reads schema 1 only).
    $uiArtCurrent = $false
    if (Test-Path -LiteralPath $uiArt) {
        try {
            $staged = Get-Content -LiteralPath $uiArt -Raw | ConvertFrom-Json
            $uiArtCurrent = $staged.schemaVersion -eq 1 -and $staged.canonicalCommit -eq 'eb1514eaae7f9b9425307d9cc043c74ecdd15e35'
        } catch { $uiArtCurrent = $false }
    }
    if (-not $uiArtCurrent -and (Test-Path -LiteralPath (Join-Path $repoRoot '.tools/references/cosmic-rift-assets/BLO/cruiart.blo'))) {
        # Original radar frame (CFG [Uiart] RadarBorder); without it the radar keeps its plain NEW frame.
        & python (Join-Path $PSScriptRoot 'original-assets/stage_ui_art.py')
        if ($LASTEXITCODE -ne 0) { Write-Warning 'Original radar frame was not staged; run scripts/sync-reference-assets.ps1, then try again.' }
    }
    $sounds = Join-Path $repoRoot 'client/OriginalContent/sounds/sounds.json'
    # Re-stage when sounds.json is missing or was written for another schema or canonical commit (OriginalSounds reads schema 1 only).
    $soundsCurrent = $false
    if (Test-Path -LiteralPath $sounds) {
        try {
            $staged = Get-Content -LiteralPath $sounds -Raw | ConvertFrom-Json
            $soundsCurrent = $staged.schemaVersion -eq 1 -and $staged.canonicalCommit -eq 'eb1514eaae7f9b9425307d9cc043c74ecdd15e35'
        } catch { $soundsCurrent = $false }
    }
    if (-not $soundsCurrent -and (Test-Path -LiteralPath (Join-Path $repoRoot '.tools/references/cosmic-rift-assets/BLO/WeaponSounds.blo'))) {
        # Original weapon, engine and docking sounds; without them the game is silent.
        & python (Join-Path $PSScriptRoot 'original-assets/stage_sounds.py')
        if ($LASTEXITCODE -ne 0) { Write-Warning 'Original sounds were not staged; run scripts/sync-reference-assets.ps1, then try again.' }
    }
    $shots = Join-Path $repoRoot 'client/OriginalContent/shots/shots.json'
    # Re-stage when shots.json is missing or was written for another schema or canonical commit (OriginalShotArt reads schema 1 only).
    $shotsCurrent = $false
    if (Test-Path -LiteralPath $shots) {
        try {
            $staged = Get-Content -LiteralPath $shots -Raw | ConvertFrom-Json
            $shotsCurrent = $staged.schemaVersion -eq 1 -and $staged.canonicalCommit -eq 'eb1514eaae7f9b9425307d9cc043c74ecdd15e35'
        } catch { $shotsCurrent = $false }
    }
    if (-not $shotsCurrent -and (Test-Path -LiteralPath (Join-Path $repoRoot '.tools/references/cosmic-rift-assets/BLO/ExplosionEffects.blo'))) {
        # Original shots, trails and explosions; without them they keep their plain NEW shapes.
        & python (Join-Path $PSScriptRoot 'original-assets/stage_shot_art.py')
        if ($LASTEXITCODE -ne 0) { Write-Warning 'Original shot art was not staged; run scripts/sync-reference-assets.ps1, then try again.' }
    }
    if (-not $NoBuild) {
        & $dotnetExe build client/RogueTrader.Client.csproj --configuration Debug --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Client build failed.' }
        & $godotExe --headless --path client --editor --import --quit
        if ($LASTEXITCODE -ne 0) { throw 'Godot import failed.' }
    }
    & $godotExe --path client
    if ($LASTEXITCODE -ne 0) { throw 'Game exited with an error.' }
} finally { Pop-Location }
