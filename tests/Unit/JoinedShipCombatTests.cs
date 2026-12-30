using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

// Blind-tester tests for PR 215 (card 234), committed here so the H
// verification sees a clean tree. Names match the blind run's FQNs.
public sealed partial class CombatTests
{
    private static WorldSimulation JoinedWorld(WeaponDefinition? weapon = null, ShipDefinition? ship = null,
        SectorDefinition? sector = null, SectorMap? map = null) =>
        new(TestWorld.Catalog(ship: ship ?? new ShipDefinition
        {
            Reactor = new ShipReactor { EnergyRegenerationPerSecond = 0 }
        }, weapon: weapon, sector: sector), map: map);

    private static void JoinedTick(WorldSimulation world, params bool[] fire)
    {
        var inputs = new ShipInput[world.JoinedShips.Count];
        for (var i = 0; i < inputs.Length; i++) inputs[i] = new ShipInput(0, 0, i < fire.Length && fire[i]);
        world.TickJoined(inputs);
    }

    private static long FireFirstThenTickUntil(WorldSimulation world, Func<bool> done, int maxTicks = 30)
    {
        for (var tick = 0; tick < maxTicks; tick++)
        {
            if (tick == 0)
                world.TickJoined(world.JoinedShips.Select((_, i) => new ShipInput(0, 0, i == 0)).ToArray());
            else
                world.TickJoined(world.JoinedShips.Select(_ => default(ShipInput)).ToArray());
            if (done()) return world.TickNumber;
        }
        throw new InvalidOperationException("Condition not reached within maxTicks.");
    }

    private static (WorldSimulation World, ShipState Shooter, ShipState Target, long KillTick) LethalKill(
        SectorMap? map = null, SectorDefinition? sector = null)
    {
        var world = JoinedWorld(sector: sector, map: map);
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        var target = world.AddJoinedShip("target", new Vector2(60, 0), 0);
        shooter.Weapon = new WeaponDefinition { Damage = 100, ShieldDrain = null };
        target.Definition = target.Definition with { Defense = target.Definition.Defense with { MaximumShield = 0 } };
        target.Shield = 0;
        var killTick = FireFirstThenTickUntil(world, () => world.CombatEvents.Any(e => e.Kind == CombatEventKind.Kill));
        return (world, shooter, target, killTick);
    }

    [Fact]
    public void JoinedShipHitAppliesShieldAbsorbAndRecordsHitEvent()
    {
        var world = JoinedWorld();
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        var target = world.AddJoinedShip("target", new Vector2(60, 0), 0);
        var hitTick = FireFirstThenTickUntil(world, () => world.CombatEvents.Count > 0);
        Assert.Equal(22f, target.Shield);
        Assert.Equal(100f, target.Hull);
        var ev = Assert.Single(world.CombatEvents);
        Assert.Equal(CombatEventKind.Hit, ev.Kind);
        Assert.Equal(shooter.Id, ev.ShooterShipId);
        Assert.Equal(target.Id, ev.TargetShipId);
        Assert.Equal(world.Catalog.Weapon.Id, ev.WeaponId);
        Assert.Null(ev.DamageType);
        Assert.Equal(hitTick, ev.Tick);
        Assert.Equal(28f, ev.Damage);
        Assert.Equal(94f, shooter.Energy);
    }

    [Fact]
    public void JoinedShipHitWithShieldDrainSpillsNoHullWhileShieldRemains()
    {
        var world = JoinedWorld(weapon: new WeaponDefinition { ShieldDrain = 40, Damage = 28 });
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        var target = world.AddJoinedShip("target", new Vector2(60, 0), 0);
        FireFirstThenTickUntil(world, () => world.CombatEvents.Count > 0);
        Assert.Equal(10f, target.Shield);
        Assert.Equal(100f, target.Hull);
        var ev = Assert.Single(world.CombatEvents);
        Assert.Equal(CombatEventKind.Hit, ev.Kind);
        Assert.Equal(shooter.Id, ev.ShooterShipId);
        Assert.Equal(target.Id, ev.TargetShipId);
    }

    [Fact]
    public void JoinedShipHitWithShieldDrainAboveShieldSpillsToHull()
    {
        var world = JoinedWorld(weapon: new WeaponDefinition { ShieldDrain = 60, Damage = 28 });
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        var target = world.AddJoinedShip("target", new Vector2(60, 0), 0);
        FireFirstThenTickUntil(world, () => world.CombatEvents.Count > 0);
        Assert.Equal(0f, target.Shield);
        Assert.Equal(72f, target.Hull);
        var ev = Assert.Single(world.CombatEvents);
        Assert.Equal(CombatEventKind.Hit, ev.Kind);
        Assert.Equal(target.Id, ev.TargetShipId);
    }

    [Fact]
    public void JoinedShipCannotDamageItself()
    {
        var world = JoinedWorld();
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        JoinedTick(world, true);
        for (var i = 0; i < 200; i++) JoinedTick(world, false);
        Assert.Equal(100f, shooter.Hull);
        Assert.Equal(50f, shooter.Shield);
        Assert.Equal(94f, shooter.Energy);
        Assert.Equal(1, world.ShotsFired);
        Assert.Empty(world.CombatEvents);
    }

    [Fact]
    public void JoinedShipFireRefusedWhenEnergyInsufficient()
    {
        var world = JoinedWorld(ship: new ShipDefinition
        {
            Reactor = new ShipReactor { MaximumEnergy = 18, EnergyRegenerationPerSecond = 0 }
        });
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        for (var i = 0; i < 120; i++)
        {
            JoinedTick(world, true);
            Assert.True(shooter.Energy >= 0, $"Energy went negative at tick {world.TickNumber}.");
        }
        Assert.Equal(3, world.ShotsFired);
        Assert.Equal(0f, shooter.Energy);
    }

    [Fact]
    public void JoinedShipFireRefusedDuringCooldown()
    {
        var world = JoinedWorld();
        world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        JoinedTick(world, true); // tick 1
        JoinedTick(world, true); // tick 2: inside 12-tick cooldown
        Assert.Equal(1, world.ShotsFired);
        for (var tick = 3; tick <= 12; tick++) JoinedTick(world, true);
        Assert.Equal(12, world.TickNumber);
        Assert.Equal(1, world.ShotsFired);
        JoinedTick(world, true); // tick 13
        Assert.Equal(2, world.ShotsFired);
    }

    private static SectorMap SafeZoneMap()
    {
        var rules = Enumerable.Repeat(TerrainRule.Open, SectorMap.TerrainCount).ToArray();
        rules[9] = new TerrainRule(Safety: true, DeleteLiveWeapons: false, EnergyRate: 0);
        var tiles = new byte[40 * 40];
        for (var y = 0; y < 40; y++)
            for (var x = 0; x < 40; x++)
                tiles[y * 40 + x] = (byte)(x < 10 ? 9 : 0);
        return new SectorMap(40, 40, tiles, [720, .. Enumerable.Repeat(120, 15)], terrainRules: rules);
    }

    [Fact]
    public void JoinedShipInSafeZoneNeitherFiresNorIsHit()
    {
        var map = SafeZoneMap();
        var world = JoinedWorld(map: map);
        var shooter = world.AddJoinedShip("shooter", new Vector2(80, 320), 0);
        var target = world.AddJoinedShip("target", new Vector2(140, 320), 0);
        Assert.True(map.IsSafeAt(shooter.Position));
        Assert.True(map.IsSafeAt(target.Position));
        for (var i = 0; i < 10; i++) JoinedTick(world, true, false);
        Assert.Equal(0, world.ShotsFired);
        Assert.Empty(world.Projectiles);
        Assert.Equal(50f, target.Shield);
        Assert.Equal(100f, target.Hull);
        Assert.Empty(world.CombatEvents);

        var world2 = JoinedWorld(map: map);
        var outside = world2.AddJoinedShip("outside", new Vector2(200, 320), MathF.PI);
        var safeTarget = world2.AddJoinedShip("safe-target", new Vector2(80, 320), 0);
        Assert.False(map.IsSafeAt(outside.Position));
        Assert.True(map.IsSafeAt(safeTarget.Position));
        JoinedTick(world2, true, false);
        for (var i = 0; i < 14; i++) JoinedTick(world2, false, false);
        Assert.Equal(1, world2.ShotsFired);
        Assert.Equal(50f, safeTarget.Shield);
        Assert.Equal(100f, safeTarget.Hull);
        Assert.Empty(world2.CombatEvents);
    }

    [Fact]
    public void JoinedShipKillRecordsKillEventWithShooterAttribution()
    {
        var (world, shooter, target, killTick) = LethalKill();
        Assert.Equal(2, world.CombatEvents.Count);
        var hit = world.CombatEvents[0];
        var kill = world.CombatEvents[1];
        Assert.Equal(CombatEventKind.Hit, hit.Kind);
        Assert.Equal(CombatEventKind.Kill, kill.Kind);
        Assert.Equal(shooter.Id, hit.ShooterShipId);
        Assert.Equal(shooter.Id, kill.ShooterShipId);
        Assert.Equal(target.Id, hit.TargetShipId);
        Assert.Equal(target.Id, kill.TargetShipId);
        Assert.Equal(shooter.Weapon.Id, hit.WeaponId);
        Assert.Equal(shooter.Weapon.Id, kill.WeaponId);
        Assert.Null(kill.DamageType);
        Assert.Equal(killTick, kill.Tick);
        Assert.Equal(killTick, hit.Tick);
        Assert.True(target.IsDestroyed);
        Assert.Equal(shooter.Id, target.DestroyedByShipId);
        Assert.Equal(0f, target.Hull);
        Assert.Equal(0f, target.Shield);
    }

    [Fact]
    public void DestroyedJoinedShipRespawnsAtRespawnWarpGroupWithDefinitionMaxima()
    {
        var field = new WarpFieldDefinition(
            LioRow: 1, Name: "respawn", LioX: 368, LioY: 368, X: 320, Y: 320,
            Width: 64, Height: 64, RelativeId: 0, HuntFrequency: -3,
            MinPlayerCount: 0, MaxPlayerCount: 500, MinPlayersInArea: 0, MaxPlayersInArea: 500,
            WarpGroup: 7, Mode: WarpFieldMode.Anybody, ModeParameter: 0, SkillLogic: "");
        var map = new SectorMap(40, 40, new byte[40 * 40], Enumerable.Repeat(120, 16).ToArray(),
            warpFields: [field], respawnWarpGroup: 7);
        var world = JoinedWorld(map: map);
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0, team: 0, warpRandom: new SeededWarpRandom(0));
        var target = world.AddJoinedShip("target", new Vector2(60, 0), 0, team: 0, warpRandom: new SeededWarpRandom(0));
        shooter.Weapon = new WeaponDefinition { Damage = 100, ShieldDrain = null };
        target.Definition = target.Definition with { Defense = target.Definition.Defense with { MaximumShield = 0 } };
        target.Shield = 0;
        var killTick = FireFirstThenTickUntil(world, () => world.CombatEvents.Any(e => e.Kind == CombatEventKind.Kill));
        while (world.TickNumber < killTick + 59) world.TickJoined([default, default]);
        Assert.True(target.IsDestroyed);
        world.TickJoined([default, default]); // tick killTick+60
        Assert.Equal(killTick + 60, world.TickNumber);
        Assert.False(target.IsDestroyed);
        Assert.Equal(new Vector2(320, 320), target.Position);
        Assert.Equal(target.Definition.Defense.MaximumHull, target.Hull);
        Assert.Equal(target.Definition.Defense.MaximumShield, target.Shield);
        Assert.Equal(target.Definition.Reactor.MaximumEnergy, target.Energy);
        Assert.Equal(3, world.CombatEvents.Count);
        var respawn = world.CombatEvents[2];
        Assert.Equal(CombatEventKind.Respawn, respawn.Kind);
        Assert.Equal(target.Id, respawn.TargetShipId);
        Assert.Equal(killTick + 60, respawn.Tick);
        Assert.Null(respawn.DamageType);
    }

    [Fact]
    public void DestroyedJoinedShipWithoutMapRespawnsViaGroupZero()
    {
        var sector = new SectorDefinition
        {
            Teams = [new TeamDefinition { Index = 0, Spawn = new SpawnDefinition { X = 123, Y = 45, Heading = 0.7f } }]
        };
        var (world, _, target, killTick) = LethalKill(sector: sector);
        var expected = world.Catalog.Sector.SpawnOf(0);
        Assert.Equal((123f, 45f, 0.7f), (expected.X, expected.Y, expected.Heading));
        while (world.TickNumber < killTick + 60) world.TickJoined([default, default]);
        Assert.False(target.IsDestroyed);
        Assert.Equal(new Vector2(expected.X, expected.Y), target.Position);
        Assert.Equal(expected.Heading, target.Heading);
        Assert.Equal(target.Definition.Defense.MaximumHull, target.Hull);
        Assert.Equal(target.Definition.Defense.MaximumShield, target.Shield);
        Assert.Equal(target.Definition.Reactor.MaximumEnergy, target.Energy);
        var respawn = Assert.Single(world.CombatEvents, e => e.Kind == CombatEventKind.Respawn);
        Assert.Equal(target.Id, respawn.TargetShipId);
        Assert.Equal(killTick + 60, respawn.Tick);
    }

    [Fact]
    public void DestroyedJoinedShipDoesNotMoveFireOrTakeFurtherDamageUntilRespawn()
    {
        var world = JoinedWorld();
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        var target = world.AddJoinedShip("target", new Vector2(60, 0), 0);
        var second = world.AddJoinedShip("second", new Vector2(0, 0), 0);
        shooter.Weapon = new WeaponDefinition { Damage = 100, ShieldDrain = null };
        target.Definition = target.Definition with { Defense = target.Definition.Defense with { MaximumShield = 0 } };
        target.Shield = 0;
        FireFirstThenTickUntil(world, () => world.CombatEvents.Any(e => e.Kind == CombatEventKind.Kill));
        var targetPosition = target.Position;
        var targetVelocity = target.Velocity;
        var shotsBefore = world.ShotsFired;
        var eventsBefore = world.CombatEvents.Count;
        world.TickJoined([default, new ShipInput(1, 0, true), new ShipInput(0, 0, true)]);
        world.TickJoined([default, default, default]);
        world.TickJoined([default, default, default]);
        Assert.Equal(targetPosition, target.Position);
        Assert.Equal(targetVelocity, target.Velocity);
        Assert.Equal(0f, target.Hull);
        Assert.Equal(shotsBefore + 1, world.ShotsFired); // only the second live ship fired
        Assert.Equal(eventsBefore, world.CombatEvents.Count);
    }

    [Fact]
    public void RespawnedJoinedShipCanBeHitAgainWithoutDoubleCountingFirstKill()
    {
        var (world, shooter, target, killTick) = LethalKill();
        while (world.TickNumber < killTick + 60) world.TickJoined([default, default]);
        Assert.False(target.IsDestroyed);
        Assert.Equal(1, world.CombatEvents.Count(e => e.Kind == CombatEventKind.Respawn));
        shooter.Position = target.Position + new Vector2(-60, 0);
        shooter.Heading = 0;
        shooter.Velocity = Vector2.Zero;
        shooter.NextFireTick = 0;
        FireFirstThenTickUntil(world, () => world.CombatEvents.Count(e => e.Kind == CombatEventKind.Kill) == 2);
        Assert.Equal(5, world.CombatEvents.Count);
        Assert.Equal(1, world.CombatEvents.Count(e => e.Kind == CombatEventKind.Respawn));
        Assert.Equal(2, world.CombatEvents.Count(e => e.Kind == CombatEventKind.Hit));
        Assert.Equal(2, world.CombatEvents.Count(e => e.Kind == CombatEventKind.Kill));
        Assert.True(target.IsDestroyed);
    }

    private static WorldSimulation DeterministicScenario()
    {
        var (world, _, _, killTick) = LethalKill();
        while (world.TickNumber < killTick + 60) world.TickJoined([default, default]);
        return world;
    }

    [Fact]
    public void JoinedShipCombatIsDeterministicForSameInputSequence()
    {
        var first = DeterministicScenario();
        var second = DeterministicScenario();
        Assert.Equal(first.CombatEvents.Count, second.CombatEvents.Count);
        for (var i = 0; i < first.CombatEvents.Count; i++)
            Assert.Equal(first.CombatEvents[i], second.CombatEvents[i]);
        Assert.Equal(first.JoinedShips.Count, second.JoinedShips.Count);
        for (var i = 0; i < first.JoinedShips.Count; i++)
        {
            Assert.Equal(first.JoinedShips[i].Hull, second.JoinedShips[i].Hull);
            Assert.Equal(first.JoinedShips[i].Shield, second.JoinedShips[i].Shield);
            Assert.Equal(first.JoinedShips[i].Energy, second.JoinedShips[i].Energy);
            Assert.Equal(first.JoinedShips[i].Position, second.JoinedShips[i].Position);
            Assert.Equal(first.JoinedShips[i].Heading, second.JoinedShips[i].Heading);
        }
    }

    [Fact]
    public void TickJoinedWithMismatchedInputCountThrowsAndLeavesStateUnchanged()
    {
        var world = JoinedWorld();
        world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        world.AddJoinedShip("target", new Vector2(60, 0), 0);
        var tickBefore = world.TickNumber;
        var positionsBefore = world.JoinedShips.Select(s => s.Position).ToArray();
        var hullsBefore = world.JoinedShips.Select(s => s.Hull).ToArray();
        var shieldsBefore = world.JoinedShips.Select(s => s.Shield).ToArray();
        var energiesBefore = world.JoinedShips.Select(s => s.Energy).ToArray();
        Assert.Throws<ArgumentException>(() => world.TickJoined([default]));
        Assert.Equal(tickBefore, world.TickNumber);
        Assert.Equal(positionsBefore, world.JoinedShips.Select(s => s.Position).ToArray());
        Assert.Equal(hullsBefore, world.JoinedShips.Select(s => s.Hull).ToArray());
        Assert.Equal(shieldsBefore, world.JoinedShips.Select(s => s.Shield).ToArray());
        Assert.Equal(energiesBefore, world.JoinedShips.Select(s => s.Energy).ToArray());
        Assert.Empty(world.CombatEvents);

        FireFirstThenTickUntil(world, () => world.CombatEvents.Count > 0);
        var eventsBefore = world.CombatEvents.ToArray();
        var tickAfterHit = world.TickNumber;
        var shieldsAfterHit = world.JoinedShips.Select(s => s.Shield).ToArray();
        Assert.Throws<ArgumentException>(() => world.TickJoined([]));
        Assert.Equal(tickAfterHit, world.TickNumber);
        Assert.Equal(eventsBefore, world.CombatEvents.ToArray());
        Assert.Equal(shieldsAfterHit, world.JoinedShips.Select(s => s.Shield).ToArray());
    }

    [Fact]
    public void ProjectileSkipsDestroyedShipAndHitsNextLiveJoinedShip()
    {
        var world = JoinedWorld();
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        var destroyed = world.AddJoinedShip("destroyed", new Vector2(40, 0), 0);
        var live = world.AddJoinedShip("live", new Vector2(60, 0), 0);
        shooter.Weapon = new WeaponDefinition { Damage = 100, ShieldDrain = null };
        destroyed.Definition = destroyed.Definition with { Defense = destroyed.Definition.Defense with { MaximumShield = 0 } };
        destroyed.Shield = 0;
        var killTick = FireFirstThenTickUntil(world, () => world.CombatEvents.Any(e => e.Kind == CombatEventKind.Kill));
        Assert.True(destroyed.IsDestroyed);
        Assert.Equal(2, world.CombatEvents.Count);
        shooter.NextFireTick = 0;
        world.TickJoined([new ShipInput(0, 0, true), default, default]);
        world.TickJoined([default, default, default]);
        world.TickJoined([default, default, default]);
        Assert.Equal(killTick + 3, world.TickNumber);
        Assert.Equal(3, world.CombatEvents.Count);
        var hit = world.CombatEvents[2];
        Assert.Equal(CombatEventKind.Hit, hit.Kind);
        Assert.Equal(live.Id, hit.TargetShipId);
        Assert.Equal(shooter.Id, hit.ShooterShipId);
        Assert.Equal(killTick + 3, hit.Tick);
        Assert.Equal(0f, destroyed.Hull);
        Assert.Equal(50f, live.Hull); // 100 damage: 50 absorbed by shield, 50 to hull
        Assert.Equal(0f, live.Shield);
    }

    [Fact]
    public void PlayerShotsDoNotDamageJoinedShips()
    {
        var world = new WorldSimulation(TestWorld.Catalog(sector: new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = 0, Y = 0, Heading = 0 }
        }));
        var joined = world.AddJoinedShip("joined", new Vector2(60, 0), 0);
        TestWorld.Tick(world, 10, new ShipInput(0, 0, true));
        Assert.Equal(50f, joined.Shield);
        Assert.Equal(100f, joined.Hull);
        Assert.Empty(world.CombatEvents);
    }

    [Fact]
    public void PlayerShotPassesThroughJoinedShipWithoutBeingConsumed()
    {
        var world = new WorldSimulation(TestWorld.Catalog(sector: new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = 0, Y = 0, Heading = 0 }
        }));
        var joined = world.AddJoinedShip("joined", new Vector2(60, 0), 0);
        TestWorld.Tick(world, 10, new ShipInput(0, 0, true));
        var projectile = Assert.Single(world.Projectiles);
        Assert.True(projectile.Position.X > 60f, $"Projectile was absorbed at x={projectile.Position.X}.");
        Assert.Equal(50f, joined.Shield);
        Assert.Equal(100f, joined.Hull);
        Assert.Empty(world.CombatEvents);
    }

    [Fact]
    public void RespawnEventUsesKillingWeaponDamageType()
    {
        var world = JoinedWorld();
        var shooter = world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        var target = world.AddJoinedShip("target", new Vector2(60, 0), 0);
        shooter.Weapon = new WeaponDefinition { Damage = 100, ShieldDrain = null, DamageType = DamageType.Kinetic };
        target.Definition = target.Definition with { Defense = target.Definition.Defense with { MaximumShield = 0 } };
        target.Shield = 0;
        var killTick = FireFirstThenTickUntil(world, () => world.CombatEvents.Any(e => e.Kind == CombatEventKind.Kill));
        while (world.TickNumber < killTick + 60) world.TickJoined([default, default]);
        var respawn = Assert.Single(world.CombatEvents, e => e.Kind == CombatEventKind.Respawn);
        Assert.Equal(DamageType.Kinetic, respawn.DamageType);
        Assert.Equal(shooter.Id, respawn.ShooterShipId);
    }

    [Fact]
    public void DuplicateJoinedShipIdIsRejectedAndFirstShipMetaPreserved()
    {
        var world = JoinedWorld();
        var first = world.AddJoinedShip("dup", new Vector2(0, 0), 0, team: 3);
        Assert.Throws<ArgumentException>(() => world.AddJoinedShip("dup", new Vector2(99, 99), 0, team: 9));
        Assert.Single(world.JoinedShips);
        Assert.Same(first, world.JoinedShips[0]);
        Assert.Equal(new Vector2(0, 0), first.Position);
    }

    [Fact]
    public void ReservedPlayerShipIdIsRejectedAsJoinedShip()
    {
        var world = new WorldSimulation(TestWorld.Catalog(sector: new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = 0, Y = 0, Heading = 0 }
        }));
        Assert.Throws<ArgumentException>(() => world.AddJoinedShip(WorldSimulation.PlayerShipId, new Vector2(200, 0), 0));
        Assert.Empty(world.JoinedShips);
        var victim = world.AddJoinedShip("victim", new Vector2(60, 0), 0);
        TestWorld.Tick(world, 10, new ShipInput(0, 0, true));
        Assert.Equal(50f, victim.Shield);
        Assert.Equal(100f, victim.Hull);
        Assert.Empty(world.CombatEvents);
    }

    [Fact]
    public void CombatEventsReturnsSnapshotNotLiveList()
    {
        var world = JoinedWorld();
        Assert.IsNotType<List<CombatEvent>>(world.CombatEvents);
        var snapshot = world.CombatEvents;
        world.AddJoinedShip("shooter", new Vector2(0, 0), 0);
        world.AddJoinedShip("target", new Vector2(60, 0), 0);
        FireFirstThenTickUntil(world, () => world.CombatEvents.Count > 0);
        Assert.Empty(snapshot);
        Assert.Single(world.CombatEvents);
    }
}
