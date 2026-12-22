Review status: ready-for-review

# Branch log: claude/project-thread-uu9ey3-structures (structures pilots build)

Scope: playable slices of RT-F055 and RT-F056. Details and open questions: [plan entry](../../../server/RogueTrader.Simulation/plan.d/rt-f055.md).

Contains `claude/project-thread-uu9ey3-mines`, which contains #153, #154 and #155. Merge after the mines.

## December 22, 2026

-   Outpost, GunSat and BeamSat: kits, placement with the original limits, trades and products at a standing outpost, persistence.
-   Micro Refinery and Micro Repair Dock: the refinery and repair services of the fixed sites, at built sites.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): client build 0 warnings; `dotnet test tests/Unit` with pinned assets at `eb1514e`, 1,607 passed, 0 failed, 5 existing skips; Godot `--smoke-test` passed with a new step that buys the kit, builds the outpost with Home, builds a GunSat there and relaunches; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review.
