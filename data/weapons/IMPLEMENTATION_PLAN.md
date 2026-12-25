# Weapons fixture implementation plan

Authority: [master §18 M0/M1 engineering and M2](../../ROGUE_TRADER_2_PLAN.md), [data plan](../IMPLEMENTATION_PLAN.md) and [canonical weapons plan](../original/weapons/IMPLEMENTATION_PLAN.md). Reconciled October 13, 2026.

## Purpose and accomplished

One NEW plasma engineering fixture in `plasma_cannon.json`. The Godot build stages it into `client/GameData/weapons/`. Its lowercase display name and numeric tuning are distinct from the original Plasma Cannon item. Its tuning is **NEW/provisional** except `cooldownSeconds`, which since G10 (November 3, 2026) is the original Plasma Cannon's fireDelay 25 × 10 ms = 0.25 s (RECONSTRUCTED emulator reading). The fixture is complete for the accepted engineering prototype; no code/data changes were made in this documentation pass.

Evidence: M0/M1 firing/collision/energy/cooldown/attribution acceptance in the historical unit/source/export checks; current JSON matches the [balance ledger](../../docs/balance/PROVISIONAL_VALUES.md).

## Original weapons (updated December 25, 2026)

The `original_*.json` files are derived by `OriginalWeaponBuilder` from `ITM/Rogue_mp.itm`: the starting cannons, the guns and energy bombs, the beams (HEL Cannon, Laser Cannon, Particle Beam), the missile launchers, the dual guns, Rocket Pods, the X-Laser, the Reflex Bomb, the disabling weapons, the Wake Caster and the Bio Orbitor. A file's `shots` list holds what one pull fires, and `fragments` what a shot bursts into. Regenerate with `RT_WRITE_DERIVED_SHIPS=1` and the `OriginalShipTests`, never hand-edit. Each file lists its reconstructed and NEW readings in `newValues`; the rules are in [weapon-store.md](../../server/RogueTrader.Trading/plan.d/weapon-store.md), [weapon-ammunition.md](../../server/RogueTrader.Trading/plan.d/weapon-ammunition.md), [beam-weapons.md](../../server/RogueTrader.Trading/plan.d/beam-weapons.md), [missiles.md](../../server/RogueTrader.Trading/plan.d/missiles.md) and [defensive-weapons.md](../../server/RogueTrader.Trading/plan.d/defensive-weapons.md). Native acceptance is open.

## Next and parity boundary

-   [ ] **Deferred replacement until validated original route:** Preserve this accepted fixture while native compatibility is evaluated; validate original weapon/child/ammo chains through the canonical queue.

No new tuning is needed for the plasma engineering fixture. It is not canonical original content and does not complete any original per-record gameplay feature. The unchanged originals, source identities, current stage and feature-specific next steps belong in the canonical plan above; completed acceptance belongs in [CHANGELOG.md](../../CHANGELOG.md) and the master audit.
