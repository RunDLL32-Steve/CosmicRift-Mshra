using System.Text.Json;
using Godot;

namespace RogueTrader.Client;

/// <summary>
/// The original sounds staged by scripts/original-assets/stage_sounds.py: which sound each weapon, mine, ship and map area names in
/// the ITM, VEH and LIO records, and the untouched WAV members of the BLO archives. Originals are never read here; only the derived,
/// git-ignored client/OriginalContent/sounds/ folder.
/// </summary>
public sealed class OriginalSounds
{
    public const string CanonicalCommit = "eb1514eaae7f9b9425307d9cc043c74ecdd15e35";
    public const int SchemaVersion = 1;
    private const string ResourceRoot = "res://OriginalContent/sounds/";

    /// <summary>A sound a record names, and how many of it may play at once (0 is read as no limit, NEW).</summary>
    public sealed class Sound
    {
        public string File { get; set; } = "";
        public int MaxSimultaneous { get; set; }
    }

    public sealed class WeaponSounds
    {
        public Sound? Fire { get; set; }
        public Sound? Explode { get; set; }
        public Sound? Bounce { get; set; }
        /// <summary>The firing sound of the group a shot bursts into.</summary>
        public Sound? Burst { get; set; }
    }

    public sealed class ShipSounds
    {
        public Sound? Idle { get; set; }
        public Sound? Thrust { get; set; }
        public Sound? Rotate { get; set; }
        public Sound? Death { get; set; }
    }

    /// <summary>A box on the map, by its centre and size in map pixels, that plays a sound when the pilot enters it.</summary>
    public sealed class Place
    {
        public string Id { get; set; } = "";
        public float X { get; set; }
        public float Y { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }
        public bool OnEntry { get; set; }
        public Sound Sound { get; set; } = new();

        public bool Contains(System.Numerics.Vector2 at) => MathF.Abs(at.X - X) <= Width / 2 && MathF.Abs(at.Y - Y) <= Height / 2;
    }

    private sealed class Document
    {
        public int SchemaVersion { get; set; }
        public string CanonicalCommit { get; set; } = "";
        public Dictionary<string, string> Files { get; set; } = [];
        public Dictionary<string, WeaponSounds> Items { get; set; } = [];
        public Dictionary<string, ShipSounds> Ships { get; set; } = [];
        public List<Place> Places { get; set; } = [];
    }

    private readonly Document _document;
    private readonly Dictionary<string, AudioStreamWav> _streams = new(StringComparer.Ordinal);

    private OriginalSounds(Document document, Func<string, byte[]> read)
    {
        _document = document;
        foreach (var file in document.Files.Keys)
        {
            if (string.IsNullOrWhiteSpace(file) || file.Contains('\\') || file.Contains(':') || file.StartsWith('/') || file.Split('/').Any(part => part is "" or "." or ".."))
                throw new InvalidOperationException($"Unsafe original sound path: {file}");
            var bytes = read(file);
            var stream = bytes.Length > 0 ? AudioStreamWav.LoadFromBuffer(bytes) : null;
            if (stream is null || stream.Data.Length == 0) throw new InvalidOperationException($"Missing or unreadable original sound: {file}. Run stage_sounds.py.");
            _streams.Add(file, stream);
        }
        var named = document.Items.Values.SelectMany(i => new[] { i.Fire, i.Explode, i.Bounce, i.Burst })
            .Concat(document.Ships.Values.SelectMany(s => new[] { s.Idle, s.Thrust, s.Rotate, s.Death })).Concat(document.Places.Select(p => p.Sound));
        foreach (var sound in named)
            if (sound is not null && (!_streams.ContainsKey(sound.File) || sound.MaxSimultaneous < 0)) throw new InvalidOperationException($"A record names an unknown sound: {sound.File}");
    }

    public int FileCount => _streams.Count;
    public IReadOnlyList<Place> Places => _document.Places;
    public WeaponSounds? ForWeapon(string itemId) => _document.Items.GetValueOrDefault(itemId);
    public ShipSounds? ForShip(string hullId) => _document.Ships.GetValueOrDefault(hullId);
    public AudioStreamWav StreamOf(Sound sound) => _streams[sound.File];

    /// <summary>The same sound, repeating without a gap for as long as it is played.</summary>
    public AudioStreamWav LoopOf(Sound sound)
    {
        var loop = (AudioStreamWav)StreamOf(sound).Duplicate();
        var bytesPerFrame = (loop.Format == AudioStreamWav.FormatEnum.Format16Bits ? 2 : 1) * (loop.Stereo ? 2 : 1);
        loop.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        loop.LoopBegin = 0;
        loop.LoopEnd = loop.Data.Length / bytesPerFrame;
        return loop;
    }

    public static OriginalSounds Parse(string json, Func<string, byte[]> read)
    {
        var document = JsonSerializer.Deserialize<Document>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid original sound JSON.");
        if (document.SchemaVersion != SchemaVersion || document.CanonicalCommit != CanonicalCommit)
            throw new InvalidOperationException("Original sound schema or canonical commit mismatch.");
        return new OriginalSounds(document, read);
    }

    /// <summary>Null when the sounds are not staged: the game is then silent.</summary>
    public static OriginalSounds? LoadIfAvailable()
    {
        const string path = ResourceRoot + "sounds.json";
        if (!Godot.FileAccess.FileExists(path)) return null;
        try
        {
            var sounds = Parse(Godot.FileAccess.GetFileAsString(path), file => Godot.FileAccess.GetFileAsBytes(ResourceRoot + file));
            GD.Print($"ORIGINAL_SOUNDS_PASS: {sounds.FileCount} sounds.");
            return sounds;
        }
        catch (Exception exception) when (exception is InvalidOperationException or JsonException)
        {
            GD.PushWarning($"Original sounds not used: {exception.Message}");
            return null;
        }
    }
}
