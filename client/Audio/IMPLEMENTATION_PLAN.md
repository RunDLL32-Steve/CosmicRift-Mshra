# Client audio implementation plan

Reviewed December 25, 2026. Master: [§16 effects](../../ROGUE_TRADER_2_PLAN.md#16-graphical-direction), [M6 audio](../../ROGUE_TRADER_2_PLAN.md#milestone-6--release-preparation); original fidelity RT-F024/F069 in the [catalog](../../docs/original-research/FEATURE_CATALOG.md). Reconcile with the [client plan](../IMPLEMENTATION_PLAN.md).

## Purpose and current status

**First slice playable.** The game plays 29 original sounds once `scripts/original-assets/stage_sounds.py` has staged them into the git-ignored `client/OriginalContent/sounds/`; without them it is silent. [original-sounds.md](plan.d/original-sounds.md) lists the rules, evidence classes and open questions.

-   `OriginalSounds.cs` reads and validates `sounds.json` and the WAV members.
-   `FlightSounds.cs` plays what the world reported in its last tick (`WorldSimulation.ShotEvents`), the pilot's engine, destroyed ships and the sound areas of the map. It only reads the world.
-   `SoundVolume.cs` keeps the volume in `user://sound.cfg`; the slider is in the pause menu.

## Active outstanding work

-   [ ] **Investigating — RT-F024/F069:** original timing, mixing, distance and panning, and the exact thrust, rotation and ambient triggers, compared with the native client. The member each record names is resolved.
-   [ ] **Not started — sounds without a record or a trigger here:** prize pickup, alarm, warp and interface sounds. Do not create replacement audio for parity.
-   [ ] **Not started — focused original playback acceptance:** listen to both clients side by side with the owner present.

No audio feature is complete here: no parity box is ticked until the native comparison.
