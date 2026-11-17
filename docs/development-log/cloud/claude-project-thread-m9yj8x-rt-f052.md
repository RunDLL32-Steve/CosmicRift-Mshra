Review status: review-pending

# cloud/claude-project-thread-m9yj8x-rt-f052

-   RT-ID: RT-F052 (Public militia spawn/strongholds), behaviour slice: the original warp-group model and its use for entering a team and respawning. Base: main 22f0cd4. RT-F053 (Free Traders in DeepSpaceWarpA) and RT-F054 (Hyper Jump/Recall, warp groups 9/10) are meant to stack on this branch.
-   The catalog box stays OPEN: native verification of spawn/death and dock access, and NWS 46-50 stronghold choice, are not done.

## What changed

-   `OriginalWarpField` / `OriginalWarpGroup` (shared/RogueTrader.OriginalData): the 13 LIO type 4 rows of Rogue.lio (f[10]..f[17] per LioInfo.WarpField.cs) and their groups (0: 11 rows, 9: RandomHyperJump, 10: HyperBuoyWarp).
-   `data/sectors/rogue_map.json` now carries every warp row (`warpFields`, raw LIO x/y plus world x/y = LIO - 48), `initialEntryWarpGroup` (CFG [WarpGroup] InitialEntry = 0) and `respawnWarpGroup` (CFG [Event] KilledByEnemy/KilledByTeam `warp=0`). Regenerated with RT_WRITE_DERIVED_MAP=1 through `OriginalMapBuilder.WithWarpRows` (the LVL is an LFS pointer in this cloud, so the tiles were kept as committed; the LFS-backed oracle `CommittedMap_MatchesPinnedLevel` builds the same document).
-   `WarpResolver` (server/RogueTrader.Simulation): emulator `Logic_Lio.Warp` with an injectable `IWarpRandom`; `SeededWarpRandom` (SplitMix64) for determinism.
-   `TeamEntry.Enter/Respawn` (server/RogueTrader.Trading) and `GameClient.NewWorld`: a new world's spawn is drawn by the warp group, seeded from the world id. A saved ship position is still restored by `ShipPlacement`; TeamRoster is unchanged; the 20% destruction penalty is unchanged.

## Original evidence and NEW parts

-   ORIGINAL/RECONSTRUCTED: field layout and algorithm from the emulator (bb97579) `LioInfo.WarpField.cs`, `Logic/Lio/Warp.cs`, `ArenaLio.findRelativeID`, `Helpers.randomPositionInArea`, `Arena.getPlayersInBox`; CFG [Event] lines 2502-2506.
-   NEW: the emulator's blocked-tile retry draws its random point in half the half-box and then discards it (the client picks a point in the box). Here the first open random point of up to 10 in the whole box is used; when none is open the nearest open tile to the centre is used; a box with no open tile drops that row. SplitMix64 seeding. Relative-id points are world coordinates and are not offset again. Previously a team spawned at the open terrain-10 point nearest its first box centre; that point stays as the catalog's team spawn and the fallback.

## Results

-   tests/Unit: 1311 passed, 13 skipped, 1 failed (C1 BloCanonicalTests, LFS, environmental). Godot import and --smoke-test: all CLIENT\_\*\_SMOKE_PASS lines.
