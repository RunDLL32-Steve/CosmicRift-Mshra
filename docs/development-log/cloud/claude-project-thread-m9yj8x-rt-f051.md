Review status: review-pending

# claude/project-thread-m9yj8x-rt-f051

-   RT-ID: RT-F051 (bounty/cash/points variants), slice. Base: main 22f0cd4. Box stays OPEN.

## Done

-   `server/RogueTrader.Trading/PilotKillRewards.cs`: pure calculator with the emulator's formula, share and bounty rules (Rewards.cs 160-372), values read from the pinned rogue.cfg.
-   Pilot bounty on the existing profile `Bounty` (no schema change): starts at [Bounty] Start, cap 30000, reset on `ShipDestroyed`, paid with the cash in one `GrantReward` (`BountyDelta`), id `pilotkill-...`.
-   `StationProfileSession.GrantPilotKillPayoutAsync`, `PilotBounty`.
-   Practice targets keep the flat 75 (NEW; the pinned cfg has no [Bot] block).

## Not done

-   Pilot-versus-pilot kills do not exist in WorldSimulation (one player ship, practice targets), so nothing calls `Resolve` yet; no client change, no HUD.
-   Points and experience have no stats; computed, not stored.

## Files

-   server/RogueTrader.Trading/PilotKillRewards.cs, StationProfileSession.cs, TeamRoster.cs
-   server/RogueTrader.Persistence/GrantRewardRequest.cs, PersistenceOptions.cs, TransactionProcessor.cs
-   tests/Unit/Trading/PilotKillRewardsTests.cs
-   data/rewards/plan.d/rt-f051.md, data/rewards/IMPLEMENTATION_PLAN.md, docs/original-research/MECHANICS.md, CHANGELOG.md
