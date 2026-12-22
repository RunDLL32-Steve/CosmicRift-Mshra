Review status: ready-for-review

# Branch log: claude/project-thread-uu9ey3-mold (Solar Mold and Mold Spores)

Scope: playable slice of RT-F062, and the placement correction for the Null structures of RT-F059. Details, evidence classes and open questions: [plan entry](../../../server/RogueTrader.Simulation/plan.d/rt-f062.md).

Stacked on `claude/project-thread-uu9ey3-ammo` (PR #153). Merge after #153.

## December 22, 2026

-   Spawners can place around an object with a relative id: spores around the mold, Null structures around row 54 Tellerium.
-   A structure can be unarmed (the Solar Mold).
-   Time away runs the structure spawners in time order.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): client build 0 warnings; `dotnet test tests/Unit` with pinned assets at `eb1514e` 1,588 passed, 1 failed, 5 existing skips; the failing test assumed no no-team structure at the start, was narrowed to the Null kinds and then passed in a run of the Null and mold tests (30 passed); 6 integration tests passed; Godot `--smoke-test` passed; mold, spores and their shots checked in a rendered capture; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review.
