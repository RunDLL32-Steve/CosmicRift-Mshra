# claude/project-thread-xl0fa3: backlog review follow-up (December 22, 2026)

Scope: the minor findings left after the backlog merge. Acceptance: time away gives the same minerals however it is split, and a spectator enters again through the team's entry warp group.

-   RT-IDs touched, none claimed or ticked: RT-F052 (entry warps), RT-F065 (dock limit), mineral field (queue M7).
-   #146 R2-1: `GameClient.SpectatorEntry` draws the entry once per stay in spectator mode through `TeamEntry.Enter`. The saved ship, the ship picker and the offline return use the same point.
-   `ElapseMineralSpawns`: the long-gap shortcut is removed, so every attempt and random draw runs. Expired mineral ids are forgotten, because a spawn never reuses a number. `SectorMap.LongestPrizeExpireTicks` had no other use and is removed.
-   #136 R6-1 (satellite spawner order) is fixed in #154, not here.

Verified on Linux (SDK 8.0.134, pinned originals): build without warnings, 1,568 unit tests (5 skipped), 6 integration tests, Godot smoke test, trackers and format. The new split-time test fails on the old code. The longest possible absence (about 414 days) takes about 7 s in the Debug test run.

Not verified: native client. Status: done, waiting for review.
