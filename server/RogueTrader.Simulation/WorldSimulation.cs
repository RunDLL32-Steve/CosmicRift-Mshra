using System.Numerics;
using RogueTrader.GameData;

namespace RogueTrader.Simulation;

/// <summary>Pure C# world authority. One Tick always advances exactly 1/60 of a second.</summary>
public sealed partial class WorldSimulation
{
    public const int TickRate = 60;
    public const float TickDuration = 1f / TickRate;
    /// <summary>Ship id of the local player.</summary>
    public const string PlayerShipId = "player";
    private readonly List<ProjectileState> _projectiles = [];
    private readonly List<ShipState> _joinedShips = [];
    private readonly List<CollectibleState> _collectibles;
    private readonly List<TargetKill> _kills = [];
    private readonly List<CombatEvent> _combatEvents = [];
    private readonly Dictionary<string, (int Team, IWarpRandom Random)> _joinedMeta = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _joinedRespawnAt = new(StringComparer.Ordinal);
    private long _nextProjectileId;
    /// <summary>NEW/provisional: ticks after a joined ship is destroyed before it respawns.</summary>
    public const long JoinedRespawnDelayTicks = 60;

    public GameCatalog Catalog { get; }
    public ShipState Player { get; }
    /// <summary>Ships joined through <see cref="AddJoinedShip"/> (multi-ship sessions), in join order. Separate from <see cref="Player"/>.</summary>
    public IReadOnlyList<ShipState> JoinedShips => _joinedShips.AsReadOnly();
    public IReadOnlyList<ShipState> Targets { get; }
    public IReadOnlyList<AsteroidState> Asteroids { get; }
    public IReadOnlyList<ProjectileState> Projectiles { get; }
    /// <summary>Piles still lying in space: configured catalog order, then mining creation order.</summary>
    public IReadOnlyList<CollectibleState> Collectibles { get; }
    public CargoHold Cargo { get; }
    public long TickNumber { get; private set; }
    public int DestroyedTargets { get; private set; }
    /// <summary>Every target destruction in the order it happened; a target appears at most once per world instance.</summary>
    public IReadOnlyList<TargetKill> Kills => _kills;
    public IReadOnlyList<CombatEvent> CombatEvents => _combatEvents.ToArray();
    /// <summary>How many times the target group has respawned in this world (0 for the first group).</summary>
    public int TargetWave { get; private set; }
    /// <summary>Tick at which the destroyed target group respawns; null while any target is alive or respawn is off.</summary>
    public long? TargetRespawnTick { get; private set; }
    private int TargetRespawnDelayTicks => (int)MathF.Ceiling(Catalog.Sector.TargetRespawnSeconds * TickRate);
    public int AsteroidCollisions { get; private set; }
    /// <summary>Times the player's ship bounced off a blocked map tile (see <see cref="MapCollision"/>).</summary>
    public int WallCollisions { get; private set; }
    /// <summary>The tile map this world is flown on; null for an open practice sector with no walls.</summary>
    public SectorMap? Map { get; }
    public long ShotsFired { get; private set; }
    /// <summary>Ticks on which the player held fire inside a safe zone, where weapons are offline (RT-F065).</summary>
    public long ShotsRefusedInSafeZone { get; private set; }
    /// <summary>Whether the player's ship is in a safe zone (CFG Safety=1): it cannot be damaged and cannot fire.</summary>
    public bool PlayerInSafeZone => IsSafe(Player);

    private bool IsSafe(ShipState ship) => Map?.IsSafeAt(ship.Position) == true;

    /// <param name="cargo">Cargo rules and collectible piles; omitted means no cargo space and no piles.</param>
    /// <param name="initialCargo">Starting contents of the player's hold (for example a persisted inventory).</param>
    /// <param name="map">Walls and terrain; omitted means open space everywhere and drops keep their spawn's own life.</param>
    /// <param name="playerMines">The space mines the player's hull can lay from its hold (RT-F038); omitted means it lays none.</param>
    /// <param name="mineKinds">Other kinds of mine that may still lie in a saved sector.</param>
    /// <param name="structures">The structures pilots can build from kits (RT-F055); omitted means none, and saved ones are not restored.</param>
    public WorldSimulation(GameCatalog catalog, CargoCatalog? cargo = null,
        IEnumerable<KeyValuePair<string, int>>? initialCargo = null, MiningCatalog? mining = null, MineralFieldCatalog? minerals = null,
        SectorMap? map = null, MeteorShowerCatalog? meteors = null,
        DefenseSatelliteCatalog? satellites = null, IReadOnlyList<MineDefinition>? playerMines = null,
        IReadOnlyList<MineDefinition>? mineKinds = null, IReadOnlyList<PlayerStructureDefinition>? structures = null,
        IReadOnlyList<NpcShipSlot>? npcShips = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        SetNpcShips(npcShips, catalog.Sector);
        Catalog = catalog;
        Map = map;
        cargo ??= new CargoCatalog(0, []);
        Cargo = new CargoHold(cargo, initialCargo);
        _playerMines = ValidateMines(playerMines ?? [], cargo);
        _mineKinds = ValidateMines(_playerMines.Concat(mineKinds ?? []), cargo);
        _structures = ValidateStructures(structures, cargo);
        _collectibles = cargo.Collectibles.Select(spawn => new CollectibleState(spawn)).ToList();
        Collectibles = _collectibles.AsReadOnly();
        var spawn = catalog.Sector.PlayerSpawn;
        Player = new ShipState(PlayerShipId, catalog.Ship, catalog.Weapon, new Vector2(spawn.X, spawn.Y), spawn.Heading)
        {
            Velocity = ShipMotion.ClampSpeed(new Vector2(spawn.VelocityX, spawn.VelocityY), catalog.Ship.Physics.MaximumSpeed)
        };
        Targets = Array.AsReadOnly(catalog.Sector.Targets.Select(target => new ShipState(
            target.Id, catalog.Ship with
            {
                Radius = target.Radius,
                Defense = new ShipDefense { MaximumHull = target.Hull, MaximumShield = target.Shield, Armor = target.Armor }
            }, catalog.Weapon, new Vector2(target.X, target.Y), target.Heading)).ToArray());
        Asteroids = Array.AsReadOnly(catalog.Sector.Asteroids.Select(asteroid => new AsteroidState(asteroid)).ToArray());
        Projectiles = _projectiles.AsReadOnly();
        foreach (var pile in _collectibles) _collectibleIds.Add(pile.Id);
        if (mining is not null) ValidateMining(mining, cargo);
        _miningEquipment = mining?.Equipment;
        _mineralSpawns = CreateMineralSpawns(minerals, cargo);
        _mineralRandom = minerals?.Seed ?? 0;
        if (meteors is not null && meteors.Spawns.Count > 0)
        {
            _shower = meteors.Shower;
            _meteorSpawns = meteors.Spawns.Select(s => new MeteorSpawnState(s)).ToArray();
            _meteorRandom = meteors.Seed;
        }
        if (satellites is not null && satellites.Spawns.Count > 0)
        {
            _satellite = satellites.Satellite;
            _satelliteSpawns = satellites.Spawns.Select(s => new SatelliteSpawnState(s, satellites.KindOf(s))).ToArray();
            _satelliteRandom = satellites.Seed;
        }
        RestartStillClock();
    }

    public void Tick(ShipInput input)
    {
        TickNumber++;
        _shotEvents.Clear();
        if (TargetRespawnTick is { } respawnAt && TickNumber >= respawnAt) RespawnTargets();
        StepMineralSpawns();
        StepMeteorShowers();
        StepDefenseSatellites();
        if (!PlayerOutOfGame)
        {
            var previous = Player.Position;
            var shotsBefore = ShotsFired;
            var minesBefore = MinesLaid;
            var engagedHyper = MovePlayer(Allowed(input));
            CollectPickups(previous);
            // Existing swept pickups precede extraction; new drops use only the current position.
            if (input.Mine && TryMine()) CollectPickups(Player.Position);
            ShipMotion.Recharge(Player, Map, engagedHyper, stopped: TickNumber < Player.RechargeOffUntil);
            if (input.Fire && TryFire(Player, Player.Weapon, Player.NextFireTick, Player.GunClip, consumePlayerAmmo: true) is { } nextShot) Player.NextFireTick = nextShot;
            if (input.Bomb && Player.Bomb is { } bomb && TryFire(Player, bomb, Player.NextBombTick, Player.BombClip, consumePlayerAmmo: true) is { } nextBomb) Player.NextBombTick = nextBomb;
            if (input.Missile && Player.Missile is { } missile && TryFire(Player, missile, Player.NextMissileTick, Player.MissileClip, consumePlayerAmmo: true) is { } nextMissile) Player.NextMissileTick = nextMissile;
            if (input.Defense && Player.Defense is { } defense && TryFire(Player, defense, Player.NextDefenseTick, Player.DefenseClip, consumePlayerAmmo: true) is { } nextDefense) Player.NextDefenseTick = nextDefense;
            if (input.LayMine) TryLayMine();
            // Laying a mine is an item use, which the emulator counts as activity like a shot.
            TrackPlayerStillness(fired: ShotsFired != shotsBefore || MinesLaid != minesBefore);
        }
        if (_npcShips.Count > 0) StepNpcShips();
        MoveProjectiles();
        StepMines();
        if (_ammoUsed.Count > 0 && TickNumber >= _ammoRecordTick) RecordAmmoUse();
    }

    /// <summary>Creates a joined ship at rest at full hull/shield/energy using the catalog ship and weapon (NEW/provisional, M3-04).</summary>
    public ShipState AddJoinedShip(string id, Vector2 position, float heading, int team = 0, IWarpRandom? warpRandom = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id == PlayerShipId) throw new ArgumentException($"Joined ship id '{id}' is reserved for the player.", nameof(id));
        if (_joinedMeta.ContainsKey(id)) throw new ArgumentException($"Joined ship id '{id}' is already in use.", nameof(id));
        var ship = new ShipState(id, Catalog.Ship, Catalog.Weapon, position, heading);
        _joinedShips.Add(ship);
        _joinedMeta[id] = (team, warpRandom ?? new SeededWarpRandom(0));
        return ship;
    }

    private void RespawnJoinedShips()
    {
        foreach (var id in _joinedRespawnAt.Keys.ToArray())
            if (TickNumber >= _joinedRespawnAt[id])
            {
                _joinedRespawnAt.Remove(id);
                var ship = _joinedShips.FirstOrDefault(s => s.Id == id);
                if (ship is null || !ship.IsDestroyed) continue;
                var (team, random) = _joinedMeta.GetValueOrDefault(id, (0, new SeededWarpRandom(0)));
                var fallback = Catalog.Sector.SpawnOf(team);
                var spawn = fallback;
                if (Map is not null)
                    if (new WarpResolver(Map, random).Resolve(Map.RespawnWarpGroup, new WarpContext { Team = team, ArenaPlayerCount = _joinedShips.Count }) is { } result)
                        spawn = fallback with { X = result.Position.X, Y = result.Position.Y };
                var killer = ship.DestroyedByShipId ?? ""; var weapon = ship.LastDamageWeaponId ?? ""; var dtype = ship.LastDamageType;
                ship.Revive(new Vector2(spawn.X, spawn.Y), spawn.Heading);
                _combatEvents.Add(new CombatEvent(CombatEventKind.Respawn, ship.Id, killer, weapon, dtype, TickNumber, 0));
            }
    }

    /// <summary>Advances one tick for joined ships only (inputs aligned with <see cref="JoinedShips"/>); shared projectile stepping included. Does not move <see cref="Player"/>.</summary>
    public void TickJoined(IReadOnlyList<ShipInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        if (inputs.Count != _joinedShips.Count) throw new ArgumentException("One input per joined ship, in join order.", nameof(inputs));
        TickNumber++;
        _shotEvents.Clear();
        RespawnJoinedShips();
        for (var i = 0; i < _joinedShips.Count; i++)
        {
            var ship = _joinedShips[i];
            if (ship.IsDestroyed) continue;
            var (_, _, engagedHyper) = ShipMotion.Step(ship, Asteroids, Map, inputs[i]);
            ShipMotion.Recharge(ship, Map, engagedHyper, stopped: TickNumber < ship.RechargeOffUntil);
            if (inputs[i].Fire && TryFire(ship, ship.Weapon, ship.NextFireTick, ship.GunClip, consumePlayerAmmo: false) is { } next)
                ship.NextFireTick = next;
        }
        MoveProjectiles();
        StepMines();
        if (_ammoUsed.Count > 0 && TickNumber >= _ammoRecordTick) RecordAmmoUse();
    }

    /// <summary>
    /// Restores player hull after an authoritative repair purchase, clamped to the hull maximum. Returns the hull actually
    /// restored. A destroyed ship is not revived (reset handles that). The amount comes from the caller because the original
    /// repair amount/unit is undecoded (RT-F047).
    /// </summary>
    public float RepairPlayerHull(float hullPoints)
    {
        if (!float.IsFinite(hullPoints) || hullPoints < 0)
            throw new ArgumentOutOfRangeException(nameof(hullPoints), "Repair amount must be finite and non-negative.");
        if (Player.IsDestroyed) return 0;
        var before = Player.Hull;
        Player.Hull = MathF.Min(Player.Definition.Defense.MaximumHull, before + hullPoints);
        return Player.Hull - before;
    }

    /// <summary>
    /// Takes hull points from the player's ship, never below zero; the ship is destroyed at zero. Returns the hull actually
    /// removed. This direct hook ignores safe zones (acceptance checks use it at a dock); hazards that call it must check
    /// <see cref="PlayerInSafeZone"/> first, as shots do. Nothing in the practice sector damages the player yet, so this is the entry point for hazards, enemy fire and
    /// acceptance checks of the destruction rule (Steve, Nov 3 2026).
    /// </summary>
    public float DamagePlayer(float hullPoints)
    {
        if (!float.IsFinite(hullPoints) || hullPoints < 0)
            throw new ArgumentOutOfRangeException(nameof(hullPoints), "Damage must be finite and non-negative.");
        if (PlayerIsSpectator) return 0; // a spectator's ship is out of the game
        var before = Player.Hull;
        Player.Hull = MathF.Max(0, before - hullPoints);
        return before - Player.Hull;
    }

    /// <summary>
    /// Places the player as a saved ship condition describes, at rest. Hull is clamped to the hull maximum. A saved hull of zero
    /// (a ship saved while destroyed) is not restored: the caller keeps the fresh spawn instead (NEW/provisional rule). On a map,
    /// a saved position on a wall or outside the map keeps the ship where it is (the spawn) but still restores its heading and
    /// hull, so a stale position can never repair the ship for free.
    /// </summary>
    public bool RestorePlayer(Vector2 position, float heading, float hull)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(heading) || !float.IsFinite(hull) || hull <= 0)
            return false;
        if (Map is null || !Map.IsBlocked(position)) Player.Position = position;
        Player.Heading = MathF.IEEERemainder(heading, MathF.Tau);
        Player.Velocity = Vector2.Zero;
        Player.Hull = MathF.Min(Player.Definition.Defense.MaximumHull, hull);
        RestartStillClock(); // a placement is a warp, which restarts the dock clock (see ContinuePlayerStillness)
        return true;
    }

    /// <summary>
    /// Swaps the player's ship statistics in place (for example after an upgrade is installed or a profile reload): position,
    /// velocity, heading and world state are untouched; hull, shield and energy keep their values clamped to the new maxima;
    /// a destroyed ship stays destroyed. The radius must not change, so collision contacts stay valid.
    /// </summary>
    public void ApplyPlayerDefinition(ShipDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (definition.Radius != Player.Definition.Radius)
            throw new ArgumentException("A replacement ship definition must keep the same radius.", nameof(definition));
        Player.Definition = definition;
        Player.Hull = MathF.Min(Player.Hull, definition.Defense.MaximumHull);
        Player.Shield = MathF.Min(Player.Shield, definition.Defense.MaximumShield);
        Player.Energy = MathF.Min(Player.Energy, definition.Reactor.MaximumEnergy);
    }

    /// <summary>
    /// Fits another gun to the player's ship in place (after a purchase or a profile reload). Shots already in flight keep the
    /// weapon they were fired from, and the delay after the last shot still has to run out. The slot's clip stays as far spent as it was,
    /// so changing the weapon never refills it early (NEW).
    /// </summary>
    public void ApplyPlayerWeapon(WeaponDefinition weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        Player.Weapon = weapon;
    }

    /// <summary>Fits a bomb projector to the player's ship in place, or takes it off (null).</summary>
    public void ApplyPlayerBomb(WeaponDefinition? bomb)
    {
        Player.Bomb = bomb;
    }

    /// <summary>Fits a missile launcher to the player's ship in place, or takes it off (null).</summary>
    public void ApplyPlayerMissile(WeaponDefinition? launcher)
    {
        Player.Missile = launcher;
    }

    /// <summary>Fits a defensive weapon to the player's ship in place, or takes it off (null).</summary>
    public void ApplyPlayerDefense(WeaponDefinition? weapon)
    {
        Player.Defense = weapon;
    }

    // NEW practice-range rule: the whole group comes back together, at its configured positions, as the next wave.
    private void RespawnTargets()
    {
        for (var i = 0; i < Targets.Count; i++)
        {
            var definition = Catalog.Sector.Targets[i];
            Targets[i].Revive(new Vector2(definition.X, definition.Y), definition.Heading);
        }
        TargetWave++;
        TargetRespawnTick = null;
    }

    /// <summary>
    /// Counts time that passes while the world is not ticking (the player is docked, paused or in the inspector, or the game
    /// was closed) toward a pending target-group respawn and toward the mineral spawn timers, so both run on real elapsed time
    /// (owner rules, November 1 and 2, 2026), and toward the 60-second dock clock (<see cref="PlayerStillTicks"/>). Mineral spawns place the piles that fall due in that time; nothing else moves
    /// and <see cref="TickNumber"/> does not change. The group respawns at once if its delay has run out.
    /// </summary>
    public void ElapseWithoutTicking(int ticks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        if (ticks == 0) return;
        ElapseMineralSpawns(ticks);
        ElapseMeteorShowers(ticks);
        ElapseDefenseSatellites(ticks);
        ElapseMines(ticks);
        ElapseStillness(ticks); // the dock clock runs while paused, docked or away too
        if (TargetRespawnTick is not { } respawnAt) return;
        TargetRespawnTick = respawnAt - ticks;
        if (TargetRespawnTick <= TickNumber) RespawnTargets();
    }

    /// <summary>
    /// Carries the target group's state (hull, shield, destroyed state, wave and the time left on a pending respawn) over from
    /// another world of the same sector, so rebuilding the world, for example on a sector reset, cannot bring destroyed targets
    /// back early. Kill records are not copied; they belong to the world that produced them.
    /// </summary>
    public void CarryTargetsFrom(WorldSimulation previous)
    {
        ArgumentNullException.ThrowIfNull(previous);
        if (previous.Catalog.Sector.Id != Catalog.Sector.Id || previous.Targets.Count != Targets.Count)
            throw new ArgumentException("Targets can only be carried between worlds of the same sector.", nameof(previous));
        for (var i = 0; i < Targets.Count; i++)
        {
            var from = previous.Targets[i];
            var to = Targets[i];
            if (from.Id != to.Id) throw new ArgumentException("Targets can only be carried between worlds of the same sector.", nameof(previous));
            to.Hull = from.Hull;
            to.Shield = from.Shield;
            to.LastDamagedByShipId = from.LastDamagedByShipId;
            to.DestroyedByShipId = from.DestroyedByShipId;
            to.LastDamageWeaponId = from.LastDamageWeaponId;
        }
        TargetWave = previous.TargetWave;
        TargetRespawnTick = previous.TargetRespawnTick is { } at ? TickNumber + Math.Max(1, at - previous.TickNumber) : null;
    }

    private ShipHyper? MovePlayer(ShipInput input)
    {
        var (asteroidHits, hitWall, engagedHyper) = ShipMotion.Step(Player, Asteroids, Map, input);
        AsteroidCollisions += asteroidHits;
        if (hitWall) WallCollisions++;
        return engagedHyper;
    }

    /// <summary>The fraction of its speed a ship keeps over one tick in a terrain with this friction (the emulator's formula).</summary>
    public static float TerrainSpeedRetainedPerTick(ShipTerrainFlight flight)
    {
        ArgumentNullException.ThrowIfNull(flight);
        return 1 - flight.FrictionPerTenMilliseconds * (TickDuration * 1000 / 10);
    }

    // Piles are visited in catalog order and the swept ship path catches piles passed between ticks. A pile the hold cannot
    // fully take keeps its remainder, so units on the ground plus units in the hold never change.
    private void CollectPickups(Vector2 previous)
    {
        for (var index = 0; index < _collectibles.Count;)
        {
            var pile = _collectibles[index];
            if (CanCollect(pile) && CircleCollision.Sweep(previous, Player.Position, pile.Position, Player.Radius + pile.Radius, out _))
            {
                var accepted = Cargo.Add(pile.ItemId, pile.Quantity).Accepted;
                pile.Quantity -= accepted;
                RecordPickup(pile, accepted);
            }
            if (pile.Quantity == 0)
                _collectibles.RemoveAt(index);
            else
                index++;
        }
    }

    /// <summary>
    /// Fires <paramref name="weapon"/> from <paramref name="ship"/> and returns the first tick it may fire again; null when it does
    /// not fire. <paramref name="consumePlayerAmmo"/> draws an ammo weapon's rounds from the player's hold; NPC ships have no hold
    /// in this slice, so their shots use energy only (NEW/provisional).
    /// </summary>
    private long? TryFire(ShipState ship, WeaponDefinition weapon, long readyTick, ClipState clip, bool consumePlayerAmmo)
    {
        if (TickNumber < readyTick || ship.Energy < weapon.EnergyCost || TickNumber < ship.FireOffUntil || !clip.HasShot(weapon.Clip, TickNumber))
            return null;
        if (IsSafe(ship))
        {
            if (ReferenceEquals(ship, Player)) ShotsRefusedInSafeZone++;
            return null;
        }
        if (weapon.Ammo is { } ammo && consumePlayerAmmo && !TryUseAmmo(ammo)) return null;
        ship.Energy -= weapon.EnergyCost;
        clip.Spend(weapon.Clip, TickNumber);
        // With the nose at a wall the muzzle lies inside it: the shot starts in front of the wall, so it bounces or bursts on the near side.
        var position = InFrontOfWall(ship.Position, Direction(ship.Heading) * (ship.Radius + weapon.ProjectileRadius + 1));
        if (weapon.Shots is { } shots)
            Launch(_projectiles, shots, ship.Id, position, ship.Heading, ship.Velocity, ship.Position);
        else
            Launch(_projectiles, weapon, ship.Id, position, ship.Heading, ship.Velocity);
        ShotsFired++;
        Report(ShotEventKind.Fired, weapon.Id, position);
        return TickNumber + Math.Max(1, (int)MathF.Ceiling(weapon.CooldownSeconds * TickRate));
    }

    private void MoveProjectiles()
    {
        for (var index = 0; index < _projectiles.Count;)
        {
            var projectile = _projectiles[index];
            projectile.Steer();
            var end = projectile.Position + projectile.Velocity * TickDuration;
            var hitFraction = float.PositiveInfinity;
            ShipState? hitShip = null;
            DefenseSatelliteState? hitSatellite = null;
            AsteroidState? hitAsteroid = null;
            var passes = projectile.Weapon.PassesThrough == true;
            var deleted = false; // by a terrain with DeleteLiveWeapons, which it reaches before any wall
            if (Map is not null && MapCollision.SweepProjectile(Map, projectile.Position, end, passes, out var terrainHit))
            {
                hitFraction = terrainHit;
                deleted = passes || !MapCollision.Sweep(Map, projectile.Position, end, out var wallHit) || wallHit > terrainHit;
            }
            foreach (var asteroid in Asteroids)
            {
                if (!passes && CircleCollision.Sweep(projectile.Position, end, asteroid.Position,
                        projectile.Radius + asteroid.Radius, out var fraction) && fraction < hitFraction)
                {
                    hitFraction = fraction;
                    hitAsteroid = asteroid;
                }
            }
            // A ship in a safe zone cannot be hit: the shot flies on through it (RT-F065).
            foreach (var target in Targets)
            {
                // Practice targets are hit by the player's shots only, so a meteor never takes a kill from the player.
                if (projectile.IsArmed && !target.IsDestroyed && projectile.OwnerShipId == Player.Id && !IsSafe(target)
                    && CircleCollision.Sweep(projectile.Position, end, target.Position,
                        projectile.Radius + target.Radius, out var fraction) && fraction < hitFraction)
                {
                    hitFraction = fraction;
                    hitShip = target;
                }
            }
            // The player's shots hit enemy defense satellites.
            if (projectile.IsArmed && SweepSatellites(projectile, end, ref hitFraction) is { } satellite)
            {
                hitSatellite = satellite;
                hitShip = null;
            }
            foreach (var slot in _npcShips)
            {
                var npc = slot.Ship;
                if (projectile.IsArmed && !npc.IsDestroyed && projectile.OwnerShipId != npc.Id && !IsSafe(npc)
                    && CircleCollision.Sweep(projectile.Position, end, npc.Position,
                        projectile.Radius + npc.Radius, out var npcFraction) && npcFraction < hitFraction)
                {
                    hitFraction = npcFraction;
                    hitShip = npc;
                }
            }
            foreach (var joined in _joinedShips)
            {
                if (projectile.IsArmed && _joinedMeta.ContainsKey(projectile.OwnerShipId) && !joined.IsDestroyed && projectile.OwnerShipId != joined.Id && !IsSafe(joined)
                    && CircleCollision.Sweep(projectile.Position, end, joined.Position, projectile.Radius + joined.Radius, out var joinedFraction)
                    && joinedFraction < hitFraction)
                {
                    hitFraction = joinedFraction;
                    hitShip = joined;
                    hitSatellite = null;
                }
            }
            // Meteors, satellite shots (and any shot the player did not fire) hit the player's ship.
            if (projectile.IsArmed && !PlayerOutOfGame && projectile.OwnerShipId != Player.Id && !IsSafe(Player)
                && CircleCollision.Sweep(projectile.Position, end, Player.Position, projectile.Radius + Player.Radius, out var playerHit)
                && playerHit < hitFraction)
            {
                hitFraction = playerHit;
                hitShip = Player;
                hitSatellite = null;
            }
            projectile.AgeTicks++;
            if (float.IsFinite(hitFraction))
            {
                var start = projectile.Position;
                projectile.Position = Vector2.Lerp(start, end, hitFraction);
                if (deleted && hitShip is null && hitSatellite is null && hitAsteroid is null)
                {
                    _projectiles.RemoveAt(index); // it disappears: no blast, no pieces
                    continue;
                }
                if (hitShip is null && hitSatellite is null && TryBounce(projectile, start, end, hitAsteroid))
                {
                    Report(ShotEventKind.Bounced, projectile.WeaponId, projectile.Position);
                    if (projectile.AgeTicks >= projectile.LifetimeTicks) // its time ran out on the bounce
                    {
                        if (projectile.Weapon.ExplodesAtEnd == true) Explode(projectile, null, null);
                        _projectiles.RemoveAt(index);
                        continue;
                    }
                    index++;
                    continue;
                }
                if (hitShip is not null)
                    ApplyDamage(hitShip, projectile.OwnerShipId, projectile.WeaponId, projectile.ShieldDrain, projectile.Damage, projectile.DamageType);
                else if (hitSatellite is not null)
                    DamageSatellite(hitSatellite, projectile.OwnerShipId, projectile.Damage);
                Explode(projectile, hitShip, hitSatellite);
                _projectiles.RemoveAt(index);
            }
            else if (projectile.AgeTicks >= projectile.LifetimeTicks)
            {
                projectile.Position = end;
                if (projectile.Weapon.ExplodesAtEnd == true) Explode(projectile, null, null);
                _projectiles.RemoveAt(index);
            }
            else
            {
                projectile.Position = end;
                index++;
            }
        }
        // What burst this tick starts flying on the next one.
        _projectiles.AddRange(_fragments);
        _fragments.Clear();
    }

    /// <summary>
    /// The blast of a shot that explodes, on every ship it did not strike. The falloff is the emulator's; like it, walls do
    /// not shield a ship, and a weapon with no target filter hurts the ship that fired it too. A ship in a safe zone is never hurt. A shot whose lifetime runs out
    /// has a blast only when it is one that explodes at its end (<see cref="WeaponDefinition.ExplodesAtEnd"/>).
    /// </summary>
    private void ApplyBlast(ProjectileState projectile, WeaponBlast blast, ShipState? struck, DefenseSatelliteState? struckSatellite)
    {
        foreach (var target in Targets.Concat(_npcShips.Select(slot => slot.Ship)).Concat(_joinedShips).Append(Player))
        {
            if (ReferenceEquals(target, struck) || target.IsDestroyed || IsSafe(target)) continue;
            if (ReferenceEquals(target, Player) && PlayerOutOfGame) continue; // a spectator has no ship to hurt
            if (target.Id == projectile.OwnerShipId && !blast.HurtsOwner) continue;
            var distance = MathF.Max(0, Vector2.Distance(projectile.Position, target.Position) - target.Radius);
            if (distance > blast.Reach) continue;
            var damage = WeaponBlast.At(distance, blast.HullRadius, projectile.Damage, blast.HullOuter);
            var drain = projectile.ShieldDrain is { } inner ? WeaponBlast.At(distance, blast.DrainRadius, inner, blast.DrainOuter) : (float?)null;
            if (damage > 0 || drain > 0) ApplyDamage(target, projectile.OwnerShipId, projectile.WeaponId, drain, damage, projectile.DamageType);
        }
        if (projectile.OwnerShipId != Player.Id) return;
        // As with a direct hit, the pilot's own team's satellites are spared and a satellite takes the plain hull damage.
        foreach (var satellite in DefenseSatellites.ToArray())
        {
            if (ReferenceEquals(satellite, struckSatellite) || IsFriendly(satellite)) continue;
            var distance = MathF.Max(0, Vector2.Distance(projectile.Position, satellite.Position) - satellite.Kind.Radius);
            var damage = WeaponBlast.At(distance, blast.HullRadius, projectile.Damage, blast.HullOuter);
            if (damage > 0) DamageSatellite(satellite, projectile.OwnerShipId, damage);
        }
    }

    /// <summary>
    /// One hit from <paramref name="ownerShipId"/>'s weapon. A target destroyed by it is counted as a kill; the player's own
    /// loss is not (it is the ship-destroyed flow, which the caller starts).
    /// </summary>
    private void ApplyDamage(ShipState target, string ownerShipId, string weaponId, float? shieldDrain, float damage, DamageType? damageType)
    {
        if (IsNpcShip(target) && target.IsDestroyed) return; // a destroyed NPC takes no further damage or new killer
        var isJoined = _joinedMeta.ContainsKey(target.Id);
        if (isJoined && !_joinedMeta.ContainsKey(ownerShipId)) return; // joined-ships-only combat: the single-player Player (and other non-joined owners) never damage joined ships
        if (isJoined && target.IsDestroyed) return;
        var wasDestroyed = target.IsDestroyed;
        // Armour stops part of the hull damage by type (RT-F041); the shield drain is untouched (every armour's energy-drain
        // protection, ITM f[62..63], is 0).
        var hullDamage = ShipArmor.HullDamage(damage, damageType, target.Definition.Defense.Armor);
        if (shieldDrain is { } drain)
        {
            // For a ship whose energy is its shield, the shield is energy.
            var (shield, hull) = ShieldRule.Hit(target.ShieldLeft, target.Hull, drain, hullDamage);
            if (target.Definition.Defense.EnergyShield) target.Energy = shield;
            else target.Shield = shield;
            target.Hull = hull;
        }
        else
        {
            var absorbed = MathF.Min(target.Shield, damage);
            target.Shield -= absorbed;
            target.Hull = MathF.Max(0, target.Hull - ShipArmor.HullDamage(damage - absorbed, damageType, target.Definition.Defense.Armor));
        }
        target.LastDamagedByShipId = ownerShipId;
        target.LastDamageWeaponId = weaponId;
        target.LastDamageType = damageType;
        if (isJoined)
        {
            _combatEvents.Add(new CombatEvent(CombatEventKind.Hit, target.Id, ownerShipId, weaponId, damageType, TickNumber, damage));
            if (!wasDestroyed && target.IsDestroyed)
            {
                target.DestroyedByShipId = ownerShipId;
                _joinedRespawnAt[target.Id] = TickNumber + JoinedRespawnDelayTicks;
                _combatEvents.Add(new CombatEvent(CombatEventKind.Kill, target.Id, ownerShipId, weaponId, damageType, TickNumber, damage));
            }
            return;
        }
        if (ReferenceEquals(target, Player))
        {
            // The client records the player's destruction (CommitDestruction); it is not a target kill.
            if (ownerShipId.StartsWith(DefenseSatellitePrefix, StringComparison.Ordinal)) SatelliteHits++;
            else if (ownerShipId.StartsWith(MeteorShowerPrefix, StringComparison.Ordinal)) MeteorHits++;
            return;
        }
        if (IsNpcShip(target))
        {
            if (!wasDestroyed && target.IsDestroyed)
            {
                target.DestroyedByShipId = ownerShipId;
                _npcKills.Add(new NpcKill(target.Id, ownerShipId, TickNumber, _nextNpcKillSequence++));
            }
            return;
        }
        if (target.IsDestroyed)
        {
            target.DestroyedByShipId = ownerShipId;
            DestroyedTargets++;
            _kills.Add(new TargetKill(target.Id, ownerShipId, TickNumber, TargetWave));
            if (TargetRespawnDelayTicks > 0 && Targets.All(t => t.IsDestroyed)) TargetRespawnTick = TickNumber + TargetRespawnDelayTicks;
        }
    }

    private static Vector2 Direction(float heading) => new(MathF.Cos(heading), MathF.Sin(heading));
}


