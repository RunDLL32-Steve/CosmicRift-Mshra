using Godot;
using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Trading;
using RogueTrader.Simulation;

namespace RogueTrader.Client;

/// <summary>Flight telemetry, objective hints, and a working persisted controls editor.</summary>
public partial class FlightHud : CanvasLayer
{
    public event Action? PauseRequested;
    public event Action? ResetRequested;
    public event Action? QuitRequested;
    public event Action? OriginalContentRequested;
    /// <summary>Asks to open the Keystroke Listing help (RT-F368), which loads only a caller-supplied keys.txt.</summary>
    public event Action? KeyListingRequested;
    public event Action? ReloadProfileRequested;
    public event Action? StartOverRequested;
    /// <summary>The pause menu asks to change team (RT-F053): a team number, or -1 for the militia balance rule. The server decides.</summary>
    public event Action<int>? JoinTeamRequested;
    /// <summary>The Free Traders team number the menu button asks for; set by the client from the sector's team list, -1 hides the button.</summary>
    public int FreeTradersTeam { get; set; } = -1;
    private Label _credits = null!;
    private Label _cargo = null!;
    private Label _profileStatus = null!;
    private Label _notice = null!;
    private string _stationHint = "";
    private Label _contentCaption = null!;
    private readonly Dictionary<string, Button> _bindingButtons = [];
    private Label _speed = null!;
    private Label _telemetry = null!;
    private Label _objective = null!;
    private Label _controls = null!;
    private Label _status = null!;
    private Label _systemsOff = null!;
    private Label _soundLabel = null!;
    private HSlider _volume = null!;
    private Label _bindingHint = null!;
    private ProgressBar _hull = null!;
    private ProgressBar _shield = null!;
    private ProgressBar _energy = null!;
    private Control _menu = null!;
    private string? _captureAction;
    public bool ControlsVisible => _menu.Visible;
    public bool IsCapturingKey => _captureAction is not null;
    internal static readonly Color Teal = new("62dfd1");
    internal static readonly Color TextColor = new("cedce5");
    internal static readonly Color Muted = new("7997a9");

    public override void _Ready()
    {
        var root = new Control { Name = "Hud", MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var left = Panel();
        left.Position = new Vector2(22, 20);
        left.CustomMinimumSize = new Vector2(310, 0);
        root.AddChild(left);
        var metrics = Column(left);
        metrics.AddChild(Label("ROGUE TRADER 2.0", 23, TextColor));
        _contentCaption = Label("FIRST CONTACT  /  PROVISIONAL INTERCEPTOR", 12, Teal);
        metrics.AddChild(_contentCaption);
        metrics.AddChild(new HSeparator());
        _hull = Meter(metrics, "HULL", new Color("e3b57d"));
        _shield = Meter(metrics, "SHIELD", Teal);
        _energy = Meter(metrics, "ENERGY", new Color("88a9f1"));
        _speed = Label("", 21, TextColor);
        metrics.AddChild(_speed);
        _telemetry = Label("", 12, Muted);
        metrics.AddChild(_telemetry);
        metrics.AddChild(new HSeparator());
        _credits = Label("CREDITS  -", 18, TextColor);
        _credits.Name = "HudCredits";
        metrics.AddChild(_credits);
        _cargo = Label("", 12, Muted);
        _cargo.Name = "HudCargo";
        metrics.AddChild(_cargo);
        _notice = Label("", 12, Teal);
        _notice.Name = "HudNotice";
        _notice.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _notice.CustomMinimumSize = new Vector2(240, 0);
        metrics.AddChild(_notice);

        var right = Panel();
        right.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        right.OffsetLeft = -292;
        right.OffsetRight = -22;
        right.OffsetTop = 20;
        right.CustomMinimumSize = new Vector2(270, 0);
        root.AddChild(right);
        var mission = Column(right);
        mission.AddChild(Label("FLIGHT & COMBAT RANGE", 13, Teal));
        _objective = Label("", 16, TextColor);
        _objective.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        mission.AddChild(_objective);
        mission.AddChild(Label("Drift freely. Aim with your heading.\nYour velocity carries into plasma shots.", 12, Muted));
        var pause = Button("PAUSE / CONTROLS");
        pause.Pressed += () => PauseRequested?.Invoke();
        mission.AddChild(pause);
        var original = Button("ORIGINAL CONTENT  /  F2");
        original.Pressed += () => OriginalContentRequested?.Invoke();
        mission.AddChild(original);
        var keyListing = Button("KEYSTROKE LISTING");
        keyListing.Pressed += () => KeyListingRequested?.Invoke();
        mission.AddChild(keyListing);

        var bottom = Panel();
        bottom.Name = "ControlHintPanel";
        bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        bottom.OffsetLeft = 22;
        bottom.OffsetRight = -22;
        bottom.OffsetTop = -76;
        bottom.OffsetBottom = -20;
        root.AddChild(bottom);
        _controls = Label("", 12, Muted);
        _controls.Name = "ControlHint";
        bottom.AddChild(_controls);
        _controls.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _controls.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _controls.HorizontalAlignment = HorizontalAlignment.Center;
        _controls.VerticalAlignment = VerticalAlignment.Center;

        _status = Label("", 22, TextColor);
        _status.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _status.OffsetLeft = -390;
        _status.OffsetRight = 390;
        _status.OffsetTop = -125;
        _status.OffsetBottom = -80;
        _status.HorizontalAlignment = HorizontalAlignment.Center;
        _status.VerticalAlignment = VerticalAlignment.Center;
        root.AddChild(_status);
        _systemsOff = Label("", 13, new Color("f4b66b"));
        _systemsOff.Name = "HudSystemsOff";
        _systemsOff.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _systemsOff.OffsetLeft = -390;
        _systemsOff.OffsetRight = 390;
        _systemsOff.OffsetTop = -150;
        _systemsOff.OffsetBottom = -125;
        _systemsOff.HorizontalAlignment = HorizontalAlignment.Center;
        _systemsOff.VerticalAlignment = VerticalAlignment.Center;
        root.AddChild(_systemsOff);
        BuildMenu(root);
        RefreshBindings();
    }

    public void SetOriginalContentAvailable(bool available) =>
        _contentCaption.Text = available ? "ASP ART  /  PROVISIONAL FLIGHT RANGE" : "FIRST CONTACT  /  PROVISIONAL INTERCEPTOR";

    /// <summary>The rounds left for a gun that needs ammunition; empty for one that only needs energy.</summary>
    private static string AmmoText(WorldSimulation world, WeaponDefinition weapon) => weapon.Ammo is not { } ammo ? ""
        : world.Cargo.Quantity(ammo.ItemId) is var left && left >= ammo.PerShot ? $" x{left}" : " (NO AMMO)";

    /// <summary>The systems a disabling hit has switched off and the whole seconds left, for example "THRUST OFF 2 s"; empty when all work.</summary>
    private static string SystemsOffText(WorldSimulation world)
    {
        var player = world.Player;
        if (player.IsDestroyed || world.PlayerIsSpectator) return "";
        return string.Join("  /  ", new[] { ("THRUST", player.ThrustOffUntil), ("TURNING", player.TurnOffUntil), ("WEAPONS", player.FireOffUntil), ("ENERGY RECHARGE", player.RechargeOffUntil) }
            .Select(s => (Name: s.Item1, Ticks: s.Item2 - 1 - world.TickNumber)) // the system works again on the tick named, so the one before is the last
            .Where(s => s.Ticks > 0)
            .Select(s => $"{s.Name} OFF {Math.Ceiling(s.Ticks / (double)WorldSimulation.TickRate):0} s"));
    }

    public void Update(WorldSimulation world, GameCatalog catalog)
    {
        var player = world.Player;
        _hull.MaxValue = catalog.Ship.Defense.MaximumHull;
        _hull.Value = player.Hull;
        // A hull whose energy is its shield (the original rule) shows that energy as its shield.
        var energyShield = catalog.Ship.Defense.EnergyShield;
        _shield.MaxValue = Math.Max(1, energyShield ? catalog.Ship.Reactor.MaximumEnergy : catalog.Ship.Defense.MaximumShield);
        _shield.Value = player.ShieldLeft;
        _energy.MaxValue = Math.Max(1, catalog.Ship.Reactor.MaximumEnergy);
        _energy.Value = player.Energy;
        _speed.Text = $"{player.Velocity.Length():000.0}  u/s";
        _telemetry.Text = $"H {player.Hull:0}   {(energyShield ? "Shield = E" : $"S {player.Shield:0}")}   E {player.Energy:0}{(player.IsHyperEngaged ? "   BOOST" : "")}{(world.PlayerInSafeZone ? "   SAFE ZONE" : "")}{(world.DockTimeLeftTicks is { } dockLeft ? $"   STILL {Math.Ceiling(dockLeft / (double)WorldSimulation.TickRate):0} s LEFT" : "")}\n60 Hz  |  Tick {world.TickNumber:N0}  |  FPS {Engine.GetFramesPerSecond()}\nPosition  {player.Position.X:0}, {player.Position.Y:0}\n{catalog.Weapon.Name}{AmmoText(world, catalog.Weapon)}{(player.Bomb is { } bomb ? $" + {bomb.Name}" : "")}  /  {world.Projectiles.Count} shots"
            + (player.Missile is { } missile ? $"\n{missile.Name}{AmmoText(world, missile)}  ({FlightInput.Display("flight_missile")})" : "")
            + (player.Defense is { } defense ? $"\n{defense.Name}  ({FlightInput.Display(FlightInput.DefenseAction)})" : "")
            + (world.PlayerMine is { } mine
                ? $"\n{mine.Name} x{world.Cargo.Quantity(mine.ItemId)}  /  {world.LiveMines(mine)} of {mine.MaxLivePerPlayer} laid  ({FlightInput.Display(FlightInput.MineAction)})"
                : "")
            + (KitText.Length > 0 ? $"\n{KitText}" : "");
        var liveTargets = world.Targets.Count(target => !target.IsDestroyed);
        var respawnSeconds = world.TargetRespawnTick is { } respawnAt
            ? (int)Math.Ceiling((respawnAt - world.TickNumber) / (double)WorldSimulation.TickRate) : (int?)null;
        _objective.Text = liveTargets > 0
            ? $"{catalog.Sector.Name}\nDestroy the practice targets.\n{liveTargets} target{(liveTargets == 1 ? "" : "s")} remaining"
            : respawnSeconds is { } seconds ? $"{catalog.Sector.Name}\nAll targets destroyed.\nNew targets in {seconds} s"
            : $"{catalog.Sector.Name}\nAll targets destroyed.\nPractice flight through the belt.";
        _status.Text = player.IsDestroyed ? $"SHIP DESTROYED  -  {FlightInput.Display("flight_reset")} to reset"
            : world.PlayerIsSpectator ? "SPECTATOR MODE  /  choose a ship to enter"
            : _stationHint.Length > 0 ? _stationHint
            : world.PlayerInSafeZone ? "SAFE ZONE  /  weapons offline, energy draining"
            : liveTargets == 0 && respawnSeconds is { } wait ? $"ALL TARGETS DESTROYED  /  new targets in {wait} s" : "";
        _status.Modulate = player.IsDestroyed ? new Color("f4b66b") : TextColor;
        _systemsOff.Text = SystemsOffText(world);
    }

    public string CreditsText => _credits.Text;
    public string CargoText => _cargo.Text;
    /// <summary>The structure kit the build key would use, set by the client; empty when the hold has none.</summary>
    public string KitText { get; set; } = "";
    public string TelemetryText => _telemetry.Text;
    public string NoticeText => _notice.Text;
    public string SystemsOffWarning => _systemsOff.Text;

    /// <summary>Short flight notice under the cargo line (kill rewards, unsaved-cargo warnings); empty hides it.</summary>
    public void SetNotice(string text, bool warning = false)
    {
        _notice.Text = text;
        _notice.Modulate = warning ? new Color("f4b66b") : Colors.White;
    }

    /// <summary>Shows the authoritative profile (wallet, inventory, upgrades) and the ship hold's weight. Null profile: services offline.</summary>
    public void UpdateProfile(PlayerProfile? profile, string dockName, StationDefinition station, long cargoWeight, long cargoCapacity, bool docked, string profileStatus)
    {
        _profileStatus.Text = profileStatus;
        if (profile is null)
        {
            _credits.Text = "CREDITS  -";
            _cargo.Text = "Profile unavailable: station services offline.";
            _stationHint = "";
            return;
        }
        _credits.Text = $"CREDITS  {profile.Wallet:N0}";
        var held = profile.Inventory.Where(p => p.Value > 0).Select(p => $"{station.NameOf(p.Key)} x{p.Value}").ToArray();
        var upgrades = profile.Upgrades.Select(station.NameOf).ToArray();
        _cargo.Text = $"CARGO  {cargoWeight:N0} / {cargoCapacity:N0}\n{(held.Length == 0 ? "Hold empty" : string.Join(", ", held))}"
            + (upgrades.Length == 0 ? "" : $"\nUpgrades: {string.Join(", ", upgrades)}");
        _stationHint = docked ? $"{dockName.ToUpperInvariant()} IN RANGE  /  {FlightInput.Display("station_dock")} to dock" : "";
    }

    public void SetMenuVisible(bool visible)
    {
        _menu.Visible = visible;
        _captureAction = null;
        _bindingHint.Text = "Click a binding, then press a new key. Changes save automatically.";
        ShowVolume();
        RefreshBindings();
    }

    public void CaptureKey(InputEventKey keyEvent)
    {
        if (_captureAction is null || !keyEvent.Pressed || keyEvent.Echo) return;
        var action = _captureAction;
        _captureAction = null;
        if (keyEvent.PhysicalKeycode == Key.Escape && action != "flight_pause")
            _bindingHint.Text = "Binding change cancelled.";
        else
            _bindingHint.Text = FlightInput.TryRebind(action, keyEvent.PhysicalKeycode) ?? "Binding saved.";
        RefreshBindings();
    }

    private void BuildMenu(Control root)
    {
        _menu = new Control { Visible = false };
        _menu.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(_menu);
        var shade = new ColorRect { Color = new Color(0.015f, 0.03f, 0.05f, 0.88f), MouseFilter = Control.MouseFilterEnum.Stop };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(shade);
        var box = Panel();
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        box.OffsetLeft = -450;
        box.OffsetRight = 450;
        box.OffsetTop = -350;
        box.OffsetBottom = 350;
        _menu.AddChild(box);
        var column = Column(box);
        column.AddThemeConstantOverride("separation", 3);
        column.AddChild(Label("FLIGHT PAUSED", 26, TextColor));
        column.AddChild(Label("CONTROLS", 13, Teal));
        _bindingHint = Label("Click a binding, then press a new key. Changes save automatically.", 13, Muted);
        _bindingHint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _bindingHint.CustomMinimumSize = new Vector2(0, 32);
        column.AddChild(_bindingHint);
        // The keys scroll, so the buttons under them stay on a 720-pixel screen however many actions there are.
        var scroll = new ScrollContainer { Name = "Bindings", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        column.AddChild(scroll);
        var bindings = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        bindings.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(bindings);
        foreach (var binding in FlightInput.Bindings)
        {
            var row = new HBoxContainer();
            bindings.AddChild(row);
            var label = Label(binding.Label, 16, TextColor);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(label);
            var button = Button(FlightInput.Display(binding.Action));
            button.SetMeta("binding_action", binding.Action);
            button.CustomMinimumSize = new Vector2(185, 28);
            foreach (var style in new[] { "normal", "hover", "pressed" })
                if (button.GetThemeStylebox(style) is StyleBoxFlat flat) flat.ContentMarginTop = flat.ContentMarginBottom = 5;
            button.Pressed += () =>
            {
                _captureAction = binding.Action;
                _bindingHint.Text = $"Press a key for {binding.Label.ToLowerInvariant()}. Escape cancels.";
                button.Text = "PRESS A KEY...";
            };
            _bindingButtons.Add(binding.Action, button);
            row.AddChild(button);
        }
        var defaults = Button("RESTORE DEFAULT BINDINGS");
        defaults.Name = "RestoreDefaultBindings";
        defaults.Pressed += () =>
        {
            FlightInput.RestoreDefaults();
            _captureAction = null;
            _bindingHint.Text = "Default bindings restored and saved.";
            RefreshBindings();
        };
        column.AddChild(defaults);
        var sound = new HBoxContainer();
        column.AddChild(sound);
        _soundLabel = Label("", 14, TextColor);
        _soundLabel.CustomMinimumSize = new Vector2(150, 0);
        sound.AddChild(_soundLabel);
        _volume = new HSlider
        {
            Name = "SoundVolume", MinValue = 0, MaxValue = 100, Step = 5, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0, 20)
        };
        _volume.ValueChanged += value =>
        {
            SoundVolume.Set((int)value);
            ShowVolume();
        };
        sound.AddChild(_volume);
        ShowVolume();
        var actions = new HBoxContainer();
        column.AddChild(actions);
        var resume = Button("RESUME FLIGHT");
        resume.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        resume.Pressed += () => PauseRequested?.Invoke();
        actions.AddChild(resume);
        var reset = Button("RESET RANGE");
        reset.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        reset.Pressed += () => ResetRequested?.Invoke();
        actions.AddChild(reset);
        var teams = new HBoxContainer();
        column.AddChild(teams);
        var freeTraders = Button("JOIN FREE TRADERS");
        freeTraders.Name = "JoinFreeTraders";
        freeTraders.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        freeTraders.Pressed += () => { if (FreeTradersTeam >= 0) JoinTeamRequested?.Invoke(FreeTradersTeam); };
        teams.AddChild(freeTraders);
        var militia = Button("JOIN A STATION TEAM");
        militia.Name = "JoinStationTeam";
        militia.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        militia.Pressed += () => JoinTeamRequested?.Invoke(-1);
        teams.AddChild(militia);
        _profileStatus = Label("", 12, Muted);
        _profileStatus.Name = "ProfileStatus";
        _profileStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(_profileStatus);
        var reload = Button("RELOAD SAVED PROFILE");
        reload.Name = "ReloadProfile";
        reload.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        reload.Pressed += () => ReloadProfileRequested?.Invoke();
        var profile = new HBoxContainer();
        column.AddChild(profile);
        profile.AddChild(reload);
        var startOver = Button("START OVER");
        startOver.Name = "StartOver";
        startOver.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        startOver.Pressed += () => StartOverRequested?.Invoke();
        profile.AddChild(startOver);
        var quit = Button("QUIT");
        quit.Name = "Quit";
        quit.Pressed += () => QuitRequested?.Invoke();
        column.AddChild(quit);
    }

    private void ShowVolume()
    {
        _volume.SetValueNoSignal(SoundVolume.Percent);
        _soundLabel.Text = SoundVolume.Percent == 0 ? "Sound off" : $"Sound {SoundVolume.Percent}%";
    }

    private void RefreshBindings()
    {
        foreach (var binding in FlightInput.Bindings)
            if (_bindingButtons.TryGetValue(binding.Action, out var button)) button.Text = FlightInput.Display(binding.Action);
        _controls.Text = $"{FlightInput.Display("flight_forward")} thrust   ·   {FlightInput.Display("flight_reverse")} reverse   ·   {FlightInput.Display("flight_left")} / {FlightInput.Display("flight_right")} turn   ·   {FlightInput.Display("flight_strafe_left")} / {FlightInput.Display("flight_strafe_right")} strafe   ·   {FlightInput.Display("flight_fire")} fire   ·   {FlightInput.Display("flight_reset")} reset   ·   {FlightInput.Display("station_dock")} dock   ·   {FlightInput.Display(FlightInput.MapAction)} map   ·   {FlightInput.Display(FlightInput.HyperJumpAction)} hyper jump   ·   {FlightInput.Display(FlightInput.HyperRecallAction)} recall   ·   {FlightInput.Display("flight_pause")} controls";
    }

    private static ProgressBar Meter(VBoxContainer parent, string caption, Color color)
    {
        var row = new HBoxContainer();
        parent.AddChild(row);
        var label = Label(caption, 12, Muted);
        label.CustomMinimumSize = new Vector2(58, 0);
        row.AddChild(label);
        var bar = new ProgressBar { ShowPercentage = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 9) };
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color("203445"), CornerRadiusTopLeft = 3, CornerRadiusBottomLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomRight = 3 });
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = color, CornerRadiusTopLeft = 3, CornerRadiusBottomLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomRight = 3 });
        row.AddChild(bar);
        return bar;
    }

    internal static PanelContainer Panel()
    {
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.031f, 0.066f, 0.1f, 0.94f), BorderColor = new Color("263f50"),
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7, CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7,
            ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 13, ContentMarginBottom = 13
        });
        return panel;
    }

    internal static VBoxContainer Column(Node parent)
    {
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        parent.AddChild(column);
        return column;
    }

    internal static Label Label(string text, int fontSize, Color color)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    internal static Button Button(string text)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 32), FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.AddThemeColorOverride("font_color", TextColor);
        button.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = new Color("1b3446"), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 8, ContentMarginBottom = 8, CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4 });
        button.AddThemeStyleboxOverride("hover", new StyleBoxFlat { BgColor = new Color("28566a"), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 8, ContentMarginBottom = 8 });
        button.AddThemeStyleboxOverride("pressed", new StyleBoxFlat { BgColor = new Color("38717c"), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 8, ContentMarginBottom = 8 });
        return button;
    }
}


