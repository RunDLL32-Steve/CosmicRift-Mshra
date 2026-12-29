# RT-F050 derivation: spectator / team-change / class-change / death prune

Status: derivation only. RT-F050 stays unchecked. No gameplay code is added or
changed by this file, and no follow-on implementation may treat "unproven"
below as permission to guess. Pinned sources only:
`.tools/references/infantry-online-server` (emulator) and
`.tools/references/cosmic-rift-assets` (CFG/NWS/ITM). Local code is cited only
to say what it does *not* prove about the original.

## Raw pins (already verified, not re-derived here)

- `shared/RogueTrader.OriginalData/OriginalCfg.cs:122-129`:
  `OriginalClassChangePrune` requires `[Arena] DeleteWeaponsOnClassChange`,
  `DeathForceUtilityOff` and `TeamSwitchMinEnergy`, failing loudly when a key
  is missing.
- `tests/Unit/OriginalClassChangePruneTests.cs:18-21`: against the pinned
  `CFG/rogue.cfg`, the values/lines are `DeleteWeaponsOnClassChange=1` at
  line 72, `DeathForceUtilityOff=1` at line 75, `TeamSwitchMinEnergy=500000`
  at line 83.
- `CFG/rogue.cfg:72,75,83` (same three lines, read directly).

## The two flags: parsed, never used

- Emulator declarations and parsing only:
  `dotnetcore/Assets/Cfg/CfgInfo.Arena.cs:56` (`deleteWeaponsOnClassChange`),
  `:59` (`deathForceUtilityOff`), parsed at `:123` and `:126`.
- Grep of the whole pinned emulator tree (`infantry-online-server`, all
  `*.cs`) for `deleteWeaponsOnClassChange` / `deathForceUtilityOff` finds
  exactly those four lines. No other file reads either field.
- **Conclusion (required answer): unused/unproven.** No pinned emulator
  source shows either flag deleting a weapon, switching a utility off, or
  being consulted by any trigger below. Their names alone prove nothing.
  A follow-on implementation must not wire either flag to a behaviour
  without new evidence (e.g. native-client behaviour).

## Trigger 1: entering spectator mode

- Entry path: `ScriptArena.handlePlayerJoin(..., bSpec=true)` calls
  `from.spec()` at
  `dotnetcore/ZoneServer/Game/Arena/ScriptArena.cs:1021-1028`.
  `Player.spec(Team)` at
  `dotnetcore/ZoneServer/Game/Objects/Player.cs:1289-1322` sets
  `_bSpectator = true` at `:1312` and only then calls `team.addPlayer(this)`
  at `:1315`.
- `Team.addPlayer` runs a join event only when the player is not a spectator:
  `dotnetcore/ZoneServer/Game/Objects/Team.cs:218-225` (`if (!player.IsSpectator)`,
  then `manualJoinTeam` or `joinTeam`). Because `spec()` sets `_bSpectator`
  first, **entering spectator mode runs no `JoinTeam`/`ManualJoinTeam`
  event** in the pinned emulator. Therefore the `Hold1`/`Hold2` wipe
  (`CFG/rogue.cfg:2492-2493`, reached via `JoinTeam` at `:2506` and
  `ManualJoinTeam` at `:2511`) does **not** run on spectator entry.
- The only pinned statement that spectator entry loses cargo is prose, not
  code: `NWS/Rogue.nws:218` ("When you go to spec mode you will lose any
  unrefined minerals and any wreckage you are carrying") and `:220`
  ("...you will lose any unused nanobot packages (factories/sats)").
  No pinned emulator code implements, names, or orders that loss.
- Id mapping for the NWS list: **unproven**.
  - `ITM/Rogue_mp.itm:87` proves `Wreckage` is id `2008`. That matches the
    name in `Hold1` (`CFG/rogue.cfg:2492`), but no record ties the NWS
    wording to `Hold1`; do not equate the two lists.
  - `ITM/Rogue_mp.itm:68,70,166` prove the names `Tellerium` (2003),
    `Krandazite` (2005) and `Iron Ore` (2019) exist. No pinned record
    proves "unrefined minerals" means exactly these three (refined
    variants also exist, e.g. `ITM/Rogue_mp.itm:69,71,167`).
  - "Unused nanobot packages (factories/sats)": no item named
    "Nanobot Package" appears in `ITM/Rogue_mp.itm`. The only
    nanobot-named record found is `Nanobot Control System` (2023) at
    `ITM/Rogue_mp.itm:199`; the manufactories are ids 83-85 at
    `:196-198`. No pinned record says which of these, if any, is an
    "unused nanobot package", or what distinguishes "unused" from used.
- **What a follow-on may assume:** entry runs no join event (above).
  **May not assume:** any id set, quantity, order, or that the NWS loss
  happens at all in a reimplementation — that is the open question for
  card:156.

## Trigger 2: manual team change via `?team`

- Command: `dotnetcore/ZoneServer/Game/Commands/Chat/Commands.cs:1469-1556`
  (`team()`). Terrain gate at `:1476-1480` is skipped for spectators;
  energy gate at `:1483-1488` compares energy with
  `teamSwitchMinEnergy / 1000`; the manual-switch gate is at `:1492`.
- A non-spectator joining a public/password team calls
  `newteam.addPlayer(player, true)` at `:1535`, i.e. `manualJoinTeam`
  (`Team.cs:221-222`). `CFG/rogue.cfg:2511`:
  `ManualJoinTeam=eventHold1,eventJoinTeam`, and `eventJoinTeam` resolves
  to `JoinTeam` at
  `dotnetcore/ZoneServer/Logic/General/Assets.Events.cs:125-126`, whose
  value is `eventHold1,eventHold2,setenergy=10000,warp=0`
  (`CFG/rogue.cfg:2506`). So a manual join runs the `Hold1` then
  `Hold2` wipe, then `setenergy`, then `warp=0`.
- `Hold1`/`Hold2` name-to-id behaviour is pinned:
  `Assets.Events.cs:346-378` — `wipeinv` with a name looks the item up by
  name (`getItemByName`, `:373`), returns `false` when no item matches
  (`:374-375`), otherwise `removeAllItemFromInventory(true, id)` (`:378`).
  Against `ITM/Rogue_mp.itm`, the `Hold1` names resolve to Tellerium 2003
  (`:68`), Iron Ore 2019 (`:166`), Krandazite 2005 (`:70`), Wreckage 2008
  (`:87`); `null wreckage` matches no ITM record, so it is skipped by the
  lookup above. The `Hold2` names resolve to Trading Post 45 (`:169`),
  Micro Refinery 46 (`:170`), GunSat 47 (`:171`), BeamSat 48 (`:172`),
  Micro Repair Dock 49 (`:179`), Missile Manufactory 83 (`:196`),
  Munitions Manufactory 84 (`:197`), Defense Manufactory 85 (`:198`).
  This matches the local `TeamSwitch.JoinHoldItemIds`
  (`server/RogueTrader.Trading/TeamSwitch.cs:68`, 12 ids), but that local
  list is **not** evidence for spectator entry (see Trigger 1) — it is
  only the manual-join set.
- `DeleteWeaponsOnClassChange` and `DeathForceUtilityOff`: **unproven /
  not consulted** by `?team` (no use anywhere; see above). A team change
  is not shown to delete weapons or switch utilities off.
- Note: `eventHold1` appears twice in the manual-join chain (directly and
  via `JoinTeam`); `removeAllItemFromInventory` is idempotent, so the
  second run removes nothing new. Order beyond "Hold1 before Hold2" is
  unproven.

## Trigger 3: hull / class change

- Skill-driven class change goes through `setDefaultVehicle`:
  `dotnetcore/ZoneServer/Game/Objects/Player.cs:619` (and `:633` for the
  relative vehicle). `setDefaultVehicle` at `:442-475` runs only the
  `changeDefaultVehicle` event, and only when the vehicle id actually
  changed (`:473-474`).
- `CFG/rogue.cfg:2505`: `ChangeDefaultVehicle=` — empty. So the pinned
  path runs no wipe, no weapon deletion, and no utility change.
- `DeleteWeaponsOnClassChange`: **unused/unproven** (parsed only,
  `CfgInfo.Arena.cs:123`). A follow-on must not delete weapons on class
  change on the strength of the key name. This is the open question for
  card:157.

## Trigger 4: death

- Death respawn runs only the killed events:
  `dotnetcore/ZoneServer/Game/Arena/ScriptArena.cs:983-992`
  (`killedByEnemy` or `killedByTeam`).
- `CFG/rogue.cfg:2502-2503`: both are `reset,warp=0`. `reset` only sets
  warp/reset flags (`Assets.Events.cs:397-419`); no `wipeinv`, utility,
  or weapon action appears in either string.
- `DeathForceUtilityOff`: **unused/unproven** (parsed only,
  `CfgInfo.Arena.cs:126`). No pinned death path switches a utility off;
  `activeUtilities` is only initialised at
  `dotnetcore/ZoneServer/Game/Objects/Player.cs:278,322-325` and never
  touched by a death handler in the grep above.

## Refusal / no-op

- `?team` refusals return before `addPlayer`, so nothing changes:
  terrain (`Commands.cs:1476-1480`), energy (`:1483-1488`), spec team
  while not a spectator (`:1517-1528`), team full (`:1533-1540`),
  wrong password (`:1542-1555`).
- Same-team join is a no-op in the emulator:
  `Team.addPlayer` returns early at
  `dotnetcore/ZoneServer/Game/Objects/Team.cs:190-194` when the player
  is in-game and already on that team — so no join event re-runs.
  (The local mirror is `TeamSwitch.Evaluate` returning `Changes=false`
  at `server/RogueTrader.Trading/TeamSwitch.cs:82,86` and the early
  return at `:106`.)
- Caveat: `Player.spec(Team)`'s already-in-spec guard is commented out
  (`Player.cs:1291-1296`), so re-entering spec is **not** shown to be a
  no-op — it recreates the spectator vehicle and calls `addPlayer`
  again; whether the `Team.cs:190-194` guard then stops it depends on
  `_bIngame`, which is unproven for this path.
- Unspec is different from spec entry: `Player.unspec(Team)` calls
  `addPlayer` while `_bSpectator` is still true
  (`Player.cs:1363,1367`) and then explicitly runs `exitSpectatorMode`
  (`:1374`), which is `EventJoinTeam` (`CFG/rogue.cfg:2507`) — the full
  `JoinTeam` wipe chain. Exiting spectator mode therefore wipes via the
  exit event, while entering it does not.

## Unverified / do not assume

- Any use of `DeleteWeaponsOnClassChange` or `DeathForceUtilityOff`
  (emulator parse-only; native client untested).
- The NWS 218/220 spectator loss list: ids, "unused" definition, order,
  and implementing code — all unproven.
- Event order beyond the chains quoted, score/cash/inventory handling
  outside the quoted events, and native verification.
- RT-F050 stays unchecked until card:156 (spectator cargo) and card:157
  (class-change) are implemented and verified against evidence.
