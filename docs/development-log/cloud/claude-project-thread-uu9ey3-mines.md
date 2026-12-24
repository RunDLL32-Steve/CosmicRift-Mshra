Review status: ready-for-review

# Branch log: claude/project-thread-uu9ey3-mines (Moltor and Bio Mines)

Scope: store and simulation support for the Moltor and Bio Mines (RT-F090 and RT-F126) for pilots who fly a Grazi or Skithzar hull, and the one-kind and shared live limits of RT-F038. On this branch alone no new pilot can reach such a hull, only the Terran ones and the Plasma Mine (review finding R2-1 of #156); the starting ship choice on `claude/project-thread-uu9ey3` opens the way. Details and open questions: [plan entry](../../../server/RogueTrader.Simulation/plan.d/rt-f038.md).

Contains `claude/project-thread-xl0fa3` (PR #155), which contains #153 and #154. Merge after #155.

## December 22, 2026

-   `OriginalMineBuilder.StoreMines` derives every "Space Mines" row with known rules; the hulls come from the same f[5] reading as the store guns.
-   `WorldSimulation` takes the mines the hull can lay and the kinds that may lie in a saved sector, instead of one mine.
-   Review finding R1-1 of #153: the station smoke test fires a round and at once reloads the profile, then relaunches, and requires the round to stay used. It fails without the `RecordAmmoUse` call in `ReconcileHold`, and without both calls on the sector-save path. Either of those two covers a relaunch alone.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): client build 0 warnings; `dotnet test tests/Unit` with pinned assets at `eb1514e`, on the merge with #155, 1,594 passed, 0 failed, 5 existing skips; 6 integration tests passed; Godot `--smoke-test` passed after one smoke step was changed to pick the Plasma Mine from the three mines; the Upgrades page was checked in a rendered capture; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review.
