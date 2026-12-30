using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Protocol;
using RogueTrader.Simulation;

namespace RogueTrader.Server;

public enum JoinRejection { None = 0, DuplicateProfile, UnknownHull, SessionFull }

public readonly record struct SpawnResult(bool Accepted, JoinRejection Rejection, uint EntityId, float X, float Y, float Heading);

/// <summary>Multi-ship authoritative session (M3-04/M3-05, NEW/provisional). Per-profile input state; spawn reuses warp rules.</summary>
public sealed class MultiShipSession
{
    private sealed class ProfileState
    {
        public required uint EntityId;
        public required ShipState Ship;
        public required int Team;
        public SortedDictionary<(long Tick, uint Sequence), PlayerInput> Queue = new();
        public HashSet<uint> QueuedSequences = [];
        public HashSet<uint> RecentSequences = [];
        public Queue<uint> RecentOrder = new();
        public uint LastProcessed;
        public bool HasProcessed;
        public long Allowance;
        public long AllowanceTick;
        public int RecentCapacity;
    }

    private readonly WorldSimulation _world;
    private readonly SessionOptions _options;
    private readonly IWarpRandom _warpRandom;
    private readonly Dictionary<string, ProfileState> _profiles = new(StringComparer.Ordinal);
    private readonly List<ProfileState> _order = [];
    private uint _nextEntityId = 1;

    public MultiShipSession(WorldSimulation world, SessionOptions? options = null, IWarpRandom? warpRandom = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        _world = world;
        _options = options ?? SessionOptions.Default;
        _options.Validate();
        _warpRandom = warpRandom ?? new SeededWarpRandom(0);
    }

    public WorldSimulation World => _world;
    public long ServerTick => World.TickNumber;
    public int PlayerCount => _order.Count;

    public SpawnResult Join(string profileId, string hullId, int team, SpawnDefinition? savedPosition = null)
    {
        if (string.IsNullOrWhiteSpace(profileId)) throw new ArgumentException("Profile id is required.", nameof(profileId));
        if (_profiles.ContainsKey(profileId)) return Rejected(JoinRejection.DuplicateProfile);
        if (!string.Equals(hullId, World.Catalog.Ship.Id, StringComparison.Ordinal)) return Rejected(JoinRejection.UnknownHull);
        if (_order.Count >= _options.MaxPlayers) return Rejected(JoinRejection.SessionFull);

        var spawn = savedPosition ?? EnterSpawn(team, _order.Count);
        var id = _nextEntityId++;
        var ship = World.AddJoinedShip("multi-" + id, new Vector2(spawn.X, spawn.Y), spawn.Heading, team, _warpRandom);
        var state = new ProfileState { EntityId = id, Ship = ship, Team = team, RecentCapacity = _options.InputQueueCapacity * 2, Allowance = _options.InputBurst, AllowanceTick = World.TickNumber };
        _profiles.Add(profileId, state);
        _order.Add(state);
        return new SpawnResult(true, JoinRejection.None, id, spawn.X, spawn.Y, spawn.Heading);

        static SpawnResult Rejected(JoinRejection r) => new(false, r, 0, 0, 0, 0);
    }

    private SpawnDefinition EnterSpawn(int team, int joinedBefore)
    {
        var sector = World.Catalog.Sector;
        var fallback = sector.SpawnOf(team);
        if (World.Map is null) return fallback;
        var result = new WarpResolver(World.Map, _warpRandom).Resolve(World.Map.InitialEntryWarpGroup,
            new WarpContext { Team = team, ArenaPlayerCount = joinedBefore });
        return result is null ? fallback : fallback with { X = result.Position.X, Y = result.Position.Y };
    }

    public InputVerdict SubmitInput(string profileId, PlayerInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(profileId);
        if (!_profiles.TryGetValue(profileId, out var p)) return InputVerdict.Invalid;
        var verdict = Classify(p, input);
        if (verdict == InputVerdict.Accepted)
        {
            p.Queue.Add((input.ClientTick, input.Sequence), input);
            p.QueuedSequences.Add(input.Sequence);
        }
        return verdict;
    }

    public void Step()
    {
        var tick = World.TickNumber + 1;
        var inputs = new List<ShipInput>(_order.Count);
        foreach (var p in _order) inputs.Add(TakeInput(p, tick));
        World.TickJoined(inputs);
    }

    public WorldSnapshot Snapshot() => Build(0);

    public WorldSnapshot SnapshotFor(string profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId) || !_profiles.TryGetValue(profileId, out var p))
            throw new ArgumentException("Unknown profile.", nameof(profileId));
        return Build(p.LastProcessed);
    }

    private WorldSnapshot Build(uint ack)
    {
        var entities = new List<EntityState>();
        foreach (var p in _order)
        {
            var s = p.Ship;
            entities.Add(new EntityState(p.EntityId, EntityKind.Ship, s.Position.X, s.Position.Y, s.Velocity.X, s.Velocity.Y, s.Heading, s.Hull, s.Shield, s.Energy));
        }
        foreach (var proj in World.Projectiles)
            entities.Add(new EntityState(1_000_000 + (uint)proj.Id, EntityKind.Projectile, proj.Position.X, proj.Position.Y, proj.Velocity.X, proj.Velocity.Y, 0, 0, 0, 0));
        return new WorldSnapshot((uint)World.TickNumber, ack, entities.ToArray());
    }

    private InputVerdict Classify(ProfileState p, PlayerInput input)
    {
        if (!SpendAllowance(p)) return InputVerdict.RateLimited;
        if (input.ClientTick == 0 || !float.IsFinite(input.Thrust) || !float.IsFinite(input.Turn) ||
            (input.Flags & ~MessageCodec.KnownFlags) != 0)
            return InputVerdict.Invalid;
        if (Math.Abs(input.Thrust) > 1 || Math.Abs(input.Turn) > 1) return InputVerdict.OutOfRange;
        if (input.LastSnapshotTick > ServerTick) return InputVerdict.FutureSnapshot;
        if (p.QueuedSequences.Contains(input.Sequence) || p.RecentSequences.Contains(input.Sequence)) return InputVerdict.Duplicate;
        if (input.ClientTick <= ServerTick) return InputVerdict.Late;
        if (p.HasProcessed && input.Sequence <= p.LastProcessed) return InputVerdict.Stale;
        if (input.ClientTick > ServerTick + _options.MaxInputLeadTicks) return InputVerdict.TooFarAhead;
        if (p.Queue.Count >= _options.InputQueueCapacity) return InputVerdict.QueueFull;
        return InputVerdict.Accepted;
    }

    private bool SpendAllowance(ProfileState p)
    {
        var elapsed = ServerTick - p.AllowanceTick;
        if (elapsed > 0)
        {
            p.Allowance = Math.Min(_options.InputBurst, p.Allowance + Math.Min(elapsed, _options.InputBurst) * (long)_options.InputsPerTick);
            p.AllowanceTick = ServerTick;
        }
        if (p.Allowance == 0) return false;
        p.Allowance--;
        return true;
    }

    private ShipInput TakeInput(ProfileState p, long tick)
    {
        PlayerInput? chosen = null;
        while (p.Queue.Count > 0)
        {
            var (key, input) = p.Queue.First();
            if (key.Tick != tick) break;
            p.Queue.Remove(key);
            p.QueuedSequences.Remove(input.Sequence);
            Remember(p, input.Sequence);
            chosen = input; // ascending (tick,sequence): last = highest sequence
        }
        if (chosen is null) return default;
        p.LastProcessed = p.HasProcessed ? Math.Max(p.LastProcessed, chosen.Sequence) : chosen.Sequence;
        p.HasProcessed = true;
        return new ShipInput(chosen.Thrust, chosen.Turn, chosen.Flags.HasFlag(InputFlags.Fire), Hyper: chosen.Flags.HasFlag(InputFlags.Hyper));
    }

    private static void Remember(ProfileState p, uint sequence)
    {
        if (!p.RecentSequences.Add(sequence)) return;
        p.RecentOrder.Enqueue(sequence);
        if (p.RecentOrder.Count > p.RecentCapacity) p.RecentSequences.Remove(p.RecentOrder.Dequeue());
    }
}
