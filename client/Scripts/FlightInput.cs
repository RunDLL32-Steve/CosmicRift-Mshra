using Godot;
using RogueTrader.Simulation;

namespace RogueTrader.Client;

/// <summary>Only input capture and persisted bindings; never modifies ship state.</summary>
public static class FlightInput
{
    public readonly record struct Binding(string Action, string Label, Key[] Defaults);
    public static readonly Binding[] Bindings =
    [
        new("flight_forward", "Forward thrust", [Key.W, Key.Up]),
        new("flight_reverse", "Reverse thrust", [Key.S, Key.Down]),
        new("flight_left", "Rotate left", [Key.A, Key.Left]),
        new("flight_right", "Rotate right", [Key.D, Key.Right]),
        // NEW local defaults; the archived keys.txt names the actions but not their physical keys.
        new("flight_strafe_left", "Strafe left", [Key.Q]),
        new("flight_strafe_right", "Strafe right", [Key.E]),
        new("flight_fire", "Primary weapon", [Key.Space]),
        new("flight_bomb", "Fire bomb", [Key.B]), // NEW key: no original binding for the bomb slot is known
        new("flight_missile", "Fire missile", [Key.N]), // NEW key, for the same reason
        new(DefenseAction, "Fire defensive weapon", [Key.V]), // NEW key, for the same reason
        // Original Shift+thrust "hyper thrust" (RT archived keys.txt names the action; Shift is the generic Infantry modifier).
        new("flight_hyper", "Boost (hold with thrust)", [Key.Shift]),
        // Infantry's generic default lays a mine with Shift+Tab (MECHANICS H25); Tab alone lays one here too, as Shift is the boost.
        new(MineAction, "Lay space mine", [Key.Tab]),
        new("flight_pause", "Pause / controls", [Key.Escape]),
        new("flight_reset", "Reset sector", [Key.R]),
        new("station_dock", "Dock at station", [Key.F]),
        new("original_content", "Original content viewer", [Key.F2]),
        new(MapAction, "Sector map", [Key.M]),
        // RT-F054 (NEW keys; the archived keys.txt names none): J / K were free. The server decides every jump.
        new(HyperJumpAction, "Hyper Jump", [Key.J]),
        new(HyperRecallAction, "Hyper Recall", [Key.K]),
        // RT-F055: the original news file names Home for placing a Trading Post (NWS 108); End, to choose among several kits, is NEW.
        new(BuildAction, "Build structure", [Key.Home]),
        new(NextKitAction, "Next structure kit", [Key.End])
    ];
    public const string HyperJumpAction = "hyper_jump";
    public const string HyperRecallAction = "hyper_recall";
    /// <summary>Uses the selected structure kit where the ship is.</summary>
    public const string BuildAction = "build_structure";
    public const string NextKitAction = "next_kit";
    /// <summary>Opens and closes the full-screen sector map (NEW).</summary>
    public const string MapAction = "sector_map";
    public const string MineAction = "flight_mine";
    public const string DefenseAction = "flight_defense";
    private const string SettingsPath = "user://controls.cfg";

    /// <summary>
    /// Restores the defaults, then the saved bindings. Actions the saved file already names keep their saved keys. Actions it does not
    /// name (added after the file was written: RT-F054 Hyper Jump / Hyper Recall, the sector map; the same migration applies to the
    /// strafe actions of PR #124) take only those default keys no other action uses, so an old forward=J or fire=K never shares a key with
    /// a new action. A new action whose defaults are all taken ends unbound, and the migrated set is saved so an explicit unbound state
    /// (an empty entry) is kept on every later load instead of getting its default back.
    /// </summary>
    public static void Initialize()
    {
        RestoreDefaults(save: false);
        var settings = new ConfigFile();
        if (settings.Load(SettingsPath) != Error.Ok) return;
        var migrated = new List<Binding>();
        foreach (var binding in Bindings)
        {
            if (!settings.HasSectionKey("controls", binding.Action)) { migrated.Add(binding); continue; }
            var text = settings.GetValue("controls", binding.Action).AsString();
            var keys = text.Split(',').Select(part => long.TryParse(part, out var number) ? (Key)number : Key.None)
                .Where(key => key != Key.None).ToArray();
            if (keys.Length != 0 || text.Trim().Length == 0) SetKeys(binding.Action, keys);
        }
        if (migrated.Count == 0) return;
        foreach (var binding in migrated) SetKeys(binding.Action, []);
        foreach (var binding in migrated)
            SetKeys(binding.Action, binding.Defaults.Where(key => !IsBound(key)));
        Save();
    }

    public static ShipInput Capture() => new(
        Input.GetAxis("flight_reverse", "flight_forward"),
        Input.GetAxis("flight_left", "flight_right"),
        Input.IsActionPressed("flight_fire"),
        Hyper: Input.IsActionPressed("flight_hyper"),
        LayMine: Input.IsActionPressed(MineAction),
        Bomb: Input.IsActionPressed("flight_bomb"),
        Missile: Input.IsActionPressed("flight_missile"),
        Defense: Input.IsActionPressed(DefenseAction),
        Strafe: Input.GetAxis("flight_strafe_left", "flight_strafe_right"));

    /// <summary>True when <paramref name="key"/> is bound to any action in <see cref="Bindings"/>.</summary>
    public static bool IsBound(Key key) => Bindings.Any(binding =>
        InputMap.ActionGetEvents(binding.Action).OfType<InputEventKey>().Any(input => input.PhysicalKeycode == key));

    public static string Display(string action) => string.Join(" / ", InputMap.ActionGetEvents(action)
        .OfType<InputEventKey>().Select(input => OS.GetKeycodeString(input.PhysicalKeycode)));

    public static string? TryRebind(string action, Key key)
    {
        if (key == Key.None) return "Choose a keyboard key.";
        foreach (var binding in Bindings)
        {
            if (binding.Action == action) continue;
            if (InputMap.ActionGetEvents(binding.Action).OfType<InputEventKey>().Any(input => input.PhysicalKeycode == key))
                return $"{OS.GetKeycodeString(key)} is assigned to {binding.Label.ToLowerInvariant()}.";
        }
        SetKeys(action, [key]);
        Save();
        return null;
    }

    public static void RestoreDefaults(bool save = true)
    {
        foreach (var binding in Bindings) SetKeys(binding.Action, binding.Defaults);
        if (save) Save();
    }

    private static void SetKeys(string action, IEnumerable<Key> keys)
    {
        if (!InputMap.HasAction(action)) InputMap.AddAction(action);
        // Releasing a held old key after erasing its event cannot clear Godot's cached action state.
        Input.ActionRelease(action);
        InputMap.ActionEraseEvents(action);
        foreach (var key in keys) InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }

    private static void Save()
    {
        var settings = new ConfigFile();
        foreach (var binding in Bindings)
            settings.SetValue("controls", binding.Action, string.Join(',', InputMap.ActionGetEvents(binding.Action)
                .OfType<InputEventKey>().Select(input => ((long)input.PhysicalKeycode).ToString())));
        if (settings.Save(SettingsPath) != Error.Ok) GD.PushWarning("Could not save control bindings.");
    }
}



