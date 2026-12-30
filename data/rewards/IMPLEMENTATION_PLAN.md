# Reward data implementation plan

Authority: [master §18 Milestone 2](../../ROGUE_TRADER_2_PLAN.md#milestone-2--rogue-trader-core-gameplay), [data plan](../IMPLEMENTATION_PLAN.md), queue [M7 brief](../../docs/tasks/m7.md) and [M9 brief](../../docs/tasks/m9.md). November 1, 2026.

## Purpose

`kill_reward.json` sets the credits the testbed client pays when the player destroys a sector practice target. `RogueTrader.Trading.KillRewardDefinition` loads it; the build stages it into `client/GameData/rewards/`.

## From the originals

| Data       | Source                                                                                                                                                                                                                    |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 75 credits | `CFG/rogue.cfg` `[Cash]` section at line 234 (`KillReward=75` on line 239) at pinned `eb1514e`, read by `OriginalRewardBlock` (RT-F051). `KillRewardTests.ShippedCreditsMatchThePinnedRogueCfg` fails if the file drifts. |

## NEW/provisional (listed in the file's `newRules`)

-   The raw value is paid as a flat credit amount per destroyed target. Practice targets do not use the `[Cash]`/`[Bounty]` formula (see [plan.d/rt-f051.md](plan.d/rt-f051.md) for why); it applies to pilot kills.
-   The three sector targets are NEW practice targets, not original NPCs. Each pays once per respawn wave (transaction id `kill-<sector instance>|<wave>|<target>`, each text part with its length in front, such as `3:abc`). Once the whole group is destroyed it respawns at its starting positions after `targetRespawnSeconds` in `data/sectors/first_contact.json` (60 s, NEW, chosen by Steve on November 1, 2026). A sector reset keeps destroyed targets down and the timer running; a relaunch starts a fresh group (target state is not saved).
-   A kill drops nothing.

## Open

-   [ ] RT-F051: the formula, sharing, bounty and award order are now implemented and tested for pilot-versus-pilot kills ([plan.d/rt-f051.md](plan.d/rt-f051.md)); open: wiring them to a multiplayer kill event, points/experience stats, the NWS variants and native verification.
-   [ ] Original NPC kills (pirates, RT-F060) and their drops; the provisional pirate controller (queue M6) is still not wired into the world.
