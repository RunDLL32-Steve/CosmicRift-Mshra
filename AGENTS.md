# Rogue Trader 2.0 development rules

The target is an exact reproduction of the original Cosmic Rift Rogue Trader. `ROGUE_TRADER_2_PLAN.md` is the master specification and the authority on status. Read `PROJECT_START.md` and the complete master before changing scope; for a scoped task, read the sections and catalog rows it names, its brief from [TASK_QUEUE.md](TASK_QUEUE.md), and [CONTINUATION.md](CONTINUATION.md). [docs/README.md](docs/README.md) is the map of the documentation.

## Read before special work

| Before you                                                                                                  | Read                                                                                   |
| ----------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------- |
| spawn an agent, or choose a model or effort                                                                 | [docs/agents/delegation.md](docs/agents/delegation.md)                                 |
| open, hand over, review, rework or merge a pull request, answer a comment on one, or run as a cloud routine | [docs/agents/reviews-and-cloud-routines.md](docs/agents/reviews-and-cloud-routines.md) |
| mark your pull request ready, or build a sprint branch                                                      | [docs/agents/sprint-integration.md](docs/agents/sprint-integration.md)                 |

Those files are as binding as this one.

## Original content and evidence

-   The archived names, pixels, map and values of `fowlmouth/cosmic-rift-assets` at the pinned ASSET_MANIFEST commit are authoritative and take precedence over provisional proposals. Never alter original source files, names or values. Store derived output separately and run `scripts/verify-reference-assets.ps1`.
-   Never fabricate evidence. Interpret version, scaling and evaluator semantics with evidence, preserve raw fields, and keep unexplained behavior visible as unfinished work. Escalate uncertainty; never silently simplify original behavior. Mark every invented number NEW/provisional. Record historical classifications and source access in `docs/original-research/MECHANICS.md`.
-   Prefer canonical originals where decoded, and keep remaining placeholders explicitly provisional.
-   Inspect licenses before reusing external code or data. A public repository is evidence of availability, not permission to redistribute.

## Code

-   Separate pure C# simulation and data definitions from Godot rendering, input and UI. Networking, persistence and AI are separate modules. The server is authoritative.
-   Simulation runs at a fixed 60 Hz with explicit world units. Rendering-node state is never authoritative gameplay state. Definitions are external JSON.
-   Keep changes small, modules simple and a compilable, runnable vertical slice. Test critical movement and combat behavior.
-   Complete a milestone's mandatory acceptance before starting the next. Do not introduce unrelated features, or multiplayer infrastructure before the flight/combat prototype passes acceptance. Evaluate InfantryOnline server/native-client compatibility before extending the Godot testbed into a production engine choice.
-   Use the pinned toolchain in `toolchain.lock.json` and `global.json`. Portable dependencies, caches and build artifacts stay ignored in `.tools/` and `artifacts/`.
-   Produce a reproducible Windows artifact at milestone boundaries. A successful source build does not prove that the exported client launches.

Useful commands (PowerShell, repository root): `./scripts/bootstrap.ps1`, `./scripts/verify.ps1`, `./scripts/run-client.ps1`, `./scripts/export-windows.ps1`.

## Test selection and marking off work

-   **Run only the checks that apply to what changed.** Do not run login/native-delivery checks for a weapon change or flight tests for a shop fix. Map the change to its checks:
    -   `shared/`, `server/RogueTrader.*`, `tests/Unit` -> `dotnet test tests/Unit` only (plus the Godot smoke in `verify.ps1` only if `client/` or the simulation/physics shared with the client changed).
    -   `client/` -> `scripts/verify.ps1` (build, unit tests, Godot import and smoke).
    -   `scripts/compatibility/patches/shop-*`, null-script capacity, radar routing, `RuntimeChecks/` -> `prepare-derived-source.ps1` then `run-runtime-checks.ps1 -Build`.
    -   `patches/packet-length.ps1`, `NativeDeliveryChecks/`, asset packet code -> `run-native-delivery-checks.ps1 -Mode fixed`.
    -   `scripts/compatibility/*native-start*` -> `python scripts/compatibility/test-native-start.py`.
    -   Markdown only -> `python scripts/check-trackers.py` and nothing else.
        Run the full set only for a cross-cutting change (shared build props, solution layout, the derived-source pipeline itself) or before a release. Report which checks were skipped and why.
-   **Mark off finished work in the same branch that finishes it**, so nobody repeats it: tick the item in `docs/original-research/FEATURE_MASTER_CHECKLIST.md` and `ROGUE_TRADER_2_PLAN.md` section 18, set the catalog row, write the folder plan entry and update `CONTINUATION.md` "Next", and move every status count together. Only tick with verified acceptance evidence; leave anything unverified open and say so. `python scripts/check-trackers.py` must print `TRACKERS_CONSISTENT` before a branch is reviewed or merged, and the reviewer re-runs it.
-   **One file per item, never a shared append point.** A branch's per-item status entry for a folder goes in its own new file, `<folder>/plan.d/<lowercase RT-ID or queue id>.md`, not as a line appended to the folder's `IMPLEMENTATION_PLAN.md`. Many branches are in flight at once, and every end-of-file append collides at merge time. Edit `IMPLEMENTATION_PLAN.md` itself only to change its stable sections. When an item's work changes later, update its own plan.d file. The same rule applies to any other list that many branches would extend: add a new file or edit the item's own row in place, never append to a shared tail. Branches opened before this rule that appended a line to a folder plan resolve the resulting conflict by merging `origin/main` and moving their line into their plan.d file.
-   Judge compatibility-wrapper results by their exit code; since the PS 5.1 handle fix a blank or non-zero exit is a real failure. The JSON report (`Accepted`) remains the evidence of record.
-   Run simulations only when a completed gameplay feature needs that verification, never repeatedly during research or documentation changes. Use focused parser, byte-integrity, image and build checks for data and rendering work.
-   Catalog every newly discovered original feature with a stable ID and an unchecked box in the master and the relevant subplan. Discovery, source availability, a parser or a provisional implementation does not complete a feature. Never imply complete original parity from a narrower milestone.
-   Maintain `README.md`, `CHANGELOG.md`, `docs/development-log/PROGRESS.md` and the dated log. Reconcile subplans with the master: link the exact milestone or section, attach evidence, and leave blocked or deferred work unchecked.

## Branches, pull requests and merging

-   One scoped branch and worktree per issue, feature or fix. Inspect the existing checkout first and preserve unrelated uncommitted work. Avoid concurrent builds against the same outputs.
-   **The author never reviews or merges its own work, in any agent.** A newly started review agent reviews the diff, intent, tests and conflicts, re-runs the relevant checks, and merges only what it approved and understood.
-   Push only feature branches (including `sprint/*`), and only where the user has authorized it. Never push main directly. The only way cloud work reaches main is the merge gate in the review rules. Who may push `sprint/*` is in the sprint rules.
-   Every agent comment on a pull request starts with `[agent]`. A comment without it is the owner's and gets an answer.
-   Diagnostic or work-in-progress branches merge only as clearly labelled tooling and never mark a feature complete.
-   A completion claim is not acceptance. Whoever coordinates inspects the actual diff and evidence.
-   At a usage or checkpoint stop, commit owned work on its branch first, then record the commit, verified results, incomplete reviews and the exact resume point. Such a commit never implies completed verification.
-   No desktop or GUI interaction without the user present.

## Status

Milestones 0 and 1 have engineering acceptance. Current work is the exact-reproduction fidelity gate, and incremental Milestone 2 work once its dependencies are validated.

Current catalog/master: **397 feature entries, 22 scoped completions, 375 open**. Original viewer/export and scoped parser/package/runtime safeguards have dated acceptance. Generic cargo, persistence/transactions, trading, replay, codec and provisional AI now exist in source; they do not establish a complete original gameplay loop. Native playable entry, actual native delivery, production engine choice and original progression remain unverified.
