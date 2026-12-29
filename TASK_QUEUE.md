# Task queue: ordered active index

This file schedules unfinished queue items. Each active row links to one actionable brief in [docs/tasks/README.md](docs/tasks/README.md). The complete feature catalog remains in [ROGUE_TRADER_2_PLAN.md §18](ROGUE_TRADER_2_PLAN.md#18-development-roadmap). Queue IDs G/M/C are scheduling identifiers; queue M1 is not master Milestone 1.

## How to select work

-   Process section A before B, then C, following the master fidelity gate and dependencies. A cloud run takes the first OPEN eligible row, skipping rows claimed by any non-main origin branch or whose dependencies are not MERGED on origin/main. Local-only rows require the listed tools/assets/desktop.
-   Before work, inspect current origin/main, branches, PRs and the item log. Table status is a repository snapshot, not live GitHub state. A row is eligible only when OPEN on current origin/main and every dependency is MERGED there.
-   Any non-main origin branch containing the queue ID or RT-ID in its name, commits or log claims that item, except when its newest commit starts RELEASE under the release procedure below. Claims never expire. Do not take over another owner's claim.
-   Claim before starting: local work creates `claim/<id>-<slug>` with an empty `CLAIM <id> <task> by local` commit, pushes only when authorized, and confirms it with `git ls-remote` before implementation. Cloud work uses its `cloud/<id>-<slug>` branch as the origin-visible claim. A conflicting branch/PR claim means the item is taken. Follow AGENTS.md for push authorization and PR review; without required authorization, stop before scoped work.
-   To release an abandoned claim, only its owner may arrange a reviewed update of the main row to OPEN (claim abandoned: reason) and push a claim-branch commit beginning RELEASE; this is not a timeout or transfer of ownership.
-   Do not push main from a task branch. Branch push, PR, review and merge permissions follow AGENTS.md and the user's current authorization. Do not infer standing authorization from this index.
-   Preserve canonical originals byte-for-byte; put derived results elsewhere. Keep unknown meanings visible; mark invented fixtures NEW. Narrow parsers, generic systems and renderers do not complete original gameplay parity.
-   Run only the focused checks in the brief, following AGENTS.md. Markdown-only changes use python scripts/check-trackers.py.

## A. Fidelity gate

| ID  | Task                                                                            | Where                     | Run             | Depends on        | Status snapshot                                                                                                                                                                   | Brief                    |
| --- | ------------------------------------------------------------------------------- | ------------------------- | --------------- | ----------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------ |
| G1  | Isolated original-client/emulator compatibility and production-engine choice    | Native client             | Local (desktop) | —                 | BLOCKED: user must be present (RT-F380/F384/F387/F393)                                                                                                                            | [G1](docs/tasks/g1.md)   |
| G8  | Validate flight scaling/sentinels against recorded evidence; no gameplay change | Docs + OriginalData tests | Local           | G2, G3 MERGED     | MERGED ([PR 105](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/105), `claude/project-thread-9vx2de`: cloud evidence table; native measurements and G8a subscope remain) | [G8](docs/tasks/g8.md)   |
| G9  | BLO member identity and dependency closure recompute, RT-F069                   | original-assets tools     | Local           | —                 | CLAIMED `claim/g9-dependency-checkpoint`; read-only checkpoint verified, overall acceptance incomplete                                                                            | [G9](docs/tasks/g9.md)   |
| G10 | Original flight/weapons/controls/HUD validation against evidence                | Client + simulation       | Local           | G2, G3, G6 MERGED | PARTIAL (map #118, local boost #120, dock flight #127 and cannon units #133 merged; local strafe #124 and native comparisons open)                                                | [G10](docs/tasks/g10.md) |

## B. Milestone 2 loop

No active rows: M1 to M9 are merged (see the history below).

## C. Additional groundwork

Only after every earlier cloud-eligible row is claimed, merged or blocked. Apply the listed dependencies as hard gates.

No active rows: the former RT-F043, RT-F044, RT-F045, RT-F047, RT-F048, RT-F059, RT-F168 and RT-F278 rows, and C1 and C7, are in Completed queue history below; their native-acceptance and other open questions remain there.

## Completed queue history (not active work)

-   C7 — merged ([PR 117](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/117)): scoped motion prediction/reconciliation acceptance verified. [Evidence](docs/development-log/2026-11-03-c7-publication.md). Live transport/renderer integration and master M3 remain open.
-   G8 — merged ([PR 105](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/105), `claude/project-thread-9vx2de`): cloud evidence table; native measurements and the G8a subscope remain open.
-   RT-F043 — merged ([PR 134](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/134)): a destroyed hull drops its original VEH f[68]/f[69] Wreckage where it died. NWS row 338/340 quantities and spec/team-change order remain open.
-   RT-F044 — merged ([PR 138](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/138)): both LIO refineries, original all-held/free/timed refine, CFG radius 250, one timed order at a time. Native acceptance remains open.
-   RT-F045 — merged ([PR 141](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/141)): original all-held/free/timed VEH 404 trades, CFG radius 250, one timed order at a time across refineries and posts. Native acceptance remains open.
-   RT-F047 — merged ([PR 150](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/150)): original VEH 407 services (Repair 5 for 10, Repair 10 for 20, Remove Armor for 100, 1.5 s each) plus Steve's NEW Full Repair, CFG radius 250. Native acceptance remains open.
-   RT-F048 — merged ([PR 149](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/149)): engine, thruster and power mods apply original UtilityItem fields (f[42] top speed, f[43] boost top speed, f[44] thrust, f[45] rotation, f[33] energy capacity, f[34] recharge). The per mille unit is RECONSTRUCTED; slots, stacking and HyperDrive systems remain open.
-   RT-F059 — merged ([PR 151](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/151)): Null Death Orb (VEH 401) and Null Kill Station (VEH 405) at LIO rows 19 and 23, with DeathOrbCannon (ITM 1014) and DeathRay (ITM 1037). Null Wreckage and drops remain open.
-   RT-F278/RT-F168 — merged ([PR 136](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/136)): station defense satellites, GunSat (VEH 410) with PirateStationCannon (ITM 1038) at the twelve team-owned LIO hide rows RT-F351 to RT-F362. Destruction drops remain with RT-F043 history above.
-   Selected-hull sprite — merged ([PR 123](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/123)): all twelve canonical vehicle IDs select their own atlas; legacy/unmapped hulls retain the geometric fallback. Original hull/pose parity remains open.
-   C1 — raw directory/member acceptance independently reproduced at `2a302a2` (89 archives / 1,262 members); [PR116](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/116) merged at `e2a5aa6`. No RT-F023/RT-F069 or original fidelity completion. [Evidence](docs/development-log/2026-11-03-c1-publication.md).

-   G2 — merged 2e76140 (loader fe879b1): 12 raw hull records and integrity guard; native ship choice/loadout/movement and field meaning remain open.
-   G3 — merged 7ed3648: 200 raw-preserving ITM records; feature-specific interpretations remain open.
-   G4 — merged 7ed3648 with G3: seven resource records/categories; gameplay rules remain open.
-   G5 — merged at `8135f3e` ([PR 106](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/106)): raw weapon/ammo and child-entry audit. [G5 evidence](docs/original-research/G5_WEAPON_VALUE_AUDIT.md) records the open native timing, collision, sentinel and revision questions. RT-F036/F037/F040 remain open.
-   G6 — merged at `df171c7` ([PR 111](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/111)): pinned LVL v6 and LIO v23 readers and emulator-derived tile queries. [G6 brief](docs/tasks/g6.md) records downstream use and open native checks. RT-F021/F022 remain open.
-   G7 — merged 3f2ae03: 30 VEH rows and 18 non-hull rows; RT-F055 clauses remain open.
-   M1 — merged b2ac2bf: generic persistence/transaction core; full original lifecycle binding and M2 acceptance remain open.
-   M2 — merged 7684b05: generic cargo/pickup engine slice; RT-F030/F042 remain open.
-   M3 — merged `1037592dc48991d61ccc8900374b1f371da58368` ([PR 60](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/60)): generic finite-deposit mining/equipment extraction and replay v2; original RT-F042, client/transport/persistence integration and master M2 original acceptance remain open.
-   M4 — merged 3e29142: generic trading engine slice; RT-F044/F045/F049 remain open.
-   M5 — merged ([PR 92](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/92)), November 1, 2026: repairs and original upgrade pricing, profile schema 2; RT-F047/F048/F049 remain open.
-   M6 — merged 759a66a: NEW provisional pirate state machine, not wired into WorldSimulation; RT-F060/F272/F306 remain open.
-   M9 — merged ([PR 94](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/94)), November 1, 2026: exit/relaunch integration suite together with the M7 kill-reward slice; engineering persistence acceptance only, RT-F051/F068 remain open.
-   M8 — merged ([PR 93](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/93)), November 1, 2026: Godot HUD, derived Trading Outpost, save/load and ship condition (schema 3); native UI parity and RT-F025/F026/F068 remain open.
-   C2 — merged 8f66688: rogue.cfg only; other arena CFGs were not pinned.
-   C3 — merged 952d29d: same-runtime replay digests; does not establish cross-runtime determinism.
-   C4 and C6 — merged ([PR 98](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/98)), November 2, 2026: Stopwatch tick benchmark in `tests/LoadTests`, and the headless `AuthoritativeSession` with a bounded input queue in `RogueTrader.Server` (no sockets); no multiplayer capacity or production authority claim.
-   C8 — merged ([PR 101](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/101)), November 2, 2026: NEW range, snapshot-acknowledgement and rate checks on submitted input plus a report-only motion audit in `RogueTrader.Server`; no transport.
-   M7 — merged in two slices: kills with M9 ([PR 94](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/94)), and mining, piles, refinery and the per-ship hold weight cap ([PR 102](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/102)), November 2, 2026; RT-F030/F042/F044 remain open.
-   C9 — merged ([PR 100](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/100)), November 2, 2026: NEW data-driven bounty/reputation rules, profile schema 5; nothing in the game raises conduct events yet, RT-F051 remains open.
-   C10 — merged ([PR 103](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/103)), November 2, 2026: NEW recoverable sector transfer model in `RogueTrader.Persistence/Transfers`; not wired into the game (one sector).
-   C5 — merged 403499f: NEW provisional wire format v1, round-trip/truncation/fuzz checks, no transport; original RT features untouched.

## Historical claim notes (not live claims)

The prior queue contained the following branch/PR notes. Its observation time was not recorded, so none is asserted current. Check `git ls-remote`, current branch logs and open PRs before selecting an item. Old names are preserved here only to prevent accidental claim loss:

-   `claim/c1-blo-reader` (C1); `claim/g6-level-reader` (G6); `claim/g8a-format-audit` (subscope of G8); `claim/g11-hull-reference-resolution` (unrowed G11, ambiguous).
-   `claim/c1-blo-reader` was released by its owner (Steve) on November 3, 2026: its only commits were two empty `CLAIM C1` markers from October 15, 2026, on top of main at `239188e`, with no implementation and no open PR. Its newest commit now starts `RELEASE`, so it no longer claims C1. Steve is handing C1 to Codex.
-   `claim/g2-original-hulls` and `claim/m1-persistence-core` conflicted with already-merged queue rows in that old snapshot; reconcile with current main.
-   `cloud/rt-f063-space-storm-audit`, `cloud/rt-f064-los-radar-fields`, `cloud/rt-f065-safe-zone-docking`, `cloud/rt-f068-progression-contract`, `cloud/rt-f076-plasma-cannon-item`, and `cloud/rt-f077-f080-micromissile-children` were listed as claims; inspect live status before touching any related ID.
-   `local/bbq-cooked-workflow` was listed as workflow tooling with no RT-ID.
-   Prior owner PR numbers #23 and #41–#46 were not mapped to branches. No current PR association is implied.

## D. Closed decisions (do not redo)

-   RT-F391 is closed as validated optional admin policy: PrizeItems.xml is an optional granted-moderator whitelist; no file or stub. See [2026-10-15 log](docs/development-log/2026-10-15-rt-f391.md).
-   Do not build a skill-shop location gate: the pinned server parses terrain SkillEnabled but never enforces it; adding a gate invents a rule.
-   RT-F388/F389/F390/F395/F396/F397 are complete narrow derived-emulator safeguards. They do not close broader original feature entries; see the feature catalog and their logs.

## Scope not yet queued

The prior index noted master §18 work for original asset appearance/behavior (RT-F023/RT-F025) without a dedicated row. This index does not invent or schedule a new task; reconcile it with the current master/catalog before assigning work. For asset-dependent tasks, Git LFS pointers are not source data: if originals cannot be hydrated, report checks SKIPPED and local verification required.
