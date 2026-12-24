Review status: ready-for-review

# Branch log: claude/project-thread-uu9ey3-structures (structures pilots build)

Scope: playable slices of RT-F055, RT-F056 and RT-F057. Details and open questions: [plan entry](../../../server/RogueTrader.Simulation/plan.d/rt-f055.md).

Contains `claude/project-thread-uu9ey3` (#157, the starting ship choice). Merge after #157.

## December 22, 2026

-   Outpost, GunSat and BeamSat: kits, placement with the original limits, trades and products at a standing outpost, persistence.
-   Micro Refinery and Micro Repair Dock: the refinery and repair services of the fixed sites, at built sites.
-   Defense Manufactory and Nanobot Control System: timed products, the item a kit needs and the hull check. The Munitions Manufactory was derived first and then left out, because its skill logic excludes every hull.
-   The store, outpost, repair dock and manufactory pages were checked in rendered captures.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): client build 0 warnings; `dotnet test tests/Unit` with pinned assets at `eb1514e`, 1,611 passed, 0 failed, 5 existing skips; 6 integration tests passed; Godot `--smoke-test` passed with a new step that buys the kit, builds the outpost with Home, builds a GunSat there and relaunches; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

December 24, 2026, on the merge with #157: 1,616 unit tests passed, 0 failed, 5 existing skips; 6 integration tests and the Godot smoke test passed.

Review follow-ups, on the merge with main at 55e6863 (texts only, no behaviour change): kits and spectator mode (R1-1), damaged structures keep their services as in the emulator (R1-2), changing team takes the kits (R1-3). The files of 55e6863 equal the #157 head these tests ran on.

Resume point: independent review.
