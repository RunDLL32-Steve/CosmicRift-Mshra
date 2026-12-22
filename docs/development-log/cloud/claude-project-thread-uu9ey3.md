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
