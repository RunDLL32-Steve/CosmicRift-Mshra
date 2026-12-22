Review status: ready-for-review

# Branch log: claude/project-thread-uu9ey3 (weapon store, gun slot and bomb slot)

Scope: RT-F033/F035 gun and bomb slots, and the playable slice of the guns RT-F076, F087, F125, F130 and F243 and the bombs RT-F082, F086, F089, F092, F135, F146, F225 and F233. Details, evidence classes and open questions: [plan entry](../../../server/RogueTrader.Trading/plan.d/weapon-store.md).

Not stacked. Base: origin/main 94b93bc. Expected conflicts with open PRs: `ApplyDamage` in `WorldSimulation.cs` (#130, #136, #139), `StationDefinition.CreatePriceTable` and the station JSON (#138, #141, #142), and `ShipInput`, `SimulationRecording` and `FlightInput` (#139).

## December 22, 2026

-   Home stores sell five original guns on a Weapons page. Buying one charges the saved profile once and fits it to the ship in place.
-   Eight energy bombs sell on the same page for the separate bomb slot; B fires them. Their blast, and the Meson Cannon's, also hurts the ship that fired (damageMode 0).
-   Shots can carry a blast that reaches ships beside the hit. Meson Cannon, Fusion Torch and the bombs use it.
-   `ShieldRule.Hit`: a hit with no drain now hurts the hull when the shield is empty (it needed `shield < drain`, which 0 and 0 never met).

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419, not committed; Godot 4.5.1 mono Linux): solution and client builds 0 warnings; `dotnet test tests/Unit` with pinned assets at `eb1514e` 1,330 passed, 0 failed, 5 existing skips; Godot `--smoke-test` with CLIENT_INPUT_SMOKE_PASS, CLIENT_STATION_SMOKE_PASS and CLIENT_SMOKE_PASS; Weapons page checked in a rendered capture; `format-check.py` and `check-trackers.py` pass.

Not verified: the Windows export, the `verify.ps1` wrapper and any comparison with the native client.

Resume point: independent review, then the guns that need ammunition.
