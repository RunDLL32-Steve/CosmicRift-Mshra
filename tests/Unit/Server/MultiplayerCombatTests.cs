using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Protocol;
using RogueTrader.Server;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests.Server;

public sealed class MultiplayerCombatTests
{
    // Custom catalog: ship radius 10, hull 100, shield 50, energy 100; weapon damage 28, no drain, cooldown 0.2, cost 6, muzzle 700.
    private static GameCatalog Cat(float hull = 100, float shield = 50, float? drain = null, float damage = 28, float energyCost = 6, float cooldown = 0.2f) =>
        new(new ShipDefinition { Radius = 10, Defense = new ShipDefense { MaximumHull = hull, MaximumShield = shield }, Reactor = new ShipReactor { MaximumEnergy = 100 } },
            new WeaponDefinition { Id = "test_gun", Damage = damage, ShieldDrain = drain, DamageType = DamageType.Kinetic, CooldownSeconds = cooldown, EnergyCost = energyCost, MuzzleVelocity = 700, LifetimeSeconds = 2.5f, ProjectileRadius = 3 },
            new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = -1000, Y = -1000 } });

    private static void Fire(WorldSimulation w, ShipState shooter, ShipState target, int ticks = 200)
    {
        var inputs = w.JoinedShips.Select(s => s.Id == shooter.Id ? new ShipInput(0, 0, true) : default).ToArray();
        for (var i = 0; i < ticks && !target.IsDestroyed; i++) w.TickJoined(inputs);
    }

    [Fact]
    public void HitAppliesShieldAbsorbThenHullAndRecordsEvent()
    {
        var w = new WorldSimulation(Cat());
        var a = w.AddJoinedShip("a", new Vector2(0, 0), 0);
        var b = w.AddJoinedShip("b", new Vector2(40, 0), 0);
        Fire(w, a, b, 10); // one shot only (cooldown 12 ticks)
        Assert.Equal(22f, b.Shield);
        Assert.Equal(100f, b.Hull); // 28 absorbed by shield
        var hit = Assert.Single(w.CombatEvents.Where(e => e.Kind == CombatEventKind.Hit));
        Assert.Equal(("b", "a", "test_gun"), (hit.TargetShipId, hit.ShooterShipId, hit.WeaponId));
        Assert.Equal(DamageType.Kinetic, hit.DamageType);
    }

    [Fact]
    public void ShieldDrainSpillsToHullOnlyWhenShieldEmpty()
    {
        var w = new WorldSimulation(Cat(drain: 30));
        var a = w.AddJoinedShip("a", new Vector2(0, 0), 0);
        var b = w.AddJoinedShip("b", new Vector2(40, 0), 0);
        Fire(w, a, b, 10);
        Assert.Equal(20f, b.Shield); Assert.Equal(100f, b.Hull); // drain only, shield still above 0
        Fire(w, a, b, 13); // second shot hits: shield 20 < drain 30, hull takes full damage
        Assert.Equal(0f, b.Shield); Assert.Equal(72f, b.Hull);
    }

    [Fact]
    public void SelfImmunityAndCooldown()
    {
        var w = new WorldSimulation(Cat());
        var a = w.AddJoinedShip("a", new Vector2(0, 0), 0);
        for (var i = 0; i < 5; i++) w.TickJoined([new ShipInput(0, 0, true)]);
        Assert.Equal(100f, a.Hull); Assert.Equal(50f, a.Shield);
        Assert.Equal(1, w.Projectiles.Count + 0); // cooldown 0.2 => only first shot in 5 ticks (plus maybe?) check shots fired
        Assert.Equal(1L, w.ShotsFired);
    }

    [Fact]
    public void InsufficientEnergyRefusesFire()
    {
        var w = new WorldSimulation(Cat(energyCost: 200));
        var a = w.AddJoinedShip("a", new Vector2(0, 0), 0);
        w.TickJoined([new ShipInput(0, 0, true)]);
        Assert.Equal(0L, w.ShotsFired); Assert.Empty(w.Projectiles);
    }

    [Fact]
    public void KillSchedulesRespawnAtKillPlus60AtMaximaAndDestroyedShipImmobil()
    {
        var w = new WorldSimulation(Cat(hull: 20, shield: 0));
        var a = w.AddJoinedShip("a", new Vector2(0, 0), 0);
        var b = w.AddJoinedShip("b", new Vector2(40, 0), 0);
        Fire(w, a, b);
        Assert.True(b.IsDestroyed);
        var kill = Assert.Single(w.CombatEvents, e => e.Kind == CombatEventKind.Kill);
        Assert.Equal(("b", "a"), (kill.TargetShipId, kill.ShooterShipId));
        var pos = b.Position;
        for (var i = 0; i < 59; i++) w.TickJoined([default, new ShipInput(1, 0, true)]);
        Assert.True(b.IsDestroyed); Assert.Equal(pos, b.Position);
        w.TickJoined([default, default]);
        Assert.False(b.IsDestroyed);
        Assert.Equal((20f, 0f, 100f), (b.Hull, b.Shield, b.Energy));
        Assert.Single(w.CombatEvents, e => e.Kind == CombatEventKind.Respawn);
    }

    [Fact]
    public void DeterministicReplay()
    {
        (List<CombatEvent> Events, float Hull) Run()
        {
            var w = new WorldSimulation(Cat());
            var a = w.AddJoinedShip("a", new Vector2(0, 0), 0);
            var b = w.AddJoinedShip("b", new Vector2(40, 0), 0);
            for (var i = 0; i < 30; i++) w.TickJoined([new ShipInput(0, 0, true), default]);
            return (w.CombatEvents.ToList(), b.Hull);
        }
        var (e1, h1) = Run(); var (e2, h2) = Run();
        Assert.Equal(h1, h2); Assert.Equal(e1, e2);
    }

    [Fact]
    public void SafeZoneShipCannotBeHitOrFire()
    {
        var rules = Enumerable.Repeat(TerrainRule.Open, SectorMap.TerrainCount).ToArray();
        rules[9] = new TerrainRule(Safety: true);
        var tiles = new byte[40 * 40];
        for (var y = 0; y < 40; y++) for (var x = 0; x < 10; x++) tiles[y * 40 + x] = 9;
        var map = new SectorMap(40, 40, tiles, [720, .. Enumerable.Repeat(120, 15)], terrainRules: rules);
        var w = new WorldSimulation(Cat(), map: map);
        var a = w.AddJoinedShip("a", new Vector2(240, 320), 0); // open, facing safe-zone target at x=80? heading 0 => +x, so place target ahead
        var b = w.AddJoinedShip("b", new Vector2(80, 320), 0); // safe zone (x<160)
        // a faces +x away from b; use b's firing instead for target immunity, and a firing away proves nothing. Direct: put a at 80 safe, b at 240 open facing -x
        var w2 = new WorldSimulation(Cat(), map: map);
        var safe = w2.AddJoinedShip("safe", new Vector2(80, 320), 0);
        var open = w2.AddJoinedShip("open", new Vector2(240, 320), MathF.PI);
        for (var i = 0; i < 30; i++) w2.TickJoined([default, new ShipInput(0, 0, true)]);
        Assert.Equal(50f, safe.Shield); Assert.Equal(100f, safe.Hull); Assert.Empty(w2.CombatEvents);
        // safe-zone ship cannot fire
        var w3 = new WorldSimulation(Cat(), map: map);
        w3.AddJoinedShip("safe", new Vector2(80, 320), 0);
        w3.TickJoined([new ShipInput(0, 0, true)]);
        Assert.Equal(0L, w3.ShotsFired);
        _ = (a, b);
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
    public void SessionExposesCombatEventsThroughWorld()
    {
        var world = new WorldSimulation(TestWorld.Catalog(ship: new ShipDefinition
        {
            Reactor = new ShipReactor { EnergyRegenerationPerSecond = 0 }
        }));
        var session = new MultiShipSession(world);
        var hull = world.Catalog.Ship.Id;
        var a = session.Join("a", hull, 0, new SpawnDefinition { X = 0, Y = 0, Heading = 0 });
        var b = session.Join("b", hull, 0, new SpawnDefinition { X = 60, Y = 0, Heading = 0 });
        Assert.True(a.Accepted);
        Assert.True(b.Accepted);
        Assert.Equal(InputVerdict.Accepted, session.SubmitInput("a", new PlayerInput(1, 1, 0, 0, 0, InputFlags.Fire)));
        for (var i = 0; i < 10 && session.World.CombatEvents.Count == 0; i++) session.Step();
        var ev = Assert.Single(session.World.CombatEvents);
        Assert.Equal(CombatEventKind.Hit, ev.Kind);
        Assert.Equal(world.JoinedShips[0].Id, ev.ShooterShipId);
        Assert.Equal(world.JoinedShips[1].Id, ev.TargetShipId);
        Assert.Equal(world.Catalog.Weapon.Id, ev.WeaponId);
        Assert.Null(ev.DamageType);
        var snapshot = session.SnapshotFor("a");
        var bEntity = Assert.Single(snapshot.Entities, e => e.EntityId == b.EntityId);
        Assert.Equal(EntityKind.Ship, bEntity.Kind);
        Assert.Equal(22f, bEntity.Shield);
        Assert.Equal(100f, bEntity.Hull);
    }

    [Fact]
    public void SessionExposesCombatEventsViaWorld()
    {
        var s = new MultiShipSession(new WorldSimulation(TestWorld.ExternalCatalog()));
        var hull = s.World.Catalog.Ship.Id;
        s.Join("a", hull, 0); s.Join("b", hull, 0);
        Assert.NotNull(s.World.CombatEvents);
        Assert.Empty(s.World.CombatEvents);
    }
}
