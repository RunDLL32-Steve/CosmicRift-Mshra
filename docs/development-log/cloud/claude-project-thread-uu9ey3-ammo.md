Review status: ready-for-review

# Branch log: claude/project-thread-uu9ey3-ammo (guns that use ammunition)

Scope: playable slice of RT-F085 and RT-F084 with the Light and Heavy Mass Driver and the Moltor Cannon, their ammunition, and resale of bought weapons. Details, evidence classes and open questions: [plan entry](../../../server/RogueTrader.Trading/plan.d/weapon-ammunition.md).

Stacked on `claude/project-thread-uu9ey3` (PR #152), which is stacked on PR #149. Merge after #152.

## December 22, 2026

-   Four guns and their four ammunition items sell on the Weapons page; each shot takes a round from the hold and the profile is charged once a second.
-   Bought guns and bomb projectors sell back for their raw f[15].
-   A gun with no rounds is passed over at docking, a store purchase and a new world.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): solution and client builds 0 warnings; `dotnet test tests/Unit` with pinned assets at `eb1514e` 1,579 passed, 0 failed, 5 existing skips; 6 integration tests passed; Godot `--smoke-test` with CLIENT_INPUT_SMOKE_PASS, CLIENT_STATION_SMOKE_PASS and CLIENT_SMOKE_PASS, including buying, loading and firing the Mass Driver; Weapons page checked in a rendered capture; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review, then the beam weapons once Steve has chosen their inherited speed.
