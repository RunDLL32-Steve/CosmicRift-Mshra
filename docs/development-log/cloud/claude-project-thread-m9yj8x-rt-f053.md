Review status: review-pending

# cloud/claude-project-thread-m9yj8x-rt-f053

-   RT-ID: RT-F053 (Private/free trader teams), slice: the Free Traders team (CFG [TeamInfo4]) and server-validated manual team switching. Stacked on cloud/claude-project-thread-m9yj8x-rt-f052 (8134049, warp groups).
-   The catalog box stays OPEN: private numbered frequencies, passwords, `?teamkick`, and native verification are not done.

## What changed

-   Team data: `OriginalMapBuilder.BuildSector` adds team 4 Free Traders (MaxPlayers 10) with `autoBalanced=false` and no `homeStationId` (`TeamDefinition.AutoBalanced`, `HasHomeStation`). `data/sectors/rogue.json` regenerated; the station builder gives only teams with a home station a store.
-   Terrain flag: `TerrainRule.TeamChangeEnabled` (CFG [TerrainN] TeamChangeEnabled) in `data/sectors/rogue_map.json`, regenerated with RT_WRITE_DERIVED_MAP=1 (tiles unchanged).
-   `TeamRoster`: the balance rule skips teams that are not AutoBalanced; `MoveTo`, `Rebalance`, `PreviewBalanced` added. Steve's rule (first pilot Cold Harbor, then emptiest) is unchanged.
-   `TeamSwitch` (server/RogueTrader.Trading): `Evaluate` (rules), `SwitchAsync` (check, save team and wipe together, then move on the roster), `Restore` (relogin). `PlayerProfile.ChosenTeam` (schema 9, migration V8ToV9; it was 8 until #140 took that number) and `TransactionProcessor.SelectTeamAsync` persist it; the same save removes the join event's hold items.
-   Client: pause menu buttons JOIN FREE TRADERS and JOIN A STATION TEAM (`FlightHud.JoinTeamRequested`) call `GameClient.SwitchTeam`, which commits pending pickups, calls the server check, rebuilds the world (warp through group 0 puts a Free Trader in DeepSpaceWarpA), keeps the hull. A relogin/relaunch restores the team.

## Review fixes (PR #147)

-   R1-2: `SwitchAsync` requires ordinal equality of the pilot id and `session.ProfileId` and refuses with `IdentityMismatch` (nothing evaluated, saved or moved). Test mixes two pilots/profiles both ways, then checks the matching request and a retry.
-   R1-1: the client resolves the join warp first (`ResolveEntry`, same world id as the new world) and passes the destination `ShipCondition` (current hull, entry position) to `SwitchAsync`/`SelectTeamAsync`; team, hold wipe and position are one saved revision. The second `SaveShip()` is gone. A failed save reports the refusal and reloads, changing nothing; the change is keyed on the saved team, so a retry never wipes twice. Tests: failed save leaves team/hold/ship unchanged, retry then reopen gives Free Traders in the DeepSpaceWarpA box with the original hull and one wipe; a save that landed before the write threw is not repeated. Smoke segment checks the saved ship is already at the entry.

## Original evidence and NEW parts

-   ORIGINAL: rogue.cfg [TeamInfo4], [Arena] (lines 27-83), [Event] Hold1/Hold2/JoinTeam/ManualJoinTeam (2492-2511), [TerrainN] TeamChangeEnabled; LIO row 28 DeepSpaceWarpA; Rogue.nws 44-52 (any player can use any SpaceDock; private teams spawn randomly in deep space).
-   RECONSTRUCTED (emulator bb97579): Commands.cs `team()` (terrain, min energy, manual switch, full team), Team.cs `addPlayer` line 222 (manualJoinTeam), CfgInfo.cs `GetBool` (AllowManualTeamSwitch=2 reads as true, only "on"), Arena.cs 472-474. TeamSwitchMinEnergy 500000 / 1000 = 500 energy in the same unit as ship MaximumEnergy (1700).
-   NEW: Free Traders is chosen only through the explicit button and a militia team only through the balance rule; no home store for Free Traders (any pilot uses any SpaceDock per the NWS; Trading Posts, Repair Docks and Refineries stay public); energy refill = the ship's maximum; the fallback spawn recorded for the team is the open tile nearest the DeepSpaceWarpA centre; the chosen team is saved as `chosenTeam`.
-   Cost to the player, by the original rule: joining wipes unrefined Tellerium, Iron Ore, Krandazite, Wreckage and deployables. The wipe also happens when going back to a station team. Refined ore and Alloy stay. Deployable items (Hold2) do not exist in profiles yet.
-   Not a teleport/heal exploit: only in a store zone, needs 500 energy, hull is kept, cargo is lost, and joining the team already held changes nothing. Note that store zones drain 200 energy per second, so the 500 energy minimum means switching soon after entering a zone (as in the original).

## Open

-   Private frequencies (`?team <name>[:password]`, owner, `?teamkick`, `?teampassword`, MaxPerFrequency 5): not built; needs several pilots in one sector to mean anything.
-   Whether the original lets a pilot pick a militia team by name here (the emulator does); only the balance rule is offered, as Steve asked.

## Results

-   tests/Unit: see the final report. Godot import and --smoke-test: all CLIENT\_\*\_SMOKE_PASS lines, including the new Free Traders join, refusal in open space and relaunch.
