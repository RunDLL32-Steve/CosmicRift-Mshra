Review status: review-pending

# cloud/claude-project-thread-m9yj8x-rt-f054

-   RT-ID: RT-F054 (HyperCore and warp routes), slice: HyperCore, Hyper Jump, Hyper Recall. Stacked on claude/project-thread-m9yj8x-rt-f052 (8134049, warp groups). The catalog box stays OPEN: Hyper Beacon, Controlled Hyper Jump, Hyper Gate, Portal, Warp-Start and Warp-Team need a target picker or beacons; native verification of energy and delays is not done.

## What changed

-   `OriginalWarpItem` (OriginalData) now names the emulator's WarpItem fields (requiredItem, requiredItemAmount, energyCostTerrain0..15, fire delays, warpMode, warpGroup, accuracyRadius, portalTime) with golden tests on rows 110, 111 and 118.
-   Store: HyperCore (5000, id 2011), Hyper Jump (2500, id 25) and Hyper Recall (2500, id 31) were already listed with "no effect yet"; they now carry `UpgradeEffect.WarpAbility`, so they are buyable at every home store at their raw f[8] prices. They are profile upgrades: one each (`UpgradeAlreadyOwned`), kept on destruction, saved with the profile. They skip the held-category slot (Jump and Recall are both category 18) so both can be owned. The derived `data/stations/trading_outpost.json` now has `warpAbilities`. Edits to `OriginalStationBuilder` / `UpgradeEffects` are additive (RT-F048 overlap).
-   Use: `HyperDrive.Use` (Trading) validates and `WorldSimulation.WarpPlayer` moves the ship (position and energy only; velocity, heading, hull kept, as the emulator's `ResetNone`). Client keys J (Hyper Jump) and K (Hyper Recall), the HUD notice shows the server message, the ship is saved at its new position at once. Seeded randomness is the server's (`SeededWarpRandom`).

## Original evidence (bb97579)

-   `Assets/Itm/ItmInfo.WarpItem.cs` field layout; `ZoneServer/Game/Arena/ScriptArena.cs:1721-1865` (`handlePlayerWarp`, mode Lio -> `Logic_Lio.Warp(ResetNone, ...)`, mode RandomWarp); `ZoneServer/Logic/Packets/Update/Game.cs:~389`; `Protocol/Helpers/Player.cs:23` (ResetFlags); CFG WarpDamageIgnoreTime=100. The emulator does no server-side energy, ammo, HyperCore or delay check (client side), so those rules are NEW readings of the record fields.
-   Rogue.itm = Rogue_mp.itm for these rows: Hyper Jump f[93]=0 (RandomWarp), f[94]=9; Recall f[93]=6 (Lio), f[94]=10; required item 2011 x1; energy block -2 x16; f[54]=50, f[57]=1000.
-   Hyper Recall: group 10 = HyperBuoyWarp (RelativeId 10). No object of the pinned Rogue.lio has relative id 10 (only that row), NWS 410-411 say the buoy was removed, so group 10 never resolves and Recall falls back to the team's group-0 spawn (militia SpaceDock side). A later Hyper Beacon can feed `TeamEntry.Recall`'s buoy callback.

## NEW / provisional (ask Steve)

-   Energy block: -1 forbids the terrain, -2 = needs and spends the ship's full energy, >= 0 thousandths of energy. All 16 terrains are -2, so a jump costs the whole energy bar and cannot be used in a safe-zone dock (energy drains to 0 there).
-   fireDelay f[54] = 0.5 s between warps, entryFireDelay f[57] = 10 s after the ship enters the world (counted in world ticks).
-   Hyper Jump uses the item's group 9 although its mode is the emulator's RandomWarp (which ignores the group); the landing is a random open point of the whole 15000 x 15000 box chosen by the server.
-   Keys J and K; the notice texts; HyperCore, Jump and Recall are outside the held-category slot.
-   Not modelled: WarpDamageIgnoreTime, antiwarp, IsWarpable per hull, ball/flag carrier rules.

## Tests

-   New: `HyperDriveTests` (14), `OriginalWarpItemFieldTests` (5, four need the pinned assets). Updated `OriginalStationTests`.
-   tests/Unit: 1332 passed, 13 skipped, 1 failed (C1 BloCanonicalTests, LFS, environmental). Godot import and --smoke-test: all CLIENT\_\*\_SMOKE_PASS lines.

## Review round 1 (R1-1, R1-2)

-   R1-1: `FlightInput.Initialize` migrates actions missing from a saved controls file (J/K hyper actions, the sector map; the same migration applies to PR #124's strafe actions): saved actions keep their keys, a new action takes only default keys no other action uses, else it ends unbound, and the migrated set is saved so an unbound state (empty entry) survives later loads. Covered by new cases in `ClientInputSmokeTest` (legacy forward=J / fire=K only thrust / fire, unbound persists, rebind persists, no-conflict defaults apply).
-   R1-2: `HyperDrive.Use` applies the full-energy tolerance only when the terrain field is exactly -2; a nonnegative cost is compared with the actual energy, so a cost above capacity is refused unchanged. `HyperDriveTests.ChargedPerTerrain_AndForbiddenTerrainIsRefused` extended (above capacity, exact capacity, -2, refusal leaves position, energy, Warps and cooldown unchanged).
