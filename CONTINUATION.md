# Current continuation — October 17, 2026

Read [PROJECT_START.md](PROJECT_START.md), [AGENTS.md](AGENTS.md), the complete [master](ROGUE_TRADER_2_PLAN.md), and the selected task's folder plan. **397 feature entries, 49 scoped completions, 348 open.** The source/documentation audit baseline is `d14df02` from `origin/main`; later remote changes require reconciliation.

## Current implementation

-   The Godot client still runs the provisional flight/combat range and the original-content inspector. It references GameData and Simulation; it does not connect the trading, persistence, protocol or AI modules into a Rogue Trader loop.
-   `shared/RogueTrader.OriginalData` contains raw RPG/VEH/ITM/CFG readers and LIO reference views, typed reference views and canonical guards. Later audits/oracles expand field/reference coverage. Data availability does not complete native runtime behavior.
-   `server/RogueTrader.Simulation` includes generic cargo pickup, optional finite-deposit mining extraction and replay recording/hash comparison (format v2; v1 is explicitly rejected because input/hash semantics changed). Cargo masses/capacities and pickup rules are not accepted original semantics.
-   `server/RogueTrader.Persistence` contains profile repositories and the transaction core; original-ID content validation is also present. `server/RogueTrader.Trading` supplies generic proximity and buy/sell orchestration. No client exit-and-return progression is accepted.
-   `shared/RogueTrader.Protocol` contains a binary message codec; there is no production transport/authentication session. `server/RogueTrader.AI` contains a NEW/provisional pirate controller; original pirates and world/client integration remain open.
-   The derived compatibility pipeline includes scoped sell, buy, store-location, null-script capacity, radar-config and packet-length fixes. RT-F388/389/390/391/395/396/397 have their narrow recorded acceptance; they do not establish a playable native session or production shutdown safety.

## Recorded acceptance and limits

M0/M1's 41-unit-test source/export/input/world acceptance is historical, as are the October 13 original inspector/export checks (12 hulls, 231 sprites, exact 1999×1998 overview). See [progress and evidence](docs/development-log/PROGRESS.md), [CHANGELOG](CHANGELOG.md) and dated logs. No gameplay checks were rerun for the October 17 documentation audit.

The October 13 parser/package/arena/host work records 200 items, 30 vehicles, 12 hull links, 81 LIO records, 25 initialized computers and 100 drops. The separate host-ready observation of 26 initial vehicles is a different measurement. Native Welcome was observed; Start/arena entry was not confirmed. Old test processes/private keys were cleaned up at that checkpoint; this is not a claim about every process currently running.

RT-F397 merged previously; its historical evidence covers 46 canonical packets and 60 inert queue fixtures. RT-F396's dated buy slice records 50 total checks; current RuntimeChecks source has 15 `Buy.*` checks and the later fixed report records 61 total checks. Totals from different revisions are not interchangeable. Wrappers now check the cached process handle/exit code: blank or non-zero exit is failure, even if a report exists.

Ignored local artifacts may be absent in another checkout. Historical test totals describe the dated run, not the current suite size. Original data/runtime oracle skips must be disclosed, and source inspection cannot substitute for native reception, launch or gameplay acceptance.

## Testbed loop update — November 1, 2026

M5 ([PR 92](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/92)) and M8 ([PR 93](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/93)) merged: the Godot client now saves a local profile, shows credits/cargo/upgrades, docks at a derived Trading Outpost and restores the ship on relaunch. The M7 kill-reward slice and the M9 exit/relaunch acceptance suite merged in [PR 94](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/94). The statements above about the client not connecting trading/persistence predate these merges.

Queue M7 mining slice merged in [PR 96](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/96): original LIO mineral spawns in the practice sector, per-pickup idempotent grants and the VEH 400 refinery (profile schema 4).

## Server groundwork update — November 2, 2026

Queues C6 (headless authoritative session with a bounded input queue, no sockets) and C4 (Stopwatch tick benchmark) merged in [PR 98](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/98); C9 (bounty and reputation rules) merged in [PR 100](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/100). C7 scoped library acceptance is verified; [PR 117](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/117) merged. The completion unit run passed 1,063 cases, zero failed, five key skips (1,068 total), including all three new two-way wire-codec/C6 schedule cases (`artifacts/test-results/c7-completion-unit.trx`). Production code is unchanged from `c5f6ea2`. The earlier full wrapper passed 1,060 unit cases with five skips, six integration cases and Godot import/smoke (three input, 11 station, six flight checks); it was not rerun for the test/documentation-only completion change. Independent acceptance verdict: [completion audit](docs/development-log/2026-11-02-c7-completion-audit.md). Production transport/renderer integration and master M3 acceptance remain open.

## Weapons and structures update — December 25, 2026

The testbed now sells original guns, energy bombs, beam weapons, missile launchers, ammunition, the Plasma, Moltor and Bio Mines, and structure kits at the home stores. Merged to `main`: guns and bombs ([PR 152](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/152)), ammunition guns (PR 153), mines (PR 139, PR 156), the first ship choice (PR 157), and player-built outposts, satellites and the Defense Manufactory (PR 158), and beam weapons, the missile slot and the Missile Manufactory ([PR 159](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/159)). Also merged ([PR 162](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/162)): dual guns, launchers that fire several missiles or split, Rocket Pods, the X-Laser, bouncing and disabling weapons, and the Disruptor and Shard Mines. Also merged ([PR 163](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/163)): the Wake Caster and the Bio Orbitor in a defensive slot fired with V ([defensive-weapons.md](server/RogueTrader.Trading/plan.d/defensive-weapons.md)). Also merged ([PR 164](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/164)): the original [sounds](client/Audio/plan.d/original-sounds.md) and the original [shot, trail and explosion art](client/Scripts/plan.d/original-shot-art.md). Also merged: the [original colours](scripts/original-assets/plan.d/rt-f074.md) of the stations, walls and gas clouds ([PR 165](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/165)). The merged weapons' rules: [dual guns](server/RogueTrader.Trading/plan.d/dual-guns.md), [volley launchers](server/RogueTrader.Trading/plan.d/volley-launchers.md), [Rocket Pods and clips](server/RogueTrader.Trading/plan.d/rocket-pods.md), [X-Laser](server/RogueTrader.Trading/plan.d/x-laser.md), [bounces](server/RogueTrader.Trading/plan.d/bounces.md), [disabling weapons](server/RogueTrader.Trading/plan.d/disabling-weapons.md), [shrapnel](server/RogueTrader.Trading/plan.d/shrapnel.md), [splitting missiles](server/RogueTrader.Trading/plan.d/splitting-missiles.md), [Moltor Shower Launcher](server/RogueTrader.Trading/plan.d/moltor-shower-launcher.md) and [mines](server/RogueTrader.Simulation/plan.d/disruptor-and-shard-mines.md). Replay recordings are at format version 7; versions 2 to 6 still read. Details and open questions: [weapon-store.md](server/RogueTrader.Trading/plan.d/weapon-store.md), [beam-weapons.md](server/RogueTrader.Trading/plan.d/beam-weapons.md), [missiles.md](server/RogueTrader.Trading/plan.d/missiles.md), [rt-f055.md](server/RogueTrader.Simulation/plan.d/rt-f055.md) and the [branch log](docs/development-log/cloud/claude-project-thread-uu9ey3.md). Native comparison is open and 397/22/375 is unchanged. The October statements above about the client and replay format v2 predate this work.

## C1 local checkpoint — November 2, 2026

C1 raw BLO directory/member reader has **scoped raw-reader acceptance verified and merged**. All 89 pinned archives / 1,262 members were actually checked; the full unit run passed 1,043, failed zero and skipped five unrelated key supplementals. Decoder 10/10, staging 4/4 and foundational integrity 46/46 passed. The [contract](docs/original-research/C1_BLO_READER_CONTRACT.md) and [dated log](docs/development-log/2026-11-02-c1-blo-reader.md) define the evidence and boundaries. No extraction, pixels, reference resolution, native/gameplay verification or feature completion follows; 397/22/375 unchanged. PR 116 merged November 3, 2026.

## Next

RT-F365–RT-F367 are pinned (card 214): LIO/Rogue.lio rows 79–81 (Global Iron SpawnC, Solar Mold Spawn, MoldSporeSpawn) field-by-field, raw and shipped (LIO minus 48, delays x6) in `tests/Unit/RtF365F367PinTests.cs`; no production code changed. RT-F062 prizes/explosions stay open.

RT-F359–RT-F364 are pinned (card 213): LIO/Rogue.lio rows 73–78 (CassandraDefSatC, YankeeDefStatA/B/C, Global Iron SpawnA/B) per-row, raw and shipped. No production code changed; operational interpretation stays pending. Registry is now 397/49/348.

RT-F329–RT-F334 are pinned (card 207): LIO/Rogue.lio type 7 Sound rows 43–48 decoded by `OriginalLioSound` (f[10]..f[28] emulator labels only, f[29] preserved raw as `TrailingField` with no assigned meaning, box not a docking boundary). The `data/original/sectors/IMPLEMENTATION_PLAN.md` rows could not be ticked (protected `data/original/`). Other type-7 rows stay open.

RT-F293–RT-F296 are pinned (card 198): LIO/Rogue.lio warp rows 7–10 (Northern CrossA/B/C, HyperBuoyWarp) with derived centres LIO minus 48, and group 0 / group 10 resolver and recall behaviour. No production code changed; RT-F054 Hyper Beacon/buoy lifecycle stays open and the `data/original/sectors/IMPLEMENTATION_PLAN.md` rows could not be ticked (protected `data/original/`).

The original zone can be entered locally with [start-local-original.ps1](scripts/compatibility/plan.d/local-original-zone.md), using the modern FreeInfantry 1.59 client with no public server. Use it to look up original behaviour as RECONSTRUCTED evidence. RT-F380/F384/F387/F393 stay open; desktop use still needs the owner present.

RT-F287–RT-F291 typed data pin landed: `OriginalParallax` reads the five LIO/Rogue.lio type 9 rows with raw f[10]..f[20] preserved and uninterpreted (see `shared/RogueTrader.OriginalData/plan.d/rt-f287-f291.md`); rendering, sprite resolution and parallax motion (RT-F066) stay open. Registry is now 397/40/357.

Selected-hull sprite correction merged as [PR 123](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/123). All twelve canonical vehicle IDs now select their own atlas, and legacy/unmapped hulls retain the geometric fallback. Evidence: [dated evidence](docs/development-log/2026-11-04-selected-hull-sprite.md) and [client item plan](client/plan.d/selected-hull-sprite.md); do not count this binding fix as original hull/pose parity or change 397/22/375.

C7 [PR 117](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/117) is merged; scoped library acceptance is verified. Live integration and master M3 remain open. C1 is merged in [PR 116](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/116); do not reclaim its raw reader or close RT-F023/RT-F069 from raw byte access.

G9 is CLAIMED / in progress on `claim/g9-dependency-checkpoint`; the [ledger](scripts/original-assets/plan.d/g9.md) indexes accepted dated evidence and remaining scope. Current [initialized reset-input observation](docs/development-log/2026-10-19-g9-reset-input-observation.md) captures the selected standalone initialized object before newArena; use the [branch log](docs/development-log/cloud/claim-g9-dependency-checkpoint.md) and its current PR for live workflow status. PR85 conditional lifecycle source and PR76 selected catalog are accepted dated history. Follow that live workflow record before selecting remaining G9 work from the ledger; preserve earlier accepted results; native consumers/gameplay/full closure and original feature boxes stay open,397/22/375/raw609/eight unchanged. No claim release or M5 work follows.

G10 F7/K3 local strafe is in review as [PR 124](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/124), reworked on December 31, 2026 on current main: all twelve original hulls strafe in open space, docks and trade zones, Q/E are NEW rebindable defaults, and replay version 8 stores the axis. See the [dated evidence](docs/development-log/2026-11-04-g10-f7-strafing.md) and [design](docs/architecture/G10_F7_STRAFING.md). Network input and native comparison remain open, and so do RT-F026/027/028.

Queue M3 generic mining merged in [PR 60](https://github.com/RunDLL32-Steve/CosmicRift-Mshra/pull/60) at `1037592dc48991d61ccc8900374b1f371da58368` after independent exact-head review and successful Windows CI; see [local evidence](docs/development-log/2026-10-18-m3-mining.md). The generic slice is completed queue history; do not reclaim it. Original RT-F042 remains open. Next integration remains M8 client input/HUD and the original equipment/spawn/evaluator bindings after their dependencies are validated. Mining intent is not carried by the current Protocol codec; transport integration remains outside M3.

Select an unclaimed item from [TASK_QUEUE.md](TASK_QUEUE.md), then read its separate brief under [docs/tasks](docs/tasks/README.md). Check live PR/branch claims before implementation. Generic queue work items already present in source are history, with their original-parity gaps retained.

G5's raw weapon, ammo and child-entry audit is merged. Use its [evidence and remaining native questions](docs/tasks/g5.md) before proposing work on RT-F036/F037/F040.

The G6 data reader is merged and supplies the full-size Godot map. The [G6 brief](docs/tasks/g6.md) distinguishes that completed dependency from remaining native delivery, coordinate, collision and display checks.

The remaining fidelity gates include native Start/profile/entry and engine choice (RT-F380/F384), actual delivery/offline patch readiness (RT-F387/F393), unresolved original reference semantics (RT-F377–379/F386/F069), and original gameplay/persistence acceptance. Use the task briefs and [feature catalog](docs/original-research/FEATURE_CATALOG.md) for exact scope; all unfinished feature boxes stay open.

Do not repeat merged hull-loader, persistence-core, cargo, mining, trading, replay, codec or provisional-AI work. Extend only after its dependencies and original semantics are validated. Preserve canonical data, distinguish generic tests from original behavior and keep later expansion deferred.

## Handoff and review

The [documentation index](docs/README.md) is the navigation entry. [Archived handoffs](docs/archive/README.md) are dated snapshots. The [October 17 audit](docs/audits/2026-10-17-documentation-audit.md) records coverage, source evidence, mechanical checks and the review outcome. Queue M3 adds a generic engine slice with local verification recorded separately; it does not mark original gameplay acceptance.
