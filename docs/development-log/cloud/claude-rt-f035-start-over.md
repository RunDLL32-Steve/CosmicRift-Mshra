Review status: ready-for-review

# Branch log: claude/rt-f035-start-over (start over with another ship)

Scope: the `?wipecharacter` slice of RT-F035. Details, sources and open questions: [plan entry](../../../server/RogueTrader.Trading/plan.d/rt-f035.md).

Stacked on `claude/project-thread-uu9ey3` (PR #159) at 3aa6c82. Merge after #159.

## December 24, 2026

-   One save turns the open profile into a new pilot's in the chosen starting ship. The ledger and applied transaction ids are kept.
-   START OVER in the pause menu, with a second press to confirm and two ways out.

Verified in the cloud container (SDK 8.0.134 instead of the pinned 8.0.419; NuGet is blocked, so the tests ran through a small stand-in for the xunit runner with xunit's own `Assert` source; pinned text assets at `eb1514e`): 1,627 unit tests passed, 13 skipped (5 archived keys, 8 that need `Rogue.lvl`), 1 failed because the `.blo` art files are Git LFS pointers here; 6 integration tests passed; `format-check.py` and `check-trackers.py` pass.

Not verified here: the client build and the Godot smoke test, which has a new start-over step, run only in Windows CI. The new button and screen were not seen in a rendered capture. No comparison with the native client.

## December 30, 2026

Review round 1 approved `c835709ef` and asked for main to be merged before retargeting. Merged main `4cddb20` (#159 is part of it). The one conflict was the key handling in `GameClient.cs`: main's messaging help, key listing and the picker each keep their own Escape. START OVER also stays shut while a help page is open.

## December 31, 2026

Review round 2 found two majors. Main `d7c3ef6` is merged.

-   **R2-1:** a reset is saved under its own id. When a save reports a failure, the session reads the profile back and looks for that id: found, it drops the old orders and the client moves into the new pilot's world as usual; not found, the old pilot is unchanged. If the profile cannot be read either, the picker stays open and every button checks again, so the old ship never flies against the new profile.
-   **R2-2:** the promise is narrowed to ids inside the idempotency window. The client saves the sector twice after settling what the old pilot is owed, so neither the file nor its backup still lists a reward.

-   **R3-1** (round 3): closing the window in that unclear state could reload the profile and save the old ship into it. Now only `ConfirmStartOverAsync` can open the profile again, so every other save and reload is refused until the reset is settled.

The client side of these has no smoke step, because the smoke test cannot make a save fail; the session and store rules are unit tested.

Resume point: independent re-review of the new head.
