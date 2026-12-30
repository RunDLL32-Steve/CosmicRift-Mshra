using Godot;
using RogueTrader.Simulation;

namespace RogueTrader.Client;

/// <summary>
/// Plays the original sounds for what happened in the last tick: weapons fired, shots and mines going off, ships destroyed, the
/// pilot's own engine, and the docking and ambient sounds of the map. Which sound and how many at once come from the original
/// records. How the original faded, panned and mixed them is unknown, so distance, panning and the looping engine are NEW.
/// It only reads the world.
/// </summary>
public sealed partial class FlightSounds(OriginalSounds sounds) : Node2D
{
    /// <summary>Distance in map pixels at which a sound has faded out (NEW: a little beyond the edge of the screen).</summary>
    private const float HearingDistance = 1200;
    /// <summary>Most sounds playing at once, whatever the records allow (NEW).</summary>
    private const int MaximumVoices = 48;

    private readonly record struct Voice(AudioStreamPlayer2D Player, OriginalSounds.Sound Sound);

    private readonly List<Voice> _voices = [];
    private readonly HashSet<string> _destroyed = new(StringComparer.Ordinal);
    private readonly HashSet<string> _inside = new(StringComparer.Ordinal);
    private WorldSimulation? _world;
    private AudioStreamPlayer _thrust = null!;
    private AudioStreamPlayer _rotate = null!;
    private string? _engineHull;

    /// <summary>Sounds started so far, for the smoke test.</summary>
    public int Started { get; private set; }
    public int Playing => _voices.Count;
    public bool ThrustPlaying => _thrust.Playing;
    public bool RotatePlaying => _rotate.Playing;

    public override void _Ready()
    {
        AddChild(_thrust = new AudioStreamPlayer());
        AddChild(_rotate = new AudioStreamPlayer());
    }

    /// <summary>Call once after every tick of the world the pilot flies in.</summary>
    public void AfterTick(WorldSimulation world, ShipInput input)
    {
        for (var i = _voices.Count - 1; i >= 0; i--)
        {
            if (_voices[i].Player.Playing) continue;
            _voices[i].Player.QueueFree();
            _voices.RemoveAt(i);
        }
        var newWorld = world != _world;
        _world = world;
        if (newWorld)
        {
            _destroyed.Clear();
            _inside.Clear();
        }
        foreach (var shot in world.ShotEvents)
        {
            if (sounds.ForWeapon(shot.WeaponId) is not { } weapon) continue;
            Play(shot.Kind switch { ShotEventKind.Fired => weapon.Fire, ShotEventKind.Exploded => weapon.Explode, _ => weapon.Bounce }, shot.Position);
            if (shot.Kind == ShotEventKind.Exploded) Play(weapon.Burst, shot.Position);
        }
        // A ship that already lies destroyed when the pilot enters a world makes no sound.
        if (!world.PlayerIsSpectator) HearDeath(world.Player, silent: newWorld);
        foreach (var target in world.Targets) HearDeath(target, silent: newWorld);
        var flying = !world.PlayerIsSpectator && !world.Player.IsDestroyed;
        RunEngine(world.Player.Definition.Id, flying && input.Thrust != 0, flying && input.Turn != 0);
        if (world.Map is not null) HearPlaces(world.Player.Position);
    }

    /// <summary>Stops the engine while the world stands still (paused, docked, choosing a ship); sounds already started run out.</summary>
    public void StopEngine()
    {
        _thrust.Stop();
        _rotate.Stop();
    }

    private void HearDeath(ShipState ship, bool silent)
    {
        if (!ship.IsDestroyed) _destroyed.Remove(ship.Id);
        else if (_destroyed.Add(ship.Id) && !silent) Play(sounds.ForShip(ship.Definition.Id)?.Death, ship.Position);
    }

    private void RunEngine(string hullId, bool thrusting, bool turning)
    {
        if (_engineHull != hullId)
        {
            StopEngine();
            _engineHull = hullId;
            var ship = sounds.ForShip(hullId);
            _thrust.Stream = ship?.Thrust is { } thrust ? sounds.LoopOf(thrust) : null;
            _rotate.Stream = ship?.Rotate is { } rotate ? sounds.LoopOf(rotate) : null;
        }
        Run(_thrust, thrusting);
        Run(_rotate, turning);
    }

    private static void Run(AudioStreamPlayer player, bool on)
    {
        if (on == player.Playing || player.Stream is null) return;
        if (on) player.Play();
        else player.Stop();
    }

    private void HearPlaces(System.Numerics.Vector2 pilot)
    {
        foreach (var place in sounds.Places)
        {
            if (!place.Contains(pilot)) _inside.Remove(place.Id);
            else if (_inside.Add(place.Id) && place.OnEntry) Play(place.Sound, pilot);
        }
    }

    private void Play(OriginalSounds.Sound? sound, System.Numerics.Vector2 at)
    {
        if (sound is null || _voices.Count >= MaximumVoices) return;
        // The limit belongs to the record's sound, so two weapons that name the same file do not use up each other's.
        if (sound.MaxSimultaneous > 0 && _voices.Count(v => ReferenceEquals(v.Sound, sound)) >= sound.MaxSimultaneous) return;
        var position = WorldView.ToGodot(at);
        if (_world is not null && WorldView.ToGodot(_world.Player.Position).DistanceTo(position) > HearingDistance) return;
        var player = new AudioStreamPlayer2D { Stream = sounds.StreamOf(sound), Position = position, MaxDistance = HearingDistance };
        AddChild(player);
        player.Play();
        _voices.Add(new Voice(player, sound));
        Started++;
    }
}
