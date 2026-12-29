using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests.Simulation;

// NEW/provisional fixtures; original extraction remains unknown.
public sealed class SharedMiningStateTests
{
    private const string Ore = "fixture-ore";
    private static readonly ShipInput Mine = new(0, 0, false, true);
    private static MiningEquipmentDefinition Equipment(float range = 4, int cycle = 3, int yield = 2) =>
        new("fixture-miner", [Ore], range, cycle, yield, 1);
    private static GameCatalog Game(float x = 16.01f, bool second = false) => TestWorld.Catalog(sector: new SectorDefinition
    {
        Asteroids = second ? [new() { Id = "rock", X = x, Radius = 2 }, new() { Id = "second", X = -x, Radius = 2 }]
            : [new() { Id = "rock", X = x, Radius = 2 }]
    });
    private static WorldSimulation World(int quantity = 7, MiningEquipmentDefinition? equipment = null, float x = 16.01f, bool second = false) =>
        new(Game(x, second), new CargoCatalog(100, [new(Ore, 10)]), null,
            new MiningCatalog(second ? [new("second", Ore, quantity), new("rock", Ore, quantity)] : [new("rock", Ore, quantity)], equipment ?? Equipment()));

    [Fact]
    public void SharedDepletionCapsAndPartialFinalExtraction()
    {
        var w = World(quantity: 5);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(0, 0), 14));
        Assert.Equal(3, w.Asteroids[0].ResourceQuantity);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(0, 0), 14));
        Assert.Equal(1, w.Asteroids[0].ResourceQuantity);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(0, 0), 14));
        Assert.Equal(0, w.Asteroids[0].ResourceQuantity);
        Assert.False(w.TryExtractFromDeposit("rock", new Vector2(0, 0), 14));
        Assert.Equal(0, w.Asteroids[0].ResourceQuantity);
        Assert.Equal([2, 2, 1], w.Collectibles.Select(p => p.Quantity));
        Assert.Empty(w.Cargo.Items);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void NullOrEmptyIdRejected(string? id)
    {
        var w = World();
        Assert.False(w.TryExtractFromDeposit(id!, new Vector2(0, 0), 14));
        Assert.Equal(7, w.Asteroids[0].ResourceQuantity);
        Assert.Empty(w.Collectibles);
    }

    [Fact]
    public void UnknownMissingEquipmentAndBadInputsRejected()
    {
        var w = World();
        Assert.False(w.TryExtractFromDeposit("missing", new Vector2(0, 0), 14));
        Assert.False(w.TryExtractFromDeposit("rock", new Vector2(float.NaN, 0), 14));
        Assert.False(w.TryExtractFromDeposit("rock", new Vector2(0, float.PositiveInfinity), 14));
        Assert.False(w.TryExtractFromDeposit("rock", new Vector2(0, 0), float.NaN));
        Assert.False(w.TryExtractFromDeposit("rock", new Vector2(0, 0), -1));
        var noEquip = new WorldSimulation(Game(), new CargoCatalog(100, [new(Ore, 10)]), mining: new MiningCatalog([new("rock", Ore, 7)]));
        Assert.False(noEquip.TryExtractFromDeposit("rock", new Vector2(0, 0), 14));
        Assert.Equal(7, noEquip.Asteroids[0].ResourceQuantity); Assert.Empty(noEquip.Collectibles);
    }

    [Fact]
    public void ExactReachSucceedsBeyondFailsAndIncompatibleRejected()
    {
        // Player radius 14 fixture? Use shipRadius 14, asteroid radius 2, range 4 => reach 20 from 16? distance 16.01 in default.
        var w = World(x: 20); // distance 20 == 14+2+4
        Assert.True(w.TryExtractFromDeposit("rock", Vector2.Zero, 14));
        var far = World(x: 20.001f);
        Assert.False(far.TryExtractFromDeposit("rock", Vector2.Zero, 14));
        Assert.Equal(7, far.Asteroids[0].ResourceQuantity); Assert.Empty(far.Collectibles);
        var w2 = new WorldSimulation(Game(), new CargoCatalog(100, [new(Ore, 10), new("other", 1)]),
            mining: new MiningCatalog([new("rock", Ore, 7)], Equipment() with { CompatibleItemIds = new[] { "other" } }));
        Assert.False(w2.TryExtractFromDeposit("rock", Vector2.Zero, 14));
    }

    [Fact]
    public void DropPositionAndCoincidentPosition()
    {
        var w = World(x: 16.01f);
        Assert.True(w.TryExtractFromDeposit("rock", Vector2.Zero, 14));
        var pile = Assert.Single(w.Collectibles);
        Assert.Equal("mining:1", pile.Id); Assert.Equal(1f, pile.Radius);
        Assert.True(Math.Abs(pile.Position.X - 13.01f) < 0.001f && pile.Position.Y == 0);
        var coincident = World(x: 0);
        Assert.True(coincident.TryExtractFromDeposit("rock", Vector2.Zero, 14));
        Assert.Equal(new Vector2(3, 0), Assert.Single(coincident.Collectibles).Position);
    }

    [Fact]
    public void PlayerPathKeepsCycleGateAndCatalogOrder()
    {
        var w = World(quantity: 7, second: true); // deposits order second, rock; Asteroids order rock, second
        w.Tick(Mine); Assert.Equal(5, w.Asteroids[0].ResourceQuantity); Assert.Equal(7, w.Asteroids[1].ResourceQuantity);
        w.Tick(Mine); w.Tick(Mine); // gated ticks 2-3
        Assert.Equal(5, w.Asteroids[0].ResourceQuantity);
        w.Tick(Mine); Assert.Equal(3, w.Asteroids[0].ResourceQuantity);
        Assert.Equal(4, w.Cargo.Quantity(Ore)); // pickup after extraction each success (2 successes x 2)
    }

    // Independent blind-test cases (AC01 corrected to the card prose: the final
    // call takes the remaining 1 and returns true; a further call returns false).
    [Fact]
    public void SharedDepletionCapAndPartialFinalExtractionQuantitySeven()
    {
        var w = World(x: 20);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(13, 0), 1));
        Assert.Equal(5, w.Asteroids[0].ResourceQuantity);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(13, 0), 1));
        Assert.Equal(3, w.Asteroids[0].ResourceQuantity);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(13, 0), 1));
        Assert.Equal(1, w.Asteroids[0].ResourceQuantity);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(13, 0), 1));
        Assert.Equal(0, w.Asteroids[0].ResourceQuantity);
        Assert.False(w.TryExtractFromDeposit("rock", new Vector2(13, 0), 1));
        Assert.Equal(0, w.Asteroids[0].ResourceQuantity);
        Assert.Equal([2, 2, 2, 1], w.Collectibles.Select(p => p.Quantity));
        Assert.Equal(0, w.Cargo.Quantity(Ore));
    }

    [Fact]
    public void ExactReachWithShipRadiusOneAndDropPosition()
    {
        var w = World(x: 20);
        Assert.False(w.TryExtractFromDeposit("rock", new Vector2(12.999f, 0), 1));
        Assert.Equal(7, w.Asteroids[0].ResourceQuantity);
        Assert.Empty(w.Collectibles);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(13, 0), 1));
        var pile = Assert.Single(w.Collectibles);
        Assert.Equal("mining:1", pile.Id);
        Assert.Equal(new Vector2(17, 0), pile.Position);
        Assert.Equal(1, pile.Radius);
        Assert.Equal(2, pile.Quantity);
    }

    [Fact]
    public void CoincidentPositionFromAsteroidCentreDropsPlusX()
    {
        var w = World(x: 20);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(20, 0), 1));
        Assert.Equal(new Vector2(23, 0), Assert.Single(w.Collectibles).Position);
        Assert.Equal(5, w.Asteroids[0].ResourceQuantity);
    }

    // Valid adversarial-probe cases (review 2/3): whitespace/case ids miss the
    // ordinal lookup, huge finite positions fail the range check, diagonal drop
    // is asteroid centre + unit vector toward caller * (Radius + DropRadius).
    [Fact]
    public void WhitespaceAndCaseMismatchedIdsRejected()
    {
        var w = World(x: 20);
        Assert.False(w.TryExtractFromDeposit(" ", new Vector2(13, 0), 1));
        Assert.False(w.TryExtractFromDeposit("Rock", new Vector2(13, 0), 1));
        Assert.Equal(7, w.Asteroids[0].ResourceQuantity);
        Assert.Empty(w.Collectibles);
    }

    [Fact]
    public void HugeFinitePositionRejectedByRange()
    {
        var w = World(x: 20);
        Assert.False(w.TryExtractFromDeposit("rock", new Vector2(1e30f, 0), 1));
        Assert.Equal(7, w.Asteroids[0].ResourceQuantity);
        Assert.Empty(w.Collectibles);
    }

    [Fact]
    public void DiagonalDropFollowsUnitVectorTowardCaller()
    {
        var w = World(x: 20);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(17, 4), 1));
        var pile = Assert.Single(w.Collectibles);
        Assert.Equal(18.2f, pile.Position.X, 3);
        Assert.Equal(2.4f, pile.Position.Y, 3);
    }

    [Fact]
    public void SecondCallerSeesFirstCallersDepletion()
    {
        var w = World(x: 20);
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(13, 0), 1));
        Assert.True(w.TryExtractFromDeposit("rock", new Vector2(27, 0), 1));
        Assert.Equal(3, w.Asteroids[0].ResourceQuantity);
        Assert.Equal(["mining:1", "mining:2"], w.Collectibles.Select(p => p.Id));
        Assert.All(w.Collectibles, p => Assert.Equal(2, p.Quantity));
    }
}
