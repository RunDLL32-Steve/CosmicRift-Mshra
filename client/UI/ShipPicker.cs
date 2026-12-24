using Godot;
using RogueTrader.GameData;
using RogueTrader.Persistence;

namespace RogueTrader.Client;

/// <summary>
/// Ship picker shown when the client and map load (Steve, Nov 3 2026): one row per hull the player owns, with the condition the
/// server saved for it. It only raises <see cref="ShipChosen"/>; the server makes the switch. Layout and wording are NEW testbed
/// UI, not the native F11 hull selection (RT-F001-F012 stay open).
/// </summary>
public partial class ShipPicker : CanvasLayer
{
    public event Action<string>? ShipChosen;
    /// <summary>The pilot thought better of starting over.</summary>
    public event Action? StartOverCancelled;

    private VBoxContainer _rows = null!;
    private Label _status = null!;
    private Label _title = null!;
    private Label _subtitle = null!;
    private Button _cancel = null!;

    public ShipPicker() => Layer = 6;

    public string StatusText => _status.Text;
    /// <summary>Hull ids of the rows offered, in display order (for the acceptance fixture).</summary>
    public IReadOnlyList<string> OfferedHulls { get; private set; } = [];

    public override void _Ready()
    {
        var root = new Control { Name = "ShipPicker" };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var shade = new ColorRect { Color = new Color(0.015f, 0.03f, 0.05f, 0.88f), MouseFilter = Control.MouseFilterEnum.Stop };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(shade);
        var box = FlightHud.Panel();
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        box.OffsetLeft = -390;
        box.OffsetRight = 390;
        box.OffsetTop = -220;
        box.OffsetBottom = 220;
        root.AddChild(box);
        var column = FlightHud.Column(box);
        _title = FlightHud.Label("", 26, FlightHud.TextColor);
        column.AddChild(_title);
        _subtitle = FlightHud.Label("", 12, FlightHud.Teal);
        _subtitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(_subtitle);
        column.AddChild(new HSeparator());
        _rows = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _rows.AddThemeConstantOverride("separation", 8);
        column.AddChild(_rows);
        _status = FlightHud.Label("", 14, FlightHud.TextColor);
        _status.Name = "ShipPickerStatus";
        _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _status.CustomMinimumSize = new Vector2(0, 36);
        column.AddChild(_status);
        _cancel = FlightHud.Button("KEEP MY PILOT");
        _cancel.Name = "CancelStartOver";
        _cancel.Visible = false;
        _cancel.Pressed += () => StartOverCancelled?.Invoke();
        column.AddChild(_cancel);
    }

    /// <summary>Rebuilds the rows from the authoritative profile and shows the picker, focusing the active ship.</summary>
    /// <param name="definitionOf">The flyable ship definition of a hull, or null when it has none yet.</param>
    public void Show(PlayerProfile profile, ShipRoster roster, Func<string, ShipDefinition?> definitionOf, string activeHullId)
    {
        Clear("CHOOSE YOUR SHIP", "Ships you own are saved to your account. Each one stays exactly as you left it.");
        // Roster order first, then any owned hull this build cannot fly yet.
        var order = roster.Ships.Select(s => s.HullId).Where(profile.OwnedShips.ContainsKey)
            .Concat(profile.OwnedShips.Keys.Where(h => roster.Find(h) is null)).ToArray();
        OfferedHulls = order;
        Button? focus = null;
        foreach (var hullId in order)
        {
            var definition = definitionOf(hullId);
            var active = hullId == profile.ShipHullId;
            var condition = active ? profile.Ship : profile.OwnedShips[hullId];
            var maximum = definition?.Defense.MaximumHull ?? 0;
            var hull = condition is null ? "full hull, at the spawn"
                : maximum > 0 ? $"hull {Math.Min(condition.Hull, maximum):0} / {maximum:0}" : $"hull {condition.Hull:0}";
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 14);
            var name = FlightHud.Label(definition?.Name ?? hullId, 18, FlightHud.TextColor);
            name.CustomMinimumSize = new Vector2(200, 0);
            row.AddChild(name);
            var detail = FlightHud.Label(definition is null ? "not flyable in this build yet" : (active ? $"{hull}  ·  last flown" : hull), 13, FlightHud.Muted);
            detail.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(detail);
            var fly = FlightHud.Button("FLY");
            fly.Name = $"Fly_{hullId}";
            fly.Disabled = definition is null;
            var chosen = hullId;
            fly.Pressed += () => ShipChosen?.Invoke(chosen);
            row.AddChild(fly);
            _rows.AddChild(row);
            if (hullId == activeHullId && definition is not null) focus = fly;
            focus ??= definition is null ? null : fly;
        }
        Visible = true;
        focus?.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>
    /// A new pilot's one choice (RT-F035, NWS/Rogue.nws 26-29): the starting ships in a column per race. Later ships are bought
    /// and must be of the same race, so the screen says so before the choice is made. With <paramref name="startingOver"/> the same
    /// choice replaces the pilot who is playing (the original's <c>?wipecharacter</c>), and the screen can be left without choosing.
    /// </summary>
    public void ShowStartingShips(ShipRoster roster, Func<string, ShipDefinition?> definitionOf, bool startingOver = false)
    {
        if (startingOver) Clear("START OVER", "Choosing a ship here deletes this pilot for good: credits, cargo, upgrades, weapons and every ship.");
        else Clear("CHOOSE YOUR FIRST SHIP", "You choose once, and it is free. It sets your race: the ships you can buy later, and many weapons, are for that race only.");
        OfferedHulls = roster.StartingShips.Select(s => s.HullId).ToArray();
        var races = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        races.AddThemeConstantOverride("separation", 18);
        _rows.AddChild(races);
        Button? focus = null;
        foreach (var race in roster.StartingShips.GroupBy(s => s.Race))
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            column.AddThemeConstantOverride("separation", 6);
            races.AddChild(column);
            column.AddChild(FlightHud.Label(race.Key.ToUpperInvariant(), 16, FlightHud.Teal));
            foreach (var ship in race)
            {
                var definition = definitionOf(ship.HullId);
                var choose = FlightHud.Button(definition?.Name ?? ship.HullId);
                choose.Name = $"Fly_{ship.HullId}";
                choose.Disabled = definition is null;
                var chosen = ship.HullId;
                choose.Pressed += () => ShipChosen?.Invoke(chosen);
                column.AddChild(choose);
                var about = FlightHud.Label(ship.Description, 11, FlightHud.Muted);
                about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                about.CustomMinimumSize = new Vector2(200, 0);
                column.AddChild(about);
                if (definition is not null) focus ??= choose;
            }
        }
        _cancel.Visible = startingOver;
        if (startingOver) focus = _cancel; // Enter must never delete a pilot by itself
        Visible = true;
        focus?.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void Clear(string title, string subtitle)
    {
        foreach (var child in _rows.GetChildren()) { _rows.RemoveChild(child); child.QueueFree(); }
        _title.Text = title;
        _subtitle.Text = subtitle;
        _status.Text = "";
        _cancel.Visible = false;
    }

    /// <summary>Presses the FLY button of a hull, as a player would (acceptance fixture).</summary>
    public bool Press(string hullId)
    {
        if (_rows.FindChild($"Fly_{hullId}", recursive: true, owned: false) is not Button { Disabled: false } button) return false;
        button.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }

    public void SetStatus(string text, bool error = false)
    {
        _status.Text = text;
        _status.AddThemeColorOverride("font_color", error ? new Color("f4b66b") : FlightHud.TextColor);
    }
}
