Review status: ready-for-review

# Branch log: claude/project-thread-uu9ey3 (weapon store, gun slot and bomb slot)

Scope: RT-F033/F035 gun and bomb slots, and the playable slice of the guns RT-F076, F087, F125, F130 and F243 and the bombs RT-F082, F086, F089, F092, F135, F146, F225 and F233. Details, evidence classes and open questions: [plan entry](../../../server/RogueTrader.Trading/plan.d/weapon-store.md).

Stacked on the end of the open PR stack: `claude/project-thread-ypyib7-rt-f048` (PR #149) at 5f0e077, which holds #130, #131, #136, #138 to #142 and #145 to #151. Merge this one last.

## December 22, 2026

-   Home stores sell five original guns on a Weapons page. Buying one charges the saved profile once and fits it to the ship in place.
-   Eight energy bombs sell on the same page for the separate bomb slot; B fires them. Their blast, and the Meson Cannon's, also hurts the ship that fired (damageMode 0).
-   Shots can carry a blast that reaches ships beside the hit. Meson Cannon, Fusion Torch and the bombs use it.
-   `ShieldRule.Hit`: a hit with no drain now hurts the hull when the shield is empty (it needed `shield < drain`, which 0 and 0 never met).
-   Merged the finished PR stack in: a blast now also reaches defense satellites and Null stations, skips a spectator, and a fired bomb restarts the dock clock like any shot.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): solution and client builds 0 warnings; `dotnet test tests/Unit` with pinned assets at `eb1514e` 1,566 passed, 0 failed, 5 existing skips, 6 integration tests passed; Godot `--smoke-test` with CLIENT_INPUT_SMOKE_PASS, CLIENT_STATION_SMOKE_PASS and CLIENT_SMOKE_PASS; Weapons page checked in a rendered capture; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review, then the guns that need ammunition.

## December 22, 2026: Solar Mold and Mold Spores (second pull request from this branch, after #152 merged)

Scope: playable slice of RT-F062, and the placement correction for the Null structures of RT-F059. Details, evidence classes and open questions: [plan entry](../../../server/RogueTrader.Simulation/plan.d/rt-f062.md).

Contains `claude/project-thread-uu9ey3-ammo` (PR #153). Merge after #153.

-   Spawners can place around an object with a relative id: spores around the mold, Null structures around row 54 Tellerium.
-   A structure can be unarmed (the Solar Mold).
-   Time away runs the structure spawners in time order.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): client build 0 warnings; `dotnet test tests/Unit` with pinned assets at `eb1514e` 1,588 passed, 1 failed, 5 existing skips; the failing test assumed no no-team structure at the start, was narrowed to the Null kinds and then passed in a run of the Null and mold tests (30 passed); 6 integration tests passed; Godot `--smoke-test` passed; mold, spores and their shots checked in a rendered capture; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review.

## December 24, 2026: starting ship choice (RT-F035)

The branch now holds `claude/project-thread-uu9ey3-mines` (#156) and merges after it. Details and sources: [plan entry](../../../server/RogueTrader.Trading/plan.d/rt-f035.md).

-   A pilot without a save chooses one of the twelve original hulls; the server creates the profile in it.
-   Answers finding R2-1 of #156: the Grazi and Skithzar hulls, and what only they can carry, had no route from the Asp.

-   Review finding R1-1 of #157: a check or capture run without a save now uses a throwaway folder, so it no longer takes the pilot's one choice. Checked with empty user folders: `--capture`, `--capture-station` and `--verify-original-input` (which stops at startup here, without staged content) left no profile, and a mistyped flag or a later plain run still offered the choice.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): client build 0 warnings; `dotnet test tests/Unit` with pinned assets at `eb1514e`, 1,599 passed, 0 failed, 5 existing skips; 6 integration tests passed; Godot `--smoke-test` passed with a new step that offers the twelve ships, leaves without choosing, chooses the Rak'Kir, checks the Grazi mines and relaunches; the choice screen was checked in a rendered capture (`--capture-starting-ships`); `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review.

## December 24, 2026: beam weapons (after #158)

Scope: playable slices of RT-F169, RT-F170, RT-F223 (Laser Cannon) and the beam part of RT-F036. Details, evidence classes and open questions: [plan entry](../../../server/RogueTrader.Trading/plan.d/beam-weapons.md).

-   Home stores sell the Laser Cannon, HEL Cannon and Particle Beam. Their shots keep 55% of the ship's velocity.
-   A bought gun is fitted ahead of the hull's own gun.
-   Follow-ups to the review of #158 (texts only): kits and spectator mode (R1-1), damaged structures keep their services as in the emulator (R1-2), changing team takes the kits (R1-3).

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): client build 0 errors; `dotnet test tests/Unit` with pinned assets at `eb1514e`: 1,624 passed, 0 failed, 5 existing skips; 6 integration tests passed; Godot `--smoke-test` passed; Weapons page checked in a rendered capture; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review.

## December 24, 2026: missile slot and two launchers

Scope: playable slices of RT-F142 and RT-F176. Details, evidence classes and open questions: [plan entry](../../../server/RogueTrader.Trading/plan.d/missiles.md).

-   A third weapon slot (held category 9) with its own key and delay, the Tachyon Rocket Launcher and the Moltor Crystal Launcher.
-   Replay format 6 (missile flag).
-   RT-F058 (stealing structures) was looked at and left for online play: only another team's structure can be stolen, and no source names the action.

Verified in the cloud container: 1,632 unit tests passed, 0 failed, 5 existing skips; 6 integration tests and the Godot smoke test passed, with a new step that fires the slot with N.

## December 24, 2026: Missile Manufactory

Scope: playable slice of RT-F264 (VEH 425). Details: [plan entry](../../../server/RogueTrader.Simulation/plan.d/rt-f055.md).

-   The kit, and the two products a launcher in the game fires.

Verified in the cloud container: 1,633 unit tests passed, 0 failed, 5 existing skips; 6 integration tests and the Godot smoke test passed; Weapons page checked in a rendered capture (its Missiles rows are below the fold and were not captured).

## December 24, 2026: fresh review of #159

-   R3-1: the station smoke test buys a launcher and its rockets with an Excelsior, fires with N, checks the saved round and relaunches. It fails when either call that fits the launcher is removed (both tried).
-   R3-2: a unit test covers the missile delay in the state hash; it fails without the line and without the name in it (both tried).
-   R3-3: the launcher rows' buttons line up with the others.
-   R3-4: README, CONTINUATION, PROGRESS and the folder plans describe the current testbed. No parity box changed.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): 1,634 unit tests passed, 0 failed, 5 existing skips; 6 integration tests and the Godot smoke test passed; the end of the Weapons page checked in a rendered capture; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

## December 24, 2026: ten weapon groups

Scope: dual guns, volley launchers, Rocket Pods and clips, the X-Laser, wall bounces, disabling weapons, shrapnel, splitting missiles, the Moltor Shower Launcher, and the Disruptor and Shard Mines. Each has its own plan entry in `server/RogueTrader.Trading/plan.d/` (the mines in `server/RogueTrader.Simulation/plan.d/`) with evidence classes and open questions.

-   Ten agents checked one feature each against its item rows. Combining them needed one decision: a shot whose muzzle lies in a wall starts in front of the wall, so it bounces instead of exploding at once.
-   Terrain that deletes weapons removes a shot without a blast or pieces, for every weapon.
-   The station smoke test buys a BioPulse Bomb, is caught by its blast off a wall and checks the flight display's systems-off line; the line was also seen in a rendered capture.
-   README, CONTINUATION, PROGRESS and the folder plans describe the new weapons. The original item rows now playable say In progress; no parity box changed.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): 2,120 unit tests passed, 0 failed, 5 existing skips; 6 integration tests and the Godot smoke test passed; the first rows of the Weapons and Upgrades pages checked in rendered captures; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review.

## December 24, 2026: review of #162, round 1

-   R1-1: a side muzzle in or behind a wall now starts its shot in front of the wall, for every weapon and every piece of a burst.
-   R1-2: the sector save keeps the ticks left of switched-off systems. A destroyed ship still comes back with all of them on.
-   R1-3: five plan sentences corrected.
-   R1-4: the Weapons page columns fit the longest row; the station smoke test compares the left edges of all its buttons.
-   R1-5: tests for an unarmed shot at a structure and for a bounce off a rock beside a wall. The spectator condition in `Disable` could never matter and is removed.

Each new test was seen to fail with its rule taken out. Verified in the cloud container: 2,121 unit tests passed, 0 failed, 5 existing skips; 6 integration tests and the Godot smoke test passed; the end of the Weapons page checked in a rendered capture.

## December 25, 2026: the defensive slot

Scope: the Wake Caster and the Bio Orbitor (RT-F234, RT-F245) in a fourth weapon slot fired with V. Rules, evidence classes and open questions: [defensive-weapons.md](../../../server/RogueTrader.Trading/plan.d/defensive-weapons.md).

-   The slot follows the missile slot everywhere: fitting, delay, sector save, state hash, replay (format version 7), flight display, store page and key settings.
-   A shot placed behind the ship is moved back first and sideways second. The station smoke test found that a wall right beside the ship otherwise held a pellet at the ship's centre.
-   A capture showed that the pause menu's key list pushed its lower buttons off a 720-pixel screen, before this change too. The list now scrolls, and the input smoke test checks the last button.
-   The Repulsor Mine shares the slot but is not sold: no source gives the strength of its push.

Review of #163, round 1: the Weapons page's first sentence is shorter, so the store panel is as wide as before (R1-2, checked in a capture), and the client scripts plan counts nineteen key actions (R1-1).

## December 25, 2026: original sounds

Scope: weapon, mine, engine, explosion, docking and ambient sounds (a slice of RT-F024, RT-F066 and RT-F069) and a volume slider. Rules, evidence classes and open questions: [original-sounds.md](../../../client/Audio/plan.d/original-sounds.md).

-   The simulation reports what was fired, went off or bounced in each tick; the client turns that into sound.
-   The map areas are moved by the level's own offset of 48 pixels, which the other LIO rows already were.
-   The container has no loudspeaker, so nobody has listened to the result yet.

## December 25, 2026: original shots, trails and explosions

Scope: the sprites of a slice of RT-F024 and RT-F075. Rules, evidence classes and open questions: [original-shot-art.md](../../../client/Scripts/plan.d/original-shot-art.md).

-   A contact sheet settled the hue field: read as a percentage of the colour circle, a weapon's shot, trail and explosion agree with each other.
-   Checked in rendered captures with four weapons firing at a target.
-   Review round 1: a smoke step now checks sounds and trails in the running game. It fails when either `AfterTick` call or either `StopEngine` call is removed.

## December 26, 2026: original colours on the map

Scope: hue and saturation of the sprites `Rogue.lvl` places. Rules and evidence: [rt-f074.md](../../../scripts/original-assets/plan.d/rt-f074.md).

-   The map's hues are read like the weapons'. Three of the five stations are tinted, each in one hue, which supports the reading; the gas clouds use two hues or none.
-   Checked in rendered captures at three stations and two gas fields.
-   Review round 1: the marker for loaded original map art is printed only when the staged files are loaded, not by the smoke test's generated sprites.
