using System.Globalization;
using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// The Shrapnel Missile Launcher (ITM 1050) and the BioShrapnel Bomb (ITM 1052) with their ten pieces, over the shipped derived data
/// and the original rows. Ships, maps and positions are NEW fixtures.
/// </summary>
public sealed class ShrapnelTests
{
    private const string Launcher = "1050", Bomb = "1052", Shard = "1057", Schrap = "1060", Missiles = "2009";
    private const string Me = WorldSimulation.PlayerShipId;

    /// <summary>f[35] PhysicalRadius of all twelve original hulls.</summary>
    private const float HullRadius = 21;

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));
    private static WeaponShot Pieces(string id) => Assert.Single(Weapon(id).Fragments!);

    private static readonly Lazy<OriginalItemCatalog> Items = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));
    private static int F(string id, int field) => Items.Value.ById(int.Parse(id, CultureInfo.InvariantCulture)).Record.Int(field).Value;

    private static readonly ShipInput Fire = new(0, 0, true);

    /// <summary>A ship of an original hull's size with the carrier in its gun slot, all twelve rounds and energy to spare.</summary>
    private static WorldSimulation World(WeaponDefinition weapon, SpawnDefinition spawn, SectorMap? map = null, IReadOnlyList<TargetDefinition>? targets = null,
        IReadOnlyList<AsteroidDefinition>? rocks = null, float hull = 1000, DefenseSatelliteCatalog? satellites = null)
    {
        var ship = new ShipDefinition
        {
            Radius = HullRadius,
            Reactor = new ShipReactor { MaximumEnergy = 100_000 },
            Defense = new ShipDefense { MaximumHull = hull, MaximumShield = 0 },
        };
        var sector = new SectorDefinition { PlayerSpawn = spawn, Targets = targets ?? [], Asteroids = rocks ?? [] };
        return new WorldSimulation(TestWorld.Catalog(ship, weapon, sector), Station.CreateCargoCatalog(100_000),
            new Dictionary<string, int> { [Missiles] = 12 }, map: map, satellites: satellites) { PlayerTeam = 0 };
    }

    private static SpawnDefinition At(float x, float y, float degrees = 0, float vx = 0, float vy = 0) =>
        new() { X = x, Y = y, Heading = degrees * MathF.PI / 180, VelocityX = vx, VelocityY = vy };

    private static TargetDefinition Target(string id, float x, float y, float hull = 500, float shield = 0) =>
        new() { Id = id, X = x, Y = y, Radius = HullRadius, Hull = hull, Shield = shield };

    /// <summary>A square map; <paramref name="tile"/> gives each tile's byte.</summary>
    private static SectorMap Map(int size, Func<int, int, int> tile, bool terrainOneDeletes = false)
    {
        var tiles = new byte[size * size];
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++) tiles[y * size + x] = (byte)tile(x, y);
        var rules = Enumerable.Repeat(TerrainRule.Open, SectorMap.TerrainCount).ToArray();
        if (terrainOneDeletes) rules[1] = new TerrainRule(DeleteLiveWeapons: true);
        return new SectorMap(size, size, tiles, Enumerable.Repeat(720, SectorMap.TerrainCount).ToArray(), terrainRules: rules);
    }

    /// <summary>Fires once and runs until the carrier is gone. Returns the pieces, which have not moved yet.</summary>
    private static ProjectileState[] Burst(WorldSimulation world, string id, int limit = 1200)
    {
        world.Tick(Fire);
        Assert.Equal(1, world.ShotsFired);
        for (var i = 0; i < limit && world.Projectiles.Any(p => p.WeaponId == id); i++) world.Tick(default);
        Assert.DoesNotContain(world.Projectiles, p => p.WeaponId == id);
        return world.Projectiles.ToArray();
    }

    private static float Degrees(Vector2 v) => MathF.Atan2(v.Y, v.X) * 180 / MathF.PI;

    // ---- The original numbers -----------------------------------------------------------------------------------------

    [Theory]
    [InlineData(Launcher, 7000, 2250, WeaponFitting.MissileSlot, Missiles, new[] { "2002", "2011", "2012", "2000", "2001", "2004", "2010", "2003", "2005", "2006", "2008", "2009" })]
    [InlineData(Bomb, 8500, 6000, WeaponFitting.BombSlot, null, new[] { "2001", "2004", "2010", "2003" })]
    public void TheStoreSellsThemAtTheirOriginalPriceToTheirHulls(string id, long price, long resale, int slot, string? ammo, string[] hulls)
    {
        var sold = Station.Weapons.Single(w => w.Id == id);
        Assert.Equal((price, (long?)resale, slot, ammo), (sold.Price, sold.Sell, sold.HeldCategory, sold.AmmoItemId));
        Assert.Equal(hulls, sold.Hulls.Where(h => h != OriginalShipBuilder.LegacyStarterHullId));
        Assert.Equal(id == Launcher, sold.Hulls.Contains(OriginalShipBuilder.LegacyStarterHullId)); // it stands in for the Asp
        Assert.Empty(sold.StartsOn);
    }

    [RequiresOriginalAssetsFact]
    public void TheHullListsFollowTheSkillLogic()
    {
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!).Hulls;
        string[] With(params int[] licences) => hulls.Where(h => licences.Length == 0 || licences.Contains(h.SkillId)).Select(h => h.VehicleId.ToString(CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal("", Items.Value.ById(1050).Record.Value(5));
        Assert.Equal("(1|3|4|11)&!%1", Items.Value.ById(1052).Record.Value(5));
        Assert.All(hulls, h => Assert.Equal(HullRadius, h.VehRecord.Int(35).Value));
        Assert.Equal(With(), Station.Weapons.Single(w => w.Id == Launcher).Hulls.Where(h => h != OriginalShipBuilder.LegacyStarterHullId));
        Assert.Equal(With(1, 3, 4, 11), Station.Weapons.Single(w => w.Id == Bomb).Hulls);
    }

    [RequiresOriginalAssetsFact]
    public void ShrapnelMissilesKeepTheirPriceWeightAndLimit()
    {
        var ammo = Station.Ammunition.Single(a => a.Id == Missiles);
        Assert.Equal((65L, 50L, 12), (ammo.Buy, ammo.Sell, ammo.MaxCarried));
        Assert.Equal((ammo.Buy, ammo.Sell, ammo.MaxCarried, (long)ammo.UnitWeight), (F(Missiles, 8), F(Missiles, 15), -F(Missiles, 13), F(Missiles, 7)));
        Assert.Equal(new WeaponAmmo(Missiles, 1), Weapon(Launcher).Ammo);
        Assert.Null(Weapon(Bomb).Ammo);
    }

    [RequiresOriginalAssetsFact]
    public void TheMissileManufactoryMakesOneShrapnelMissileFromOneTellerium()
    {
        var plant = OriginalManufactories.Load(OriginalAssets.Root!, Items.Value).Single(m => m.Vehicle.Value(2) == "425");
        var recipe = plant.Recipes.Single(r => r.OutputItemId.Value == 2009);
        Assert.Equal(("Produce Shrapnel Missiles 1:1 RT", 1, 2004, 1), (recipe.Name, recipe.OutputQuantity.Value, recipe.InputItemId.Value, recipe.InputQuantity.Value));
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(Launcher, 156, DamageType.Explosive)]
    [InlineData(Bomb, 156, DamageType.Explosive)]
    [InlineData(Shard, 156, DamageType.Explosive)]
    [InlineData(Schrap, 160, DamageType.Energy)]
    public void EveryDerivedValueMatchesItsRow(string id, int hullField, DamageType type)
    {
        var w = id switch { Shard => Pieces(Launcher).Projectile, Schrap => Pieces(Bomb).Projectile, _ => Weapon(id) };
        Assert.Equal((id, type), (w.Id, w.DamageType));
        Assert.Equal(new[] { F(id, 101) / 10f, F(id, hullField) / 1000f, F(id, 172) / 1000f, F(id, 54) / 100f, F(id, 36) / 1000f, MathF.Abs(F(id, 110)) / 100f },
            new[] { w.MuzzleVelocity, w.Damage, w.ShieldDrain!.Value, w.CooldownSeconds, w.EnergyCost, w.LifetimeSeconds });
        Assert.Equal(new WeaponBlast
        {
            HullRadius = F(id, hullField - 1), HullOuter = F(id, hullField + 1) / 1000f, DrainRadius = F(id, 171), DrainOuter = F(id, 173) / 1000f, HurtsOwner = F(id, 116) == 0,
        }, w.Blast);
        Assert.Equal((F(id, 115) / 100f, F(id, 104)), (w.ArmSeconds ?? 0, w.Bounces ?? 0));
        Assert.Equal(F(id, 110) < 0, w.ExplodesAtEnd == true);
        Assert.Equal((F(id, 97), F(id, 98)), ((int)(w.Spread?.FromDegrees ?? 0), (int)(w.Spread?.ToDegrees ?? 0)));
        Assert.Equal(MathF.Abs(F(id, 94)) / 1000f, w.InheritsShipVelocity ? w.InheritedVelocityShare ?? 1 : 0);
        Assert.Equal(1000, F(id, 103));
        Assert.All(Enumerable.Range(134, 5), f => Assert.Equal(0, F(id, f))); // it switches nothing off
        Assert.Null(w.Disables);
        Assert.Null(w.Curve);
    }

    [Fact]
    public void TheCarriersAndPiecesHaveTheseNumbers()
    {
        static object[] Of(WeaponDefinition w) =>
            [w.MuzzleVelocity, w.Damage, w.ShieldDrain!, w.CooldownSeconds, w.EnergyCost, w.LifetimeSeconds, w.ArmSeconds ?? 0, w.Bounces ?? 0, w.Blast!.HurtsOwner];
        Assert.Equal([350f, 10f, 550f, 1.5f, 0f, 20f, 0.5f, 0, true], Of(Weapon(Launcher)));
        Assert.Equal([200f, 5f, 750f, 1.5f, 450f, 20f, 0f, 0, true], Of(Weapon(Bomb)));
        Assert.Equal([200f, 5f, 320f, 0.25f, 0f, 7f, 0.2f, 20, false], Of(Pieces(Launcher).Projectile));
        Assert.Equal([250f, 3f, 250f, 0.25f, 0f, 5.5f, 0.2f, 10, false], Of(Pieces(Bomb).Projectile));
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(Launcher, 3011, Shard)]
    [InlineData(Bomb, 3009, Schrap)]
    public void TheBurstRowListsTenEqualPieces_AndAPieceBurstsIntoNothing(string id, int row, string piece)
    {
        Assert.Equal(row, F(id, 142));
        Assert.All(Enumerable.Range(0, 10), i =>
        {
            Assert.Equal(piece, F(row.ToString(CultureInfo.InvariantCulture), 97 + 6 * i).ToString(CultureInfo.InvariantCulture));
            Assert.All(Enumerable.Range(1, 5), n => Assert.Equal(0, F(row.ToString(CultureInfo.InvariantCulture), 97 + 6 * i + n)));
        });
        var shot = Pieces(id);
        Assert.Equal((piece, 10, 0f, 0f, 0f), (shot.Projectile.Id, shot.Count, shot.Right, shot.Forward, shot.AngleDegrees));
        Assert.Equal(0, F(piece, 142));
        Assert.Null(shot.Projectile.Fragments);
        Assert.Null(shot.Projectile.Ammo);
    }

    // ---- Where it bursts ----------------------------------------------------------------------------------------------

    /// <summary>Ten pieces of the right kind that belong to the pilot, start together and fly at their own speed.</summary>
    private static void AssertTen(ProjectileState[] pieces, string id)
    {
        var piece = Pieces(id).Projectile;
        Assert.Equal(10, pieces.Length);
        Assert.Single(pieces.Select(p => p.Position).Distinct());
        Assert.All(pieces, p =>
        {
            Assert.Equal((piece.Id, Me, 0, false, piece.Bounces), (p.WeaponId, p.OwnerShipId, p.AgeTicks, p.IsArmed, p.BouncesLeft));
            Assert.Equal(piece.MuzzleVelocity, p.Velocity.Length(), 0.01f);
        });
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void ItBurstsOnAShip(string id)
    {
        var world = World(Weapon(id), At(200, 200), targets: [Target("t", 600, 200)]);
        var pieces = Burst(world, id);
        AssertTen(pieces, id);
        Assert.Equal(600 - HullRadius - 3, pieces[0].Position.X, 0.1f);
        Assert.Equal(500 - Weapon(id).Damage, world.Targets[0].Hull, 0.001f);
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void ItBurstsOnAStructure(string id)
    {
        var kind = new DefenseSatelliteDefinition("410", "GunSat", 50, 36, 1, 1, 15, 5, 90, 0, 0, 5, true, null);
        var spawn = new DefenseSatelliteSpawnDefinition("93", "Sat", 1, 600, 200, 0, 0, 600_000, 600_000, MaxInArea: 1);
        var world = World(Weapon(id), At(200, 200), satellites: new DefenseSatelliteCatalog(kind, [spawn], 7));
        var pieces = Burst(world, id);
        AssertTen(pieces, id);
        Assert.Equal(600 - 36 - 3, pieces[0].Position.X, 0.1f);
        Assert.Equal(50 - Weapon(id).Damage, Assert.Single(world.DefenseSatellites).Hull, 0.001f);
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void ItBurstsOnARock(string id)
    {
        var world = World(Weapon(id), At(200, 200), rocks: [new AsteroidDefinition { Id = "rock", X = 600, Y = 200, Radius = 40 }]);
        var pieces = Burst(world, id);
        AssertTen(pieces, id);
        Assert.Equal(600 - 40 - 3, pieces[0].Position.X, 0.1f);
        world.Tick(default);
        // The rock throws back the pieces that head into it, and none is lost in it.
        Assert.Equal(10, world.Projectiles.Count);
        Assert.All(world.Projectiles, p => Assert.True(Vector2.Distance(p.Position, new Vector2(600, 200)) > 43));
        Assert.Contains(world.Projectiles, p => p.BouncesLeft == Pieces(id).Projectile.Bounces - 1);
    }

    [Theory]
    [InlineData(Launcher, 350)]
    [InlineData(Bomb, 200)]
    public void ItBurstsWhenItsTwentySecondsRunOut(string id, float speed)
    {
        var world = World(Weapon(id), At(200, 200));
        world.Tick(Fire); // the shot moves on this tick already
        for (var i = 0; i < 1198; i++) world.Tick(default);
        Assert.Equal(id, Assert.Single(world.Projectiles).WeaponId);
        world.Tick(default);
        AssertTen(world.Projectiles.ToArray(), id);
        Assert.Equal(200 + HullRadius + 3 + 1 + speed * 20, world.Projectiles[0].Position.X, 1f);
    }

    [Fact]
    public void AnEnergyBombThatStandsStillBurstsToo()
    {
        // The bomb keeps the whole speed of its ship, so one fired from a ship that flies backwards at 200 px/s hangs where it was fired.
        var world = World(Weapon(Bomb) with { LifetimeSeconds = 1 }, At(5000, 200, vx: -200));
        world.Tick(Fire);
        var bomb = Assert.Single(world.Projectiles);
        if (bomb.Velocity != Vector2.Zero) // the hull's drag took a little off first: match it exactly
        {
            world = World(Weapon(Bomb) with { LifetimeSeconds = 1, MuzzleVelocity = -world.Player.Velocity.X }, At(5000, 200, vx: -200));
            world.Tick(Fire);
            Assert.Equal(Vector2.Zero, Assert.Single(world.Projectiles).Velocity);
        }
        for (var i = 0; i < 59; i++) world.Tick(default);
        AssertTen(world.Projectiles.ToArray(), Bomb);
    }

    [Fact]
    public void TheMissileIsArmedAfterHalfASecond_AndTheBombAtOnce()
    {
        // The target's near side is 100 px ahead: the missile passes it in 0.3 s, unarmed, and the bomb hits it.
        var missile = World(Weapon(Launcher), At(200, 200), targets: [Target("t", 280, 200)]);
        missile.Tick(Fire);
        for (var i = 0; i < 60; i++) missile.Tick(default);
        Assert.Equal((500f, Launcher), (missile.Targets[0].Hull, Assert.Single(missile.Projectiles).WeaponId));
        var bomb = World(Weapon(Bomb), At(200, 200), targets: [Target("t", 280, 200)]);
        AssertTen(Burst(bomb, Bomb, 60), Bomb);
        Assert.Equal(495, bomb.Targets[0].Hull, 0.001f);
    }

    // ---- The pieces ---------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void PiecesTakeNoSpeedFromTheirCarrierOrShip(string id)
    {
        var world = World(Weapon(id), At(200, 200, vx: 300), targets: [Target("t", 900, 200)]);
        AssertTen(Burst(world, id), id);
    }

    [Fact]
    public void APieceThatInheritsSpeedTakesItFromTheShotThatBurst()
    {
        // NEW rule. Neither original piece inherits, so this one is a Shard Piece with f[94] = 1000 and no scatter.
        var shard = Pieces(Launcher).Projectile with { InheritsShipVelocity = true, InheritedVelocityShare = null, Spread = null };
        var world = World(Weapon(Launcher) with { LifetimeSeconds = 1, Fragments = [new WeaponShot(shard)] }, At(200, 200, 0, 0, 300));
        world.Tick(Fire);
        var carrier = Assert.Single(world.Projectiles).Velocity;
        Assert.True(carrier.Y > 100); // 55% of the ship's own speed
        for (var i = 0; i < 59; i++) world.Tick(default);
        var piece = Assert.Single(world.Projectiles);
        Assert.Equal(Shard, piece.WeaponId);
        Assert.Equal(carrier.X + shard.MuzzleVelocity, piece.Velocity.X, 0.01f); // its own 200 px/s along the shot's own course
        Assert.Equal(carrier.Y, piece.Velocity.Y, 0.01f);
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void PiecesScatterEvenlyFrom0To359Degrees_AndOnlyTheShotIdDecides(string id)
    {
        // Sixty bursts in one world, straight up, on the same target: 600 pieces.
        var angles = new List<float>();
        var hashes = new List<Vector2>();
        for (var run = 0; run < 2; run++)
        {
            var world = World(Weapon(id) with { Ammo = null, EnergyCost = 0 }, At(200, 700, -90), targets: [Target("t", 200, 400, 1e6f)]);
            for (var tick = 0; tick < 60 * 90; tick++)
            {
                world.Tick(Fire);
                foreach (var p in world.Projectiles.Where(p => p.AgeTicks == 0 && p.WeaponId != id))
                    if (run == 0)
                    {
                        hashes.Add(p.Velocity);
                        angles.Add((Degrees(p.Velocity) + 90 + 720) % 360);
                    }
                    else
                    {
                        Assert.Equal(hashes[0], p.Velocity);
                        hashes.RemoveAt(0);
                    }
            }
        }
        Assert.Empty(hashes);
        Assert.True(angles.Count >= 500);
        Assert.All(angles, a => Assert.True(a is < 359.01f or > 359.99f, $"{a} degrees from the carrier's course.")); // 0 to 359
        for (var quarter = 0; quarter < 4; quarter++)
            Assert.InRange(angles.Count(a => (int)(a / 90) == quarter) / (float)angles.Count, 0.19f, 0.31f);
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void PiecesCostNothing(string id)
    {
        var world = World(Weapon(id), At(200, 200), targets: [Target("t", 600, 200)]);
        world.Tick(Fire);
        var (energy, rounds) = (world.Player.Energy, world.Cargo.Quantity(Missiles));
        Assert.Equal((100_000 - Weapon(id).EnergyCost, id == Launcher ? 11 : 12), (energy, rounds));
        for (var i = 0; i < 200; i++) world.Tick(default);
        Assert.Contains(world.Projectiles, p => p.WeaponId != id);
        Assert.Equal((rounds, 1L), (world.Cargo.Quantity(Missiles), world.ShotsFired));
        Assert.True(world.Player.Energy >= energy);
    }

    [Theory]
    [InlineData(Launcher, 7)]
    [InlineData(Bomb, 5.5f)]
    public void PiecesVanishWithoutABlastWhenTheirLifeRunsOut(string id, float seconds)
    {
        var world = World(Weapon(id) with { LifetimeSeconds = 1 }, At(200, 200));
        AssertTen(Burst(world, id), id);
        for (var i = 0; i < (int)(seconds * 60) - 1; i++) world.Tick(default);
        Assert.Equal(10, world.Projectiles.Count);
        world.Tick(default);
        Assert.Empty(world.Projectiles);
    }

    [Theory]
    [InlineData(Launcher, 20)]
    [InlineData(Bomb, 10)]
    public void PiecesBounceTheirOwnNumberOfTimesAtFullSpeed_AndGoOffOnTheNextWall(string id, int bounces)
    {
        // A closed room of 10 x 10 tiles around the burst; the carrier's life ends in its middle.
        var world = World(Weapon(id) with { LifetimeSeconds = 0.1f }, At(480, 480), Map(60, (x, y) => x is >= 25 and < 35 && y is >= 25 and < 35 ? 0 : SectorMap.BlockedBit));
        AssertTen(Burst(world, id), id);
        var last = world.Projectiles.ToDictionary(p => p.Id, p => (p.BouncesLeft, p.AgeTicks));
        for (var i = 0; i < 420; i++)
        {
            world.Tick(default);
            foreach (var p in world.Projectiles)
            {
                Assert.Equal(Pieces(id).Projectile.MuzzleVelocity, p.Velocity.Length(), 0.01f);
                Assert.True(p.Position.X is > 400 and < 560 && p.Position.Y is > 400 and < 560, $"A piece left the room at {p.Position}.");
                Assert.True(last[p.Id].BouncesLeft - p.BouncesLeft is 0 or 1);
            }
            // A piece ends only with its bounces used up or its life at an end.
            foreach (var gone in last.Keys.Except(world.Projectiles.Select(p => p.Id)).ToArray())
            {
                Assert.True(last[gone].BouncesLeft == 0 || last[gone].AgeTicks == (int)(Pieces(id).Projectile.LifetimeSeconds * 60) - 1);
                last.Remove(gone);
            }
            foreach (var p in world.Projectiles) last[p.Id] = (p.BouncesLeft, p.AgeTicks);
        }
        Assert.Empty(world.Projectiles);
        Assert.InRange(bounces, 10, 20);
    }

    [Theory]
    [InlineData(Launcher, Shard)]
    [InlineData(Bomb, Schrap)]
    public void AKillByAPieceIsThePilots(string id, string piece)
    {
        // Fragile targets stand in a ring 150 px from the point where the carrier's life ends, outside its blast.
        var targets = Enumerable.Range(0, 16).Select(i => (i, a: i * MathF.Tau / 16)).Select(t => Target($"t{t.i}", 1000 + 150 * MathF.Cos(t.a), 1000 + 150 * MathF.Sin(t.a), hull: 1)).ToArray();
        var carrier = Weapon(id) with { LifetimeSeconds = 0.1f, ArmSeconds = null };
        var world = World(carrier, At(1000 - HullRadius - 4 - carrier.MuzzleVelocity * 0.1f, 1000), targets: targets);
        AssertTen(Burst(world, id), id);
        Assert.Empty(world.Kills);
        for (var i = 0; i < 60; i++) world.Tick(default);
        Assert.NotEmpty(world.Kills);
        Assert.All(world.Kills, k => Assert.Equal(Me, k.KillerShipId));
        Assert.All(world.Targets.Where(t => t.IsDestroyed), t => Assert.Equal((Me, piece), (t.DestroyedByShipId, t.LastDamageWeaponId)));
        Assert.Equal(world.Kills.Count, world.DestroyedTargets);
    }

    // ---- Who is hurt --------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void TheCarriersBlastHurtsItsOwnShip_AndItsPiecesNeverDo(string id)
    {
        // The wall's face is 48 px ahead of the ship, so 27 px from its edge. The room keeps the pieces flying round the ship.
        var world = World(Weapon(id), At(480, 480), Map(60, (x, y) => x is >= 27 and < 33 && y is >= 27 and < 33 ? 0 : SectorMap.BlockedBit));
        AssertTen(Burst(world, id), id);
        var hull = 1000 - WeaponBlast.At(48 - HullRadius, 100, Weapon(id).Damage, 3);
        Assert.Equal(hull, world.Player.Hull, 0.01f);
        for (var i = 0; i < 420; i++) world.Tick(default);
        Assert.Empty(world.Projectiles);
        Assert.Equal(hull, world.Player.Hull, 0.01f);
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void AShipBesideTheBurstTakesTheCarriersFalloff_AndThenMaybePieces(string id)
    {
        var w = Weapon(id);
        var world = World(w, At(200, 200), targets: [Target("struck", 600, 200), Target("beside", 576, 271), Target("far", 576, 322)]);
        Burst(world, id);
        Assert.Equal(500 - WeaponBlast.At(50, 100, w.Damage, 3), world.Targets[1].Hull, 0.05f); // 50 px from its edge
        Assert.Equal(500, world.Targets[2].Hull); // 101 px
        for (var n = 0; n < 420; n++) world.Tick(default); // the first pieces are gone and the weapon is ready again
        var hit = 0;
        for (var i = 0; i < 11; i++) // the other eleven rounds: some bursts throw a piece at it
        {
            var before = world.Targets[1].Hull;
            for (var n = 0; n < 90; n++) world.Tick(n == 0 ? Fire : default);
            for (var n = 0; n < 400; n++) world.Tick(default);
            var pieces = before - world.Targets[1].Hull - WeaponBlast.At(50, 100, w.Damage, 3);
            Assert.Equal(i + 2, world.ShotsFired);
            if (pieces > 0.5f) hit++;
        }
        Assert.InRange(hit, 1, 11);
    }

    [Fact]
    public void AShieldedShipIsOnlyDrained()
    {
        var world = World(Weapon(Launcher), At(200, 200), targets: [Target("t", 600, 200, 500, 10_000)]);
        Burst(world, Launcher);
        Assert.Equal((500f, 10_000f - 550), (world.Targets[0].Hull, world.Targets[0].Shield));
    }

    /// <summary>
    /// The pieces start at the struck ship's edge and are unarmed for 12 ticks. A Shard Piece is then 40 px in, still inside an original
    /// hull (24 + 24 px across with the piece's own radius) when it flew within acos(40/48) = 33.6 degrees of its centre, and hits it from
    /// inside. A ClusterSchrap is 50 px in and has left it. No other piece touches the struck ship while it lies still.
    /// </summary>
    [Theory]
    [InlineData(Launcher, 33.6f)]
    [InlineData(Bomb, 0)]
    public void PiecesThroughTheStruckShipHitItOnlyIfTheyAreStillInsideWhenTheyArm(string id, float halfAngle)
    {
        var expected = 0;
        for (var run = 0; run < 12; run++)
        {
            var world = World(Weapon(id) with { Ammo = null, EnergyCost = 0 }, At(200, 200), targets: [Target("t", 600, 200)]);
            // Move on to other shot ids by firing into the void first.
            for (var i = 0; i < run; i++) typeof(WorldSimulation).GetField("_nextProjectileId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(world, (long)run * 11);
            var pieces = Burst(world, id);
            var through = pieces.Count(p => MathF.Abs(Degrees(p.Velocity)) < halfAngle);
            expected += through;
            var hull = world.Targets[0].Hull;
            for (var i = 0; i < 12; i++) world.Tick(default);
            Assert.Equal((10, hull), (world.Projectiles.Count, world.Targets[0].Hull)); // all still unarmed
            for (var i = 0; i < 400; i++) world.Tick(default);
            var (damage, outer) = (Pieces(id).Projectile.Damage, Pieces(id).Projectile.Blast!.HullOuter);
            Assert.Equal(hull - through * damage, world.Targets[0].Hull, 0.01f);
            Assert.True(outer < damage);
        }
        Assert.Equal(halfAngle > 0, expected > 0);
    }

    // ---- Walls and terrain --------------------------------------------------------------------------------------------

    /// <summary>Fires at a wall from many angles, near the origin and at the far end of a map as wide as Rogue's, and follows every piece.</summary>
    [Theory]
    [InlineData(Launcher, 200)]
    [InlineData(Bomb, 200)]
    [InlineData(Launcher, 1990)]
    [InlineData(Bomb, 1990)]
    public void ABurstAgainstAWallLeavesNoPieceInsideOrBehindIt(string id, int size)
    {
        var wall = size - 20;
        var face = wall * SectorMap.TileSize;
        var map = Map(size, (x, _) => x == wall ? SectorMap.BlockedBit : 0); // one tile thick
        for (var degrees = -88; degrees <= 88; degrees += 2)
        {
            var world = World(Weapon(id), At(face - 30, face / 2, degrees), map);
            var pieces = Burst(world, id);
            AssertTen(pieces, id);
            Assert.InRange(face - pieces[0].Position.X, 0, 0.2f); // a grazing shot stops almost on the wall
            Assert.False(map.IsBlocked(pieces[0].Position));
            var into = pieces.Where(p => p.Velocity.X > 2).Select(p => p.Id).ToHashSet();
            for (var i = 0; i < 12; i++) world.Tick(default);
            Assert.Equal(10, world.Projectiles.Count);
            Assert.All(world.Projectiles, p =>
            {
                Assert.True(p.Position.X < face, $"A piece is at {p.Position} after a shot at {degrees} degrees.");
                Assert.True(p.Velocity.X <= 2); // a slower one may not have reached the wall yet
                if (into.Contains(p.Id)) Assert.Equal(Pieces(id).Projectile.Bounces - 1, p.BouncesLeft);
            });
        }
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void ABurstInACornerKeepsItsPiecesInTheOpen(string id)
    {
        var map = Map(200, (x, y) => x >= 100 || y >= 100 ? SectorMap.BlockedBit : 0);
        for (var degrees = 1; degrees < 90; degrees += 4)
        {
            var a = degrees * MathF.PI / 180;
            var world = World(Weapon(id), At(1600 - 60 * MathF.Cos(a), 1600 - 60 * MathF.Sin(a), degrees), map);
            AssertTen(Burst(world, id), id);
            for (var i = 0; i < 30; i++) world.Tick(default);
            Assert.Equal(10, world.Projectiles.Count);
            Assert.All(world.Projectiles, p => Assert.True(p.Position.X < 1600 && p.Position.Y < 1600));
        }
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void AShipWithItsNoseAtAWallBurstsItsShotInFrontOfTheWall(string id)
    {
        // The muzzle is 25 px ahead of the centre, so it lies behind this one-tile wall 5 px away.
        var world = World(Weapon(id), At(1595, 1000), Map(200, (x, _) => x == 100 ? SectorMap.BlockedBit : 0));
        AssertTen(Burst(world, id, 2), id);
        for (var i = 0; i < 30; i++)
        {
            Assert.All(world.Projectiles, p => Assert.True(p.Position.X < 1600));
            Assert.Equal(10, world.Projectiles.Count);
            world.Tick(default);
        }
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void ATerrainThatDeletesShotsLeavesNoPieces(string id)
    {
        var map = Map(200, (x, _) => x >= 60 ? 1 : 0, terrainOneDeletes: true);
        foreach (var degrees in new[] { 0, 30, -75, 85 })
        {
            var world = World(Weapon(id), At(900, 1600, degrees), map);
            Assert.Empty(Burst(world, id));
        }
        // A wall that stands in such a terrain is a wall first.
        var walled = World(Weapon(id), At(900, 1600), Map(200, (x, _) => x >= 60 ? 1 | SectorMap.BlockedBit : 0, terrainOneDeletes: true));
        AssertTen(Burst(walled, id), id);
        // Pieces of a burst beside the terrain that fly into it are deleted; the others fly on.
        var beside = World(Weapon(id), At(500, 1600), map, [Target("t", 940, 1600)]);
        var pieces = Burst(beside, id);
        AssertTen(pieces, id);
        var starts = pieces.Select(p => (p.Id, p.Position.X, Vx: p.Velocity.X)).ToArray();
        for (var i = 0; i < 120; i++) beside.Tick(default);
        Assert.Equal(starts.Where(s => s.X + s.Vx * 2 < 960).Select(s => s.Id), beside.Projectiles.Select(p => p.Id));
        Assert.InRange(beside.Projectiles.Count, 1, 9);
    }

    [Theory]
    [InlineData(Launcher)]
    [InlineData(Bomb)]
    public void ManyBurstsAtOnceStayBounded(string id)
    {
        // Two hundred carriers in one volley, all bursting on the same tick among each other's pieces and in a closed room.
        var volley = Weapon(id) with { Ammo = null, EnergyCost = 0, CooldownSeconds = 60, Shots = Enumerable.Repeat(new WeaponShot(Weapon(id) with { LifetimeSeconds = 0.5f }, Count: 20), 10).ToArray() };
        var world = World(volley, At(1600, 1600), Map(200, (x, y) => x is >= 80 and < 120 && y is >= 80 and < 120 ? 0 : SectorMap.BlockedBit), hull: 1e6f);
        world.Tick(Fire);
        Assert.Equal(200, world.Projectiles.Count);
        var most = 0;
        for (var i = 0; i < 30 + 420; i++)
        {
            world.Tick(default);
            most = Math.Max(most, world.Projectiles.Count);
        }
        Assert.Equal(2000, most);
        Assert.Empty(world.Projectiles);
    }
}
