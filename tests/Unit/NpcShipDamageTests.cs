using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class NpcShipDamageTests
{
    private sealed class CountingController : IShipController
    {
        public int Calls { get; private set; }
        public ShipInput Think(AiWorldView view) { Calls++; return default; }
    }

    private static ShipState Npc(GameCatalog catalog, string id, float x, float hull = 100, float shield = 50) =>
        new(id, catalog.Ship with { Defense = new ShipDefense { MaximumHull = hull, MaximumShield = shield } },
            catalog.Weapon, new Vector2(0, -x), 0); // player spawn heading -PI/2 fires toward -Y

    private static WorldSimulation World(GameCatalog catalog, ShipState npc, IShipController controller) =>
        new(catalog, npcShips: [new NpcShipSlot("pirates", npc, controller)]);

    private static void FireUntilDestroyed(WorldSimulation world, ShipState npc, int maxTicks = 300)
    {
        for (var i = 0; i < maxTicks && !npc.IsDestroyed; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.True(npc.IsDestroyed, "NPC was not destroyed within the tick budget.");
    }

    [Fact]
    public void PlayerShotsDrainShieldThenHullByNpcDefinitionAndRecordKiller()
    {
        var catalog = TestWorld.Catalog();
        var npc = Npc(catalog, "npc1", 100, hull: 30, shield: 50);
        var world = World(catalog, npc, new CountingController());

        world.Tick(new ShipInput(0, 0, true)); // shot 1 leaves; hits a few ticks later
        for (var i = 0; i < 6 && npc.Shield == 50; i++) world.Tick(default);
        Assert.Equal(22f, npc.Shield); // 28 damage absorbed point-for-point
        Assert.Equal(30f, npc.Hull);
        Assert.Equal("player", npc.LastDamagedByShipId);
        Assert.Equal(catalog.Weapon.Id, npc.LastDamageWeaponId);

        FireUntilDestroyed(world, npc);
        Assert.Equal(0f, npc.Hull);
        Assert.Equal("player", npc.DestroyedByShipId);
        Assert.Equal(0, world.DestroyedTargets);
        Assert.Empty(world.Kills);
        var kill = Assert.Single(world.NpcKills);
        Assert.Equal("npc1", kill.NpcShipId);
        Assert.Equal("player", kill.KillerShipId);
        Assert.Equal(world.TickNumber, kill.Tick);
        Assert.Equal(0L, kill.Sequence);
    }

    [Fact]
    public void DestroyedNpcIsRecordedExactlyOnceAndNoLongerStepped()
    {
        var catalog = TestWorld.Catalog();
        var npc = Npc(catalog, "npc1", 100, hull: 30, shield: 0);
        var controller = new CountingController();
        var world = World(catalog, npc, controller);
        FireUntilDestroyed(world, npc);
        var callsAtDeath = controller.Calls;
        var positionAtDeath = npc.Position;

        for (var i = 0; i < 20; i++) world.Tick(new ShipInput(0, 0, true)); // keep firing past death
        Assert.Equal(callsAtDeath, controller.Calls);
        Assert.Equal(positionAtDeath, npc.Position);
        Assert.Equal("player", npc.DestroyedByShipId);
        Assert.Single(world.NpcKills);
        Assert.Equal(0, world.DestroyedTargets);
        Assert.Empty(world.Kills);
    }

    [Fact]
    public void BlastFromExpiredShotDamagesNpc()
    {
        var weapon = new WeaponDefinition
        {
            Damage = 28,
            LifetimeSeconds = 0.1f,
            ExplodesAtEnd = true,
            Blast = new WeaponBlast { HullRadius = 100, HullOuter = 28, HurtsOwner = false }
        };
        var catalog = TestWorld.Catalog(weapon: weapon);
        var npc = Npc(catalog, "npc1", 40, hull: 100, shield: 0);
        npc.Position = new Vector2(40, -40); // off the shot line, inside blast reach
        var world = World(catalog, npc, new CountingController());
        world.Tick(new ShipInput(0, 0, true));
        for (var i = 0; i < 10 && npc.Hull == 100; i++) world.Tick(default);
        Assert.True(npc.Hull < 100, $"Blast did not damage NPC (hull {npc.Hull}).");
        Assert.Equal("player", npc.LastDamagedByShipId);
    }

    [Fact]
    public void WorldWithoutNpcSlotsHasNoNpcKills()
    {
        var world = new WorldSimulation(TestWorld.Catalog(), npcShips: []);
        world.Tick(new ShipInput(0, 0, true));
        Assert.Empty(world.NpcKills);
        Assert.Empty(world.NpcShips);
    }
}
