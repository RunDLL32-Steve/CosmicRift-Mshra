using Godot;
using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.Client;

/// <summary>Thin bridge between the pure C# world and Godot input, view, camera, and HUD.</summary>
public partial class GameClient : Node2D
{
    private GameCatalog _catalog = null!;
    private WorldSimulation _world = null!;
    private WorldView _view = null!;
    private FlightHud _hud = null!;
    private Camera2D _camera = null!;
    private OriginalContentInspector _inspector = null!;
    private ModeratorsHelpView _moderatorsHelp = null!;
    private MessagingHelpView _messagingHelp = null!;
    private KeyListingHelpView _keyHelp = null!;
    private bool _keyHelpVisible;
    private OriginalSpriteLibrary? _originals;
    private OriginalLevelArt? _levelArt;
    private FlightSounds? _sounds;
    private bool _inspectionVisible;
    private bool _verifyOriginals;
    private long _inspectionStartTick;
    private ClientSmokeTest? _smokeTest;
    private string? _capturePath;
    private bool _paused;
    private bool _initialized;
    private bool _captureStarted;
    private int _renderedFrames;
    private const string LocalProfileId = "local-pilot";
    /// <summary>
    /// Origin of every pilot on this local client: the sector save is shared only by the profiles on this computer, so a hull
    /// wreck dropped here can be collected by none of them, which stops a second profile feeding the first (review R2, Nov 10 2026).
    /// </summary>
    private const string LocalInstallOrigin = "local-install";
    private StationDefinition _stationDefinition = null!;
    private CargoCatalog _cargo = null!;
    private StationScreen _stationScreen = null!;
    private FileProfileRepository? _repository;
    private StationProfileSession? _session;
    private string _profileRoot = "";
    private string? _smokeProfileRoot;
    private string _profileStatus = "";
    private bool _stationVisible;
    private GameCatalog _playCatalog = null!;
    private string _profileOutcome = "";
    private long _nextPickupRetryTick;
    private readonly PickupCommitQueue _pickups = new();
    private MineralFieldCatalog? _minerals;
    private MeteorShowerCatalog? _meteors;
    private int _showersSeen;
    private DefenseSatelliteCatalog? _satellites;
    private int _satelliteKillsSeen;
    private int _satelliteAnnouncementsSeen;
    /// <summary>The site the station screen was opened at (main station, refinery, Trading Post, Repair Dock or team store).</summary>
    private ServiceSite? _dockedSite;
    /// <summary>The team this pilot joined (Steve, Nov 4 2026: the first pilot joins Cold Harbor, then teams take turns).</summary>
    private TeamDefinition? _team;
    private TeamRoster _teams = null!;
    /// <summary>One id per WorldSimulation: pickup ids and mineral placement key on it, never on the sector instance (review R1-1).</summary>
    private string _worldInstanceId = "";
    private int _smokeWorlds;
    private long _lastShipSaveTick;
    private const int ShipSaveIntervalTicks = WorldSimulation.TickRate * 10;
    private KillRewardDefinition _killReward = KillRewardDefinition.None;
    private string _sectorInstanceId = "";
    private int _killsSeen;
    private readonly List<(string SectorInstanceId, TargetKill Kill)> _pendingKills = [];
    private long _nextKillRetryTick;
    private ulong _noticeExpiresMs;
    // Sector state outlives every world (owner rule, Nov 2 2026): it is saved before any reward leaves it for a profile.
    private SectorStateStore? _sectorStore;
    private WorldSimulation? _sectorSavedWorld;
    private int _sectorSavedPickups;
    private int _sectorSavedKills;
    private long _sectorSavedTick;
    /// <summary>A sector save flushes about 90 KB to disk (median ~5 ms, worst cases tens of ms), so pickups and kills share at
    /// most one save every half second; their rewards wait for it (review R1-3).</summary>
    private const int SectorSaveIntervalTicks = WorldSimulation.TickRate / 2;
    private IReadOnlyList<PendingPickupGrant> _otherPilotsPickups = [];
    private IReadOnlyList<PendingKillGrant> _otherPilotsKills = [];
    private const ulong NoticeDurationMs = 5000;
    // Owned ships (Steve, Nov 3 2026): every flyable hull's catalog, the picker shown at load, and a destruction waiting to be saved.
    private ShipRoster _roster = null!;
    private readonly Dictionary<string, GameCatalog> _shipCatalogs = new(StringComparer.Ordinal);
    /// <summary>Every weapon the roster lists, by id: the hulls' starting guns and the guns the stores sell.</summary>
    private readonly Dictionary<string, WeaponDefinition> _weapons = new(StringComparer.Ordinal);
    private ShipPicker _shipPicker = null!;
    private bool _shipPickerVisible;
    /// <summary>The picker is asking which ship to start over in; <see cref="_startOverHull"/> is the one pressed once.</summary>
    private bool _startingOver;
    private string? _startOverHull;
    /// <summary>The open session of a pilot who has no profile yet; it becomes <see cref="_session"/> once they choose their first ship.</summary>
    private StationProfileSession? _newPilot;
    private (string WorldInstanceId, long Tick)? _pendingDestruction;
    private long _nextDestructionRetryTick;
    // The full-size Rogue sector (G10 F10): its walls and terrain, and the small practice sector the flight smoke test still flies.
    private SectorMap? _map;
    private GameCatalog _practiceCatalog = null!;
    /// <summary>Sector id of the 1,400-unit practice sector the game flew before the full-size map; its save is moved onto the map once.</summary>
    private const string LegacySectorId = "first_contact";
    private MinimapView _minimap = null!;
    // The 60-second dock rule: the world whose warnings and spectator sends were last shown, and how many warnings it had.
    private WorldSimulation? _dockWorld;
    private int _dockWarningsSeen;
    private bool _spectatorShown;
    private SpawnDefinition? _spectatorEntry; // see SpectatorEntry
    private SectorMapOverlay _sectorMap = null!;

    /// <summary>The weapon definition a ship definition starts with, as the roster names it.</summary>
    private string WeaponJsonFor(string shipJson) => ReadDefinition($"weapons/{_roster.WeaponDefinitionFor(GameCatalog.ShipFromJson(shipJson))}");

    public override void _Ready()
    {
        try
        {
            FlightInput.Initialize();
            SoundVolume.Initialize();
            _roster = ShipRoster.FromJson(ReadDefinition("ships/roster.json"));
            var practiceJson = ReadDefinition("sectors/first_contact.json");
            var sectorJson = ReadDefinition("sectors/rogue.json");
            foreach (var entry in _roster.Ships)
            {
                var shipJson = ReadDefinition($"ships/{entry.Definition}");
                var shipCatalog = GameCatalog.FromJson(shipJson, WeaponJsonFor(shipJson), sectorJson);
                if (shipCatalog.Ship.Id != entry.HullId)
                    throw new InvalidOperationException($"Roster hull '{entry.HullId}' points at ship definition '{shipCatalog.Ship.Id}'.");
                _shipCatalogs[entry.HullId] = shipCatalog;
            }
            // The local server holds this one pilot, who joins the sector and so the first team (Cold Harbor). A new ship, and
            // a ship respawned after its destruction, starts at the team's spawn.
            _teams = new TeamRoster(_shipCatalogs[_roster.StarterHullId].Sector.Teams);
            AssignTeam(_teams.Join(LocalProfileId));
            _catalog = _shipCatalogs[_roster.StarterHullId];
            var starterJson = ReadDefinition($"ships/{_roster.Ships.First(s => s.HullId == _roster.StarterHullId).Definition}");
            _practiceCatalog = GameCatalog.FromJson(starterJson, WeaponJsonFor(starterJson), practiceJson);
            if (_catalog.Sector.MapFile is { } mapFile) _map = SectorMap.FromJson(ReadDefinition($"sectors/{mapFile}"));
            _stationDefinition = StationDefinition.FromJson(ReadDefinition("stations/trading_outpost.json"));
            foreach (var entry in _roster.Weapons)
            {
                var weapon = GameCatalog.WeaponFromJson(ReadDefinition($"weapons/{entry.Definition}"));
                if (weapon.Id != entry.WeaponId) throw new InvalidOperationException($"Roster weapon '{entry.WeaponId}' points at weapon definition '{weapon.Id}'.");
                _ = _catalog.WithWeapon(weapon); // validates it
                _weapons[weapon.Id] = weapon;
            }
            foreach (var sold in _stationDefinition.Weapons)
                if (!_weapons.ContainsKey(sold.Id)) throw new InvalidOperationException($"The stores sell weapon '{sold.Id}', which the roster does not list.");
            _cargo = _stationDefinition.CreateCargoCatalog(_catalog.Ship.Cargo.Capacity);
            _killReward = KillRewardDefinition.FromJson(ReadDefinition("rewards/kill_reward.json"));
            _minerals = MineralFieldCatalog.FromJson(ReadDefinition("minerals/mineral_spawns.json"));
            // Meteor showers are placed on the full-size Rogue map only; the practice sector has none.
            if (_map is not null) _meteors = MeteorShowerCatalog.FromJson(ReadDefinition("hazards/meteor_showers.json"));
            // The station defense satellites stand around the four stations of the full-size map only.
            if (_map is not null) _satellites = DefenseSatelliteCatalog.FromJson(ReadDefinition("defenses/defense_satellites.json"));
            var userArgs = OS.GetCmdlineUserArgs();
            _profileRoot = ProjectSettings.GlobalizePath("user://profiles");
            foreach (var arg in userArgs)
                if (arg.StartsWith("--profile-dir=", StringComparison.Ordinal)) _profileRoot = arg[14..];
            var hullSpriteCheck = userArgs.Contains("--verify-hull-sprites");
            if (userArgs.Contains("--smoke-test") || hullSpriteCheck) UseThrowawayProfileRoot(); // acceptance runs never touch the player's real save
            if (hullSpriteCheck) SeedHullSpriteCheckProfile();
            OpenProfile();
            // A check or capture run may read the player's save, but where there is none it must not make their one choice of ship.
            var startsInAsp = _newPilot is not null && userArgs.Any(IsFixtureFlag) && !userArgs.Contains("--capture-starting-ships");
            if (startsInAsp && _smokeProfileRoot is null && !userArgs.Any(a => a.StartsWith("--profile-dir=", StringComparison.Ordinal)))
            {
                _repository?.Dispose();
                UseThrowawayProfileRoot();
                OpenProfile();
            }
            // A relogin keeps the hand-chosen team (RT-F053); no join event runs, so nothing is wiped or moved.
            AssignTeam(TeamSwitch.Restore(_teams, LocalProfileId, _session?.Profile?.ChosenTeam));
            FlyActiveShip();
            _world = NewWorld(restoreSavedShip: true, loadSector: true);
            _originals = OriginalSpriteLibrary.LoadIfAvailable();
            _view = new WorldView { Originals = _originals, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
            _levelArt = OriginalLevelArt.LoadIfAvailable();
            _view.LevelArt = _levelArt;
            _view.BackgroundArt = OriginalBackgroundArt.LoadIfAvailable();
            if (_levelArt is not null) GD.Print($"ORIGINAL_LEVEL_ART: {_levelArt.Entities.Length} placed sprites, {_levelArt.Objects.Count} objects.");
            if (OriginalShotArt.LoadIfAvailable() is { } shotArt) _view.Shots = new ShotEffects(shotArt);
            _view.Station = (new System.Numerics.Vector2(_stationDefinition.X, _stationDefinition.Y), _stationDefinition.DockRadius, _stationDefinition.Name);
            if (_stationDefinition.Refinery is { } refinery)
                _view.Refinery = (new System.Numerics.Vector2(refinery.X, refinery.Y), refinery.DockRadius, refinery.Name);
            _view.Outposts = _stationDefinition.Outposts.Select(o => (new System.Numerics.Vector2(o.X, o.Y), o.DockRadius, o.Name, WorldView.ServiceColor(o.Service))).ToArray();
            _view.Map = _map;
            _view.Spawn = new System.Numerics.Vector2(_catalog.Sector.PlayerSpawn.X, _catalog.Sector.PlayerSpawn.Y);
            AddChild(_view);
            _view.SetWorld(_world);
            if (OriginalSounds.LoadIfAvailable() is { } sounds) AddChild(_sounds = new FlightSounds(sounds));
            _camera = new Camera2D { Enabled = true };
            AddChild(_camera);
            _hud = new FlightHud();
            _hud.PauseRequested += TogglePause;
            _hud.ResetRequested += ResetSector;
            _hud.QuitRequested += () => GetTree().Quit();
            _hud.OriginalContentRequested += () => SetInspectionVisible(true);
            _hud.KeyListingRequested += () => SetKeyHelpVisible(true);
            _hud.ReloadProfileRequested += () => ReloadProfile();
            _hud.FreeTradersTeam = FreeTradersTeam ?? -1;
            _hud.StartOverRequested += () => ShowStartOver();
            _hud.JoinTeamRequested += team => SwitchTeam(team < 0 ? null : team);
            AddChild(_hud);
            _minimap = new MinimapView(_map, _view.Station, _view.Refinery, RadarLook.FromJson(ReadDefinition("ui/radar.json")),
                OriginalUiArt.LoadIfAvailable()) { Outposts = _view.Outposts };
            _hud.AddChild(_minimap);
            _sectorMap = new SectorMapOverlay(_map, _view.Station, _view.Refinery) { Outposts = _view.Outposts };
            _hud.AddChild(_sectorMap);
            _stationScreen = new StationScreen(_stationDefinition) { Visible = false };
            _stationScreen.TradeRequested += OrderTrade;
            _stationScreen.IsTrading = input => _session?.TradeOrders.Any(o => o.Trade.InputItemId == input) ?? false;
            _stationScreen.RefineRequested += OrderRefine;
            _stationScreen.BlockedMunition = BlockedMunitionText;
            _stationScreen.IsRefining = input => _session?.RefineOrders.Any(o => o.Recipe.InputItemId == input) ?? false;
            _stationScreen.MunitionRequested += (item, quantity) => StationTransaction(s => quantity > 0
                    ? s.BuyMunitionAsync(item, quantity, PlayerX, PlayerY)
                    : s.SellMunitionAsync(item, -quantity, PlayerX, PlayerY),
                quantity > 0 ? $"Bought {quantity} {_stationDefinition.NameOf(item)}." : $"Sold {-quantity} {_stationDefinition.NameOf(item)}.");
            _stationScreen.ProductRequested += OrderProduct;
            _stationScreen.IsProducing = () => _session?.ProductOrders.Count > 0;
            _stationScreen.UpgradeRequested += upgrade => StationTransaction(s => s.BuyUpgradeAsync(upgrade, PlayerX, PlayerY), $"Installed {_stationDefinition.NameOf(upgrade)}.");
            _stationScreen.SellUpgradeRequested += upgrade => StationTransaction(s => s.SellUpgradeAsync(upgrade, PlayerX, PlayerY),
                $"Sold {_stationDefinition.NameOf(upgrade)} for {_session?.UpgradeResale(upgrade) ?? 0:N0} credits.");
            _stationScreen.RepairRequested += OrderRepair;
            _stationScreen.IsRepairing = () => _session?.RepairOrders.Count > 0;
            _stationScreen.BuyShipRequested += hull => StationTransaction(s => s.BuyShipAsync(hull, PlayerX, PlayerY),
                $"Bought the {_stationDefinition.NameOf(hull)}. It waits in your hangar; fly it from the Hangar page.");
            _stationScreen.SwitchShipRequested += hull => SwitchShipInHangar(hull);
            _stationScreen.CloseRequested += () => SetStationVisible(false);
            _stationScreen.NextSiteRequested += UseNextSite;
            AddChild(_stationScreen);
            _hud.SetOriginalContentAvailable(_originals is not null);
            _inspector = new OriginalContentInspector(_originals) { Visible = false };
            _inspector.CloseRequested += () => SetInspectionVisible(false);
            AddChild(_inspector);
            _moderatorsHelp = new ModeratorsHelpView { Visible = false };
            _moderatorsHelp.CloseRequested += () => SetModeratorsHelpVisible(false);
            AddChild(_moderatorsHelp);
            _messagingHelp = new MessagingHelpView { Visible = false };
            _messagingHelp.CloseRequested += () => _messagingHelp.Visible = false;
            AddChild(_messagingHelp);
            // --messaging-help=<caller-supplied comms.txt> shows the hash-verified help; --messaging-help alone shows the not-supplied state.
            foreach (var arg in userArgs)
            {
                if (arg == "--messaging-help") { _messagingHelp.ShowNotSupplied(); _messagingHelp.Visible = true; }
                else if (arg.StartsWith("--messaging-help=", StringComparison.Ordinal)) { _messagingHelp.ShowFromFile(arg[17..]); _messagingHelp.Visible = true; }
            }
            _keyHelp = new KeyListingHelpView { Visible = false };
            _keyHelp.CloseRequested += () => SetKeyHelpVisible(false);
            AddChild(_keyHelp);
            _shipPicker = new ShipPicker { Visible = false };
            _shipPicker.ShipChosen += ChooseShip;
            _shipPicker.StartOverCancelled += CancelStartOver;
            AddChild(_shipPicker);
            _hud.Update(_world, _playCatalog);
            RefreshProfileViews();
            var args = userArgs;
            var smokeRequested = args.Contains("--smoke-test");
            var captureStartingShips = args.Contains("--capture-starting-ships");
            if (startsInAsp) ChooseShip(_roster.StarterHullId); // a fixture drives its own screens; everyone else chooses (below)
            var originalInputRequested = args.Contains("--verify-original-input");
            for (var i = 0; i < args.Length; i++)
                if (args[i] == "--capture" && i + 1 < args.Length) _capturePath = args[i + 1];
                else if (args[i].StartsWith("--capture=", StringComparison.Ordinal)) _capturePath = args[i][10..];
            if (args.Contains("--key-help")) SetKeyHelpVisible(true);
            if (args.Contains("--capture-controls")) TogglePause();
            if (args.Contains("--capture-station")) SetStationVisible(true);
            if (args.Contains("--capture-map")) SetSectorMapVisible(true);
            foreach (var arg in args)
                if (arg.StartsWith("--capture-map-zoom=", StringComparison.Ordinal) && int.TryParse(arg[19..], out var steps))
                {
                    SetSectorMapVisible(true);
                    _sectorMap.ZoomBy(steps);
                }
            foreach (var arg in args)
                if (arg.StartsWith("--station-tab=", StringComparison.Ordinal) && int.TryParse(arg[14..], out var tab)) _stationScreen.ShowTab(tab);
            _verifyOriginals = args.Contains("--verify-original-content");
            if (args.Contains("--inspect-original-content") || _verifyOriginals) SetInspectionVisible(true);
            foreach (var arg in args)
                if (arg.StartsWith("--original-page=", StringComparison.Ordinal)) _inspector.ShowPage(arg[16..]);
            if (_verifyOriginals && (_originals is null || smokeRequested))
                throw new InvalidOperationException("Original resource verification requires staged content and cannot run a gameplay smoke.");
            if (originalInputRequested)
            {
                if (_originals is null || smokeRequested || _verifyOriginals || _capturePath is not null || _inspectionVisible)
                    throw new InvalidOperationException("Original input verification requires staged content and an isolated paused UI fixture.");
                _paused = true;
                _hud.SetMenuVisible(true);
            }
            _camera.Position = WorldView.ToGodot(_world.Player.Position) + new Vector2(0, -35);
            _initialized = true;
            GD.Print($"CLIENT_READY: {_catalog.Sector.Name}; {WorldSimulation.TickRate} Hz fixed simulation; {_world.Targets.Count} targets; {_world.Asteroids.Count} asteroids.");
            GD.Print($"CLIENT_PROFILE: {_profileStatus}");
            GD.Print($"CLIENT_TEAM: {(_team is null ? "no team (practice sector)" : $"joined {_team.Name} (team {_team.Index})")}");
            // The player picks a ship whenever the client and map load (Steve, Nov 3 2026). Acceptance, capture and inspection runs
            // drive their own fixtures and keep flying the active ship.
            var fixtureRun = smokeRequested || hullSpriteCheck || originalInputRequested || _verifyOriginals || _capturePath is not null || _inspectionVisible || _stationVisible || _paused || _sectorMap.Visible || _keyHelpVisible;
            if (!fixtureRun || args.Contains("--capture-ship-picker") || captureStartingShips) ShowShipPicker();
            if (hullSpriteCheck) RunHullSpriteCheck();
            else if (smokeRequested)
            {
                const int cloudFrameCount = 58;
                const int cloudFrameMilliseconds = 150;
                for (var step = 1; step <= 2 * cloudFrameCount; step++)
                {
                    var boundary = step * cloudFrameMilliseconds;
                    if (OriginalLevelArt.FrameAt(cloudFrameCount, cloudFrameMilliseconds, 0, boundary - 0.001) != (step - 1) % cloudFrameCount ||
                        OriginalLevelArt.FrameAt(cloudFrameCount, cloudFrameMilliseconds, 0, boundary) != step % cloudFrameCount)
                        throw new InvalidOperationException($"The gas cloud animation missed a frame boundary at {boundary} ms.");
                }
                GD.Print("LEVEL_ART_FRAME_SMOKE_PASS: 116 frame boundaries checked.");
                RunInputSmokeTest();
            }
            else if (originalInputRequested) RunOriginalInputCheck();
        }
        catch (Exception exception)
        {
            GD.PushError($"CLIENT_STARTUP_FAILED: {exception.Message}");
            GetTree().Quit(1);
        }
    }

    /// <summary>True for the flags of a check, capture or inspection run. An unknown or mistyped flag is an ordinary launch.</summary>
    private static bool IsFixtureFlag(string arg) =>
        arg is "--smoke-test" or "--verify-hull-sprites" or "--verify-original-input" or "--verify-original-content" or "--inspect-original-content" or "--capture"
        || arg.StartsWith("--capture=", StringComparison.Ordinal) || arg.StartsWith("--capture-", StringComparison.Ordinal);

    /// <summary>Points the save folder at a new, isolated one that is deleted on exit.</summary>
    private void UseThrowawayProfileRoot()
    {
        _smokeProfileRoot = ProjectSettings.GlobalizePath($"user://smoke-profiles/{Guid.NewGuid():N}");
        _profileRoot = _smokeProfileRoot;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_initialized) return;
        try
        {
            if (_inspectionVisible || _stationVisible || _shipPickerVisible || _messagingHelp.Visible || _keyHelpVisible)
            {
                _view.InputState = default;
                _sounds?.StopEngine();
                _view.Shots?.WhileStill();
                // An open station screen is activity: the dock clock stays at zero while the pilot shops (Steve, Nov 17 2026).
                if (_stationVisible) _world.RegisterPlayerActivity();
                _world.ElapseWithoutTicking(1); // the target respawn timer keeps running while docked, inspecting or choosing a ship
                ObserveDockTime();
                return;
            }
            if (_smokeTest is not null)
            {
                // Acceptance mode accelerates elapsed wall time while retaining identical 60 Hz ticks.
                for (var i = 0; i < 8 && !_smokeTest.IsComplete; i++) _smokeTest.Step();
                if (_world != _smokeTest.World)
                {
                    _world = _smokeTest.World;
                    _view.SetWorld(_world);
                }
                if (_smokeTest.IsComplete) GetTree().Quit(0);
            }
            else if (!_paused)
            {
                var input = FlightInput.Capture();
                _world.Tick(input);
                _sounds?.AfterTick(_world, input);
                _view.Shots?.AfterTick(_world, input);
                RefreshStructures();
                _view.InputState = input;
                AnnounceMeteorShowers();
                AnnounceSatelliteKills();
                AnnounceDefenseStructures();
                CommitPickups();
                CommitKills();
                CommitDestruction();
                ObserveDockTime();
                if (_world.TickNumber - _lastShipSaveTick >= ShipSaveIntervalTicks) SaveShip();
            }
            else
            {
                _view.InputState = default;
                _sounds?.StopEngine();
                _view.Shots?.WhileStill();
                _world.ElapseWithoutTicking(1); // the target respawn timer keeps running while paused
                ObserveDockTime();
            }
        }
        catch (Exception exception)
        {
            GD.PushError($"CLIENT_SMOKE_FAILED: {exception.Message}");
            GetTree().Quit(1);
        }
    }

    public override void _Process(double delta)
    {
        if (!_initialized) return;
        _camera.Position = WorldView.ToGodot(_world.Player.Position) + new Vector2(0, -35);
        _hud.Update(_world, _playCatalog);
        _minimap.Update(_world);
        _sectorMap.Update(_world);
        if (_session is { RefineOrderDue: true }) DeliverRefined();
        if (_session is { TradeOrderDue: true }) DeliverTraded();
        if (_session is { RepairOrderDue: true }) DeliverRepaired();
        if (_session is { ProductOrderDue: true }) DeliverProduced();
        RefreshProfileViews();
        if (_noticeExpiresMs != 0 && Time.GetTicksMsec() >= _noticeExpiresMs)
        {
            _noticeExpiresMs = 0;
            _hud.SetNotice("");
        }
        _renderedFrames++;
        if (_verifyOriginals && _renderedFrames == 30)
        {
            try
            {
                _originals!.VerifyPackagedResources();
                _levelArt?.VerifyPackagedResources();
                if (_world.TickNumber != _inspectionStartTick) throw new InvalidOperationException("Original inspector advanced the world.");
                GD.Print($"ORIGINAL_INSPECTION_PASS: page={_inspector.Page}; world ticks unchanged at {_world.TickNumber}.");
                if (_capturePath is null) GetTree().Quit(0);
            }
            catch (Exception exception)
            {
                GD.PushError($"ORIGINAL_INSPECTION_FAILED: {exception.Message}");
                GetTree().Quit(1);
                return;
            }
        }
        if (_capturePath is not null && !_captureStarted && _renderedFrames >= 30)
        {
            _captureStarted = true;
            CaptureFrame();
        }
    }

    public override void _Input(InputEvent input)
    {
        if (!_initialized || input is not InputEventKey key || !key.Pressed || key.Echo) return;
        if (_messagingHelp.Visible)
        {
            if (key.PhysicalKeycode == Key.Escape || input.IsActionPressed("flight_pause"))
            {
                _messagingHelp.Visible = false;
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (_shipPickerVisible)
        {
            // The picker's buttons take the keyboard; a ship must be chosen to fly, except that starting over can be called off.
            if (_startingOver && key.PhysicalKeycode == Key.Escape)
            {
                CancelStartOver();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (_stationVisible)
        {
            if (key.PhysicalKeycode == Key.Escape || input.IsActionPressed("flight_pause") || input.IsActionPressed("station_dock"))
            {
                SetStationVisible(false);
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (_keyHelpVisible)
        {
            if (key.PhysicalKeycode == Key.Escape || input.IsActionPressed("flight_pause"))
            {
                SetKeyHelpVisible(false);
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (_inspectionVisible)
        {
            if (key.PhysicalKeycode == Key.Escape || input.IsActionPressed("flight_pause") || input.IsActionPressed("original_content"))
            {
                SetInspectionVisible(false);
                GetViewport().SetInputAsHandled();
            }
            // Other keys must reach the inspector's native numeric editors.
            return;
        }
        if (_hud.IsCapturingKey)
        {
            _hud.CaptureKey(key);
            GetViewport().SetInputAsHandled();
        }
        else if (_sectorMap.Visible && SectorMapKey(key, input))
            GetViewport().SetInputAsHandled();
        else if (input.IsActionPressed(FlightInput.MapAction) && !_paused)
        {
            SetSectorMapVisible(true);
            GetViewport().SetInputAsHandled();
        }
        else if (input.IsActionPressed("original_content"))
        {
            SetInspectionVisible(true);
            GetViewport().SetInputAsHandled();
        }
        else if (input.IsActionPressed("flight_pause"))
        {
            TogglePause();
            GetViewport().SetInputAsHandled();
        }
        else if (input.IsActionPressed("station_dock") && !_paused)
        {
            SetStationVisible(true);
            GetViewport().SetInputAsHandled();
        }
        else if (!_paused && (input.IsActionPressed(FlightInput.HyperJumpAction) || input.IsActionPressed(FlightInput.HyperRecallAction)))
        {
            UseHyperDrive(input.IsActionPressed(FlightInput.HyperJumpAction) ? WarpAbility.JumpId : WarpAbility.RecallId);
            GetViewport().SetInputAsHandled();
        }
        else if (!_paused && input.IsActionPressed(FlightInput.BuildAction))
        {
            BuildStructure();
            GetViewport().SetInputAsHandled();
        }
        else if (!_paused && input.IsActionPressed(FlightInput.NextKitAction))
        {
            var kits = HeldKits();
            _selectedKit = kits.Count == 0 ? null : kits[(kits.FindIndex(k => k.Id == SelectedKit()?.Id) + 1) % kits.Count].Id;
            Notice(SelectedKit() is { } kit ? $"{kit.Name} selected." : "You hold no structure kit.", warning: kits.Count == 0);
            GetViewport().SetInputAsHandled();
        }
        else if (input.IsActionPressed("flight_reset"))
        {
            ResetSector();
            GetViewport().SetInputAsHandled();
        }
    }

    // RT-F054: the server's own random source for hyperdrive landings; the client never chooses a destination.
    private readonly SeededWarpRandom _hyperRandom = new((ulong)System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MaxValue) << 17 ^ (ulong)Time.GetTicksUsec());

    /// <summary>
    /// Asks the server to use an owned Hyper Jump / Hyper Recall (RT-F054). Ownership, HyperCore, energy, terrain, delay and the
    /// destination are all decided in <see cref="HyperDrive"/>; the ship is saved at its new place at once, like any move.
    /// </summary>
    private void UseHyperDrive(string upgradeId)
    {
        if (_session?.Profile is not { } profile)
        {
            Notice("Hyperdrive needs a loaded profile.", warning: true);
            return;
        }
        var result = HyperDrive.Use(_world, _stationDefinition, profile.Upgrades, upgradeId, _playCatalog.Sector, _team?.Index ?? 0, _hyperRandom);
        Notice(result.Message, warning: !result.Succeeded);
        if (result.Succeeded) SaveShip();
    }

    // RT-F055, RT-F056: structures built from kits in the hold.
    private string? _selectedKit;
    private StationProfileSession? _builtSitesSession;
    private string[] _builtSitesShown = [];

    private List<StationStructure> HeldKits() => _stationDefinition.Structures.Where(s => _world.Cargo.Quantity(s.Id) > 0).ToList();

    /// <summary>The kit the build key uses: the one chosen with the next-kit key, else the first held.</summary>
    private StationStructure? SelectedKit() => HeldKits() is var kits ? kits.FirstOrDefault(k => k.Id == _selectedKit) ?? kits.FirstOrDefault() : null;

    /// <summary>Asks the world to build the selected kit where the ship is; every rule is checked in <see cref="WorldSimulation.BuildStructure"/>.</summary>
    private void BuildStructure()
    {
        if (SelectedKit() is not { } kit)
        {
            Notice("You hold no structure kit.", warning: true);
            return;
        }
        var name = kit.Structure.Kind.Name;
        var result = _world.BuildStructure(kit.Id);
        Notice(result.Refusal switch
        {
            StructureRefusal.None => $"{name} built for {_team?.Name ?? "your team"}.",
            StructureRefusal.NoKit => $"You hold no {kit.Name}.",
            StructureRefusal.OutOfGame => "You are not in the game.",
            StructureRefusal.NoTeam => "You need a team to build for.",
            StructureRefusal.WrongHull => $"The {_catalog.Ship.Name} cannot use the {kit.Name}.",
            StructureRefusal.NeedsItem => $"The {kit.Name} needs a {_stationDefinition.NameOf(kit.Structure.RequiredItemId!)} in your hold.",
            StructureRefusal.TooSoon => "Wait a moment before building again.",
            StructureRefusal.PilotKindLimit => $"You cannot own another {name}.",
            StructureRefusal.TeamLimit => "Your team cannot have more structures.",
            StructureRefusal.TeamKindLimit => $"Your team cannot have more than {kit.Structure.MaxOfKindPerTeam} {name}{(kit.Structure.MaxOfKindPerTeam == 1 ? "" : "s")}.",
            StructureRefusal.NearbyLimit => "Your team has too many structures in this area.",
            _ => $"Your team has too many {name}s in this area.",
        }, warning: !result.Succeeded);
        if (!result.Succeeded) return;
        RefreshStructures();
        CommitPickups(force: true); // the sector with the structure is saved first, then the used kit is charged
    }

    /// <summary>
    /// Keeps the HUD's kit line, the dockable sites and the map markers in step with the structures that stand. Runs every tick; the
    /// sites are only rebuilt when a structure was built or lost, or the profile session is another one.
    /// </summary>
    private void RefreshStructures()
    {
        _hud.KitText = SelectedKit() is { } kit
            ? $"{kit.Name} x{_world.Cargo.Quantity(kit.Id)}  ({FlightInput.Display(FlightInput.BuildAction)} to build{(HeldKits().Count > 1 ? $", {FlightInput.Display(FlightInput.NextKitAction)} next" : "")})" : "";
        var standing = _world.BuiltStructures.Select(s => s.Id).ToArray();
        if (ReferenceEquals(_builtSitesSession, _session) && standing.SequenceEqual(_builtSitesShown)) return;
        (_builtSitesSession, _builtSitesShown) = (_session, standing);
        var sites = _stationDefinition.BuiltSites(_world.BuiltStructures);
        if (_session is not null) _session.BuiltSites = sites;
        _view.Outposts = _minimap.Outposts = _sectorMap.Outposts = _stationDefinition.Outposts.Concat(sites)
            .Select(o => (new System.Numerics.Vector2(o.X, o.Y), o.DockRadius, o.Name, WorldView.ServiceColor(o.Service))).ToArray();
    }

    /// <summary>Keys the open sector map takes: its own key or Escape close it, +/- and PageUp/PageDown zoom, Home centres.
    /// Flight keys are not taken, so the ship keeps flying under the map.</summary>
    private bool SectorMapKey(InputEventKey key, InputEvent input)
    {
        if (input.IsActionPressed(FlightInput.MapAction))
        {
            SetSectorMapVisible(false);
            return true;
        }
        // A key the player bound to another action keeps doing that action under the map (#119 review R1-1).
        // Home, which also builds a structure, only centres the map while it is open, so nobody builds by looking around.
        if (key.PhysicalKeycode != Key.Escape && FlightInput.IsBound(key.PhysicalKeycode)
            && !(key.PhysicalKeycode == Key.Home && input.IsActionPressed(FlightInput.BuildAction))) return false;
        switch (key.PhysicalKeycode)
        {
            case Key.Escape:
                SetSectorMapVisible(false);
                return true;
            case Key.Equal or Key.KpAdd or Key.Pageup:
                _sectorMap.ZoomBy(1);
                return true;
            case Key.Minus or Key.KpSubtract or Key.Pagedown:
                _sectorMap.ZoomBy(-1);
                return true;
            case Key.Home:
                _sectorMap.CentreOnShip();
                return true;
        }
        return false;
    }

    /// <summary>The sector map is a display only: flight, the world and the server carry on while it is open.</summary>
    private void SetSectorMapVisible(bool visible)
    {
        if (!visible)
        {
            _sectorMap.Close();
            _minimap.Visible = _map is not null;
            return;
        }
        if (!_sectorMap.Open())
        {
            Notice("This sector has no map.", warning: true);
            return;
        }
        _minimap.Visible = false;
    }

    public SectorMapOverlay SectorMapView => _sectorMap;

    private void SetInspectionVisible(bool visible)
    {
        if (visible) SetSectorMapVisible(false);
        _inspectionVisible = visible;
        _inspector.Visible = visible;
        _hud.Visible = !visible;
        if (visible) _inspectionStartTick = _world.TickNumber;
    }

    /// <summary>The archived Moderators help (RT-F372); hidden by default and loaded from RT_ROGUE_MODS_TXT only.</summary>
    public ModeratorsHelpView ModeratorsHelp => _moderatorsHelp;

    public void SetModeratorsHelpVisible(bool visible)
    {
        _moderatorsHelp.Visible = visible;
        if (visible) _moderatorsHelp.LoadFromEnvironment();
    }

    /// <summary>Opens the Keystroke Listing help from a caller-supplied keys.txt, or the not-supplied state.</summary>
    private void SetKeyHelpVisible(bool visible)
    {
        _keyHelpVisible = visible;
        if (!visible)
        {
            _keyHelp.Close();
            return;
        }
        _keyHelp.Show(OS.GetEnvironment(KeyListingHelpView.PathEnvironmentVariable));
    }

    private void TogglePause()
    {
        _paused = !_paused;
        if (_paused)
        {
            SetSectorMapVisible(false);
            SaveShip();
        }
        _hud.SetMenuVisible(_paused);
    }

    /// <summary>Makes <paramref name="team"/> the pilot's team and points every hull's spawn at it (the new world is then placed by the warp group).</summary>
    private void AssignTeam(TeamDefinition? team)
    {
        _team = team;
        if (team is null) return;
        foreach (var (hullId, catalog) in _shipCatalogs.ToArray())
            _shipCatalogs[hullId] = new GameCatalog(catalog.Ship, catalog.Weapon, catalog.Sector with { PlayerSpawn = catalog.Sector.SpawnOf(team.Index) });
        if (_shipCatalogs.TryGetValue(ActiveHullId, out var active)) _catalog = active;
    }

    /// <summary>The Free Traders team number offered by the pause menu, or null when this sector has none.</summary>
    public int? FreeTradersTeam => _teams.Teams.FirstOrDefault(t => !t.AutoBalanced)?.Index;

    /// <summary>
    /// Switches team by hand (RT-F053), validated by <see cref="TeamSwitch"/> the way the emulator's <c>?team</c> is: the ship must be on a
    /// terrain that allows team changes and hold the minimum energy, and the team must have room. Joining wipes the hold's ore,
    /// wreckage and deployables in the same save as the team (CFG [Event] ManualJoinTeam), refills the reactor and warps the ship
    /// through warp group 0: a Free Trader lands in deep space. The hull is not repaired. <paramref name="team"/> null: back to the militia balance rule.
    /// </summary>
    public bool SwitchTeam(int? team)
    {
        if (_session?.Profile is null || _team is null)
        {
            Notice("Team changes need the saved profile; station services are offline.", warning: true);
            return false;
        }
        if (_world.Player.IsDestroyed || _pendingDestruction is not null)
        {
            Notice("Refused: the ship's destruction must be saved first.", warning: true);
            return false;
        }
        var terrainAllows = _map?.RuleAt(_world.Player.Position).TeamChangeEnabled ?? true;
        var decision = TeamSwitch.Evaluate(_teams, LocalProfileId, team, _world.Player.Energy, terrainAllows);
        if (!decision.Allowed || !decision.Changes)
        {
            Notice(decision.Allowed ? $"You are already on {decision.Target!.Name}." : TeamSwitchText(decision.Refusal, decision.Target), warning: decision.Allowed == false);
            return false;
        }
        // Cargo picked up but not yet saved is saved first, so the wipe takes it and no late grant brings it back.
        CommitPickups(force: true);
        if (_pickups.Count > 0)
        {
            Notice("Refused: collected cargo is not saved yet; try again in a moment.", warning: true);
            return false;
        }
        // The join warp is resolved before anything is saved, and its ship condition (the hull as flown, the entry position) goes into the
        // same save as the team and the hold wipe: either all three are saved or none, so a relaunch can never restore the new team at
        // the old station position (review R1-1). The new world is then built with the same world id, so it places the ship at that spot.
        var worldId = _smokeProfileRoot is null ? Guid.NewGuid() : SmokeWorldId(_smokeWorlds + 1);
        var entry = ResolveEntry(worldId, decision.Target!.Index, afterDestruction: false);
        var destination = new ShipCondition(_world.Player.Hull, entry.X, entry.Y, entry.Heading, ShipPlacement.CoordinateVersionFor(_map));
        var outcome = Await(TeamSwitch.SwitchAsync(_teams, _session, LocalProfileId, team, _world.Player.Energy, terrainAllows, destination));
        if (!outcome.Succeeded)
        {
            Notice(TeamSwitchText(outcome.Refusal, outcome.Team) + (outcome.SaveReason != RejectionReason.None ? $" ({outcome.SaveReason})" : ""), warning: true);
            if (outcome.SaveReason is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict) ReloadProfile();
            return false;
        }
        AssignTeam(outcome.Team);
        // The ship keeps its hull (a switch is no repair); the new world places it through the team's warp group and fills the reactor.
        var hull = _world.Player.Hull;
        _world = NewWorld(restoreSavedShip: false, loadSector: false, presetWorldId: worldId);
        _world.RestorePlayer(new System.Numerics.Vector2(destination.X, destination.Y), destination.Heading, hull);
        _view.SetWorld(_world);
        _paused = false;
        _hud.SetMenuVisible(false);
        SaveSector(); // the ship condition is already saved with the team
        ReconcileHold();
        var lost = outcome.Wiped.Sum(w => w.Value);
        Notice($"Joined {outcome.Team!.Name}." + (lost > 0 ? $" The join dropped {lost:N0} cargo unit{(lost == 1 ? "" : "s")} from your hold: {string.Join(", ", outcome.Wiped.Select(w => $"{w.Value} {_stationDefinition.NameOf(w.Key)}"))}." : ""));
        return true;
    }

    private static string TeamSwitchText(TeamSwitchRefusal refusal, TeamDefinition? team) => refusal switch
    {
        TeamSwitchRefusal.Disabled => "Manual team switching is disabled.",
        TeamSwitchRefusal.WrongTerrain => "Can't change team from this terrain; fly into a SpaceDock store zone first.",
        TeamSwitchRefusal.NotEnoughEnergy => $"Cannot switch teams unless you have at least {TeamSwitch.MinimumEnergy} energy.",
        TeamSwitchRefusal.TeamFull => team is null ? "Every station team is full." : $"{team.Name} is full.",
        TeamSwitchRefusal.NotChoosable => "That team cannot be joined by hand.",
        TeamSwitchRefusal.NotInSector => "You are not in the sector.",
        TeamSwitchRefusal.IdentityMismatch => "The team change was refused: it is not this pilot's profile.",
        _ => "The team change was not saved.",
    };

    private void ResetSector()
    {
        // A destroyed ship respawns only through its saved destruction (20% of credits); a reset is never a free way round it.
        if (_world.Player.IsDestroyed && CommitDestruction()) return;
        if (_world.Player.IsDestroyed)
        {
            Notice("The ship's destruction is not saved yet; it respawns as soon as it is.", warning: true);
            return;
        }
        // A reset only puts the player's ship back at the spawn. The sector itself (targets, their respawn timer, piles, mineral
        // field) carries on exactly as it was, so resetting cannot re-arm kill rewards or refill cargo (owner rule, Nov 2 2026).
        // The ship keeps its hull damage too, so a reset is not a free repair (Steve, Nov 3 2026).
        var hull = _world.Player.Hull;
        _world = NewWorld(restoreSavedShip: false, loadSector: false);
        _world.RestorePlayer(_world.Player.Position, _world.Player.Heading, hull);
        _view.SetWorld(_world);
        _paused = false;
        _hud.SetMenuVisible(false);
        SaveShip();
    }

    // ---- Profile and station (queue M8) ------------------------------------------------------------------

    private float PlayerX => _world.Player.Position.X;
    private float PlayerY => _world.Player.Position.Y;
    public StationProfileSession? Session => _session;
    public StationScreen Station => _stationScreen;
    public bool StationVisible => _stationVisible;
    public bool AtRefinery => _stationVisible && _dockedSite?.Service == SiteServices.Refine;
    /// <summary>The site the open station screen belongs to; null while undocked.</summary>
    public ServiceSite? DockedSite => _stationVisible ? _dockedSite : null;
    public TeamDefinition? Team => _team;
    public string ProfileStatus => _profileStatus;
    public string ProfileRoot => _profileRoot;
    public bool Paused => _paused;

    /// <summary>Opens the single-owner local save and the authoritative station services; failures leave services offline.</summary>
    private void OpenProfile()
    {
        _session = null;
        _newPilot = null;
        try
        {
            _repository = FileProfileRepository.Open(_profileRoot, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn);
            // The sector file shares the save folder's single-owner lock: a second client never reads or writes it.
            _sectorStore = new SectorStateStore(_profileRoot);
            var session = new StationProfileSession(_repository, _stationDefinition, _catalog.Ship.Id, _catalog.Ship.Cargo.Capacity) { KillReward = _killReward };
            var outcome = Await(session.OpenAsync(LocalProfileId));
            _profileOutcome = outcome.Message;
            if (outcome.Succeeded) _session = session;
            else if (outcome.Status == ProfileLoadStatus.NotFound)
            {
                _newPilot = session;
                _profileOutcome = "New pilot: choose a ship to begin.";
            }
        }
        catch (ProfileRepositoryLockedException)
        {
            _profileOutcome = "Another client owns this save folder; station services are offline.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _profileOutcome = $"Save folder unavailable ({exception.Message}); station services are offline.";
        }
        _profileStatus = _profileOutcome;
    }

    /// <summary>Exit/relaunch boundary used by the smoke test: drops every in-memory service and reopens the save folder.</summary>
    public void ReopenProfileFromDisk() => ReopenProfileFromDisk(_profileRoot);

    /// <summary>The same, opening another save folder.</summary>
    public void ReopenProfileFromDisk(string profileRoot)
    {
        if (_stationVisible) SetStationVisible(false); // undocking saves the ship; otherwise reopen exactly what is on disk
        // What a quit does (see _ExitTree), then forget everything held in memory, as a relaunched process would.
        CommitKills(force: true);
        CommitPickups(force: true);
        SaveSector();
        // Drop the old world before the observers restart, so NewWorld's final commits cannot re-observe its pickups and kills
        // from sequence 0 (review R1-2); everything owed comes back from the sector file instead.
        _world = null!;
        _pickups.StartNewWorld();
        _pendingKills.Clear();
        _killsSeen = 0;
        _repository?.Dispose();
        _repository = null;
        _sectorStore = null;
        _profileRoot = profileRoot;
        OpenProfile();
        // A relaunched process knows nothing of the old roster: it joins again and the profile's chosen team (Free Traders) is kept.
        _teams = new TeamRoster(_teams.Teams);
        AssignTeam(TeamSwitch.Restore(_teams, LocalProfileId, _session?.Profile?.ChosenTeam));
        FlyActiveShip();
        _world = NewWorld(restoreSavedShip: true, loadSector: true);
        _view.SetWorld(_world);
    }

    public void ReloadProfile()
    {
        if (_session is null)
        {
            ReopenProfileFromDisk();
            return;
        }
        var outcome = Await(_session.ReloadAsync());
        _profileOutcome = _profileStatus = outcome.Message;
        if (!outcome.Succeeded) _session = null;
        // Unsaved pickups stay queued (and in the hold) and are granted with their own ids, so a reload loses nothing.
        ReconcileHold();
        ApplyUpgrades();
    }

    /// <summary>
    /// Ship definition with the profile's active upgrades applied (NEW/provisional effects, see UpgradeEffects) and the gun the
    /// profile has fitted to this hull (see WeaponFitting).
    /// </summary>
    private GameCatalog EffectiveCatalog()
    {
        var catalog = new GameCatalog(
            UpgradeEffects.Apply(_catalog.Ship, _stationDefinition, _session?.Profile?.Upgrades ?? Enumerable.Empty<string>()),
            _catalog.Weapon, _catalog.Sector);
        return _session?.FittedWeapon(WeaponFitting.GunSlot) is { } gun && gun.Id != catalog.Weapon.Id ? catalog.WithWeapon(_weapons[gun.Id]) : catalog;
    }

    /// <summary>The bomb projector the profile has fitted to this hull, or null.</summary>
    private WeaponDefinition? FittedBomb() => _session?.FittedWeapon(WeaponFitting.BombSlot) is { } bomb ? _weapons[bomb.Id] : null;

    /// <summary>The missile launcher the profile has fitted to this hull, or null.</summary>
    private WeaponDefinition? FittedMissile() => _session?.FittedWeapon(WeaponFitting.MissileSlot) is { } launcher ? _weapons[launcher.Id] : null;

    /// <summary>The defensive weapon the profile has fitted to this hull, or null.</summary>
    private WeaponDefinition? FittedDefense() => _session?.FittedWeapon(WeaponFitting.DefenseSlot) is { } defense ? _weapons[defense.Id] : null;

    /// <summary>Tells the player when cargo collected in a sector could not be saved before that sector instance ended.</summary>
    private void WarnLostPickups(IReadOnlyList<CargoPickup> lost, string why)
    {
        if (lost.Count == 0) return;
        var units = lost.Sum(p => p.Quantity);
        var names = string.Join(", ", lost.GroupBy(p => p.ItemId).Select(g => $"{_stationDefinition.NameOf(g.Key)} x{g.Sum(p => p.Quantity)}"));
        var message = $"{units} collected cargo unit{(units == 1 ? "" : "s")} {why} ({names}).";
        _profileStatus = $"{_profileStatus}\n{message}";
        Notice(message, warning: true);
    }

    private void Notice(string text, bool warning = false)
    {
        _hud?.SetNotice(text, warning);
        _noticeExpiresMs = Time.GetTicksMsec() + NoticeDurationMs;
    }

    /// <summary>
    /// Pays the kill reward for every target the player destroyed, oldest first, through the idempotent transaction core.
    /// On a refusal the kill stays queued and is retried once a second with the same transaction id, so a retry after a lost
    /// acknowledgement is recognised as a duplicate and never paid twice.
    /// </summary>
    private void CommitKills(bool force = false)
    {
        if (_world is null) return;
        if (!SaveSectorIfChanged(force)) return; // a kill is paid only once the sector that lost the target is saved
        if (_session?.Profile is null || _pendingKills.Count == 0 || (!force && _world.TickNumber < _nextKillRetryTick)) return;
        while (_pendingKills.Count > 0)
        {
            var (instance, kill) = _pendingKills[0];
            var result = Await(_session.GrantKillRewardAsync(instance, kill));
            if (result is null || result.Status == TransactionStatus.Applied || result.Reason == RejectionReason.TransactionIdReused)
            {
                _pendingKills.RemoveAt(0);
                if (result is { Status: TransactionStatus.Applied, IsReplay: false })
                    Notice($"Target destroyed: +{result.CurrencyDelta:N0} credits (saved at revision {result.Revision}).");
                continue;
            }
            Notice($"Kill reward is not saved yet ({result.Reason}); retrying.", warning: true);
            _nextKillRetryTick = _world.TickNumber + WorldSimulation.TickRate;
            if (result.Reason is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict or RejectionReason.ProfileNotOpen)
            {
                var reload = Await(_session.ReloadAsync());
                if (!reload.Succeeded) _profileOutcome = reload.Message;
            }
            return;
        }
    }

    public int PendingKillRewards => _pendingKills.Count;
    public string SectorInstanceId => _sectorInstanceId;

    /// <summary>
    /// Builds a new world that continues the sector (owner rule, November 2, 2026: the world keeps its state for as long as the
    /// server runs). A reset (<paramref name="loadSector"/> false) carries the live world's sector over; a launch or reopen
    /// loads the saved sector from the save folder, lets the target respawn timer run for the real time that passed since it
    /// was saved, and requeues the rewards that were taken from it but not yet saved to the profile. Only a save folder with
    /// no sector file (or an unreadable one, which is quarantined) starts a fresh sector with a new sector instance id.
    /// </summary>
    private WorldSimulation NewWorld(bool restoreSavedShip, bool loadSector, bool afterDestruction = false, Guid? presetWorldId = null)
    {
        // Give the outgoing world's unpaid kills and unsaved pickups one last try; whatever is still unsaved stays queued.
        CommitKills(force: true);
        CommitPickups(force: true);
        SectorSnapshot? sector = null;
        var offline = TimeSpan.Zero;
        if (!loadSector && _world is not null) sector = _world.CaptureSector();
        else if (LoadSector() is { } saved)
        {
            sector = saved.Sector;
            _sectorInstanceId = saved.SectorInstanceId;
            offline = _sectorStore!.UtcNow - saved.SavedAtUtc;
            _pickups.Restore(saved.PendingPickups.Where(p => p.ProfileId == LocalProfileId).Select(p => (p.WorldInstanceId, p.Pickup)));
            foreach (var kill in saved.PendingKills.Where(k => k.ProfileId == LocalProfileId))
                if (!_pendingKills.Contains((kill.SectorInstanceId, kill.Kill))) _pendingKills.Add((kill.SectorInstanceId, kill.Kill));
            _otherPilotsPickups = saved.PendingPickups.Where(p => p.ProfileId != LocalProfileId).ToArray();
            _otherPilotsKills = saved.PendingKills.Where(k => k.ProfileId != LocalProfileId).ToArray();
        }
        else
        {
            _sectorInstanceId = Guid.NewGuid().ToString("N");
            _otherPilotsPickups = [];
            _otherPilotsKills = [];
        }
        _pickups.ContinueInNewWorld();
        _nextPickupRetryTick = _nextPickupRetryTick == long.MaxValue ? long.MaxValue : 0;
        _nextKillRetryTick = 0;
        _killsSeen = 0;
        _playCatalog = EffectiveCatalog();
        _lastShipSaveTick = 0;
        // Pickup ids key on a new id for every world, never on the sector instance (pickup sequences restart per world, R1-1).
        // The id also seeds the mineral placement of a fresh sector; a continued sector keeps its own random state. The salt
        // comes from the id's own bytes, so a logged world id replays its placement. Smoke runs number their worlds instead of
        // drawing random ids, so every acceptance run lays the field out the same way.
        var worldId = presetWorldId ?? (_smokeProfileRoot is null ? Guid.NewGuid() : SmokeWorldId(++_smokeWorlds));
        if (presetWorldId is not null && _smokeProfileRoot is not null) _smokeWorlds++;
        _worldInstanceId = worldId.ToString("N");
        // A pilot entering the sector, or whose ship was destroyed, is placed by the original warp group (RT-F052), drawn by the
        // server from the world id so a logged id replays it. A saved ship position is still restored below (ShipPlacement).
        if (_map is not null && _team is { } warpTeam)
        {
            var entry = ResolveEntry(worldId, warpTeam.Index, afterDestruction);
            _playCatalog = new GameCatalog(_playCatalog.Ship, _playCatalog.Weapon, _playCatalog.Sector with { PlayerSpawn = entry });
        }
        var minerals = _minerals?.ForWorld(BitConverter.ToUInt64(worldId.ToByteArray(), 0));
        var meteors = _meteors?.ForWorld(BitConverter.ToUInt64(worldId.ToByteArray(), 8));
        _showersSeen = 0;
        var satellites = _satellites?.ForWorld(BitConverter.ToUInt64(worldId.ToByteArray(), 4));
        _satelliteKillsSeen = 0;
        _satelliteAnnouncementsSeen = 0;
        // The hold is the saved inventory plus the pickups still owed to the profile.
        var hold = _pickups.HoldContents(new Dictionary<string, int>(AuthoritativeHold()), _session?.Profile?.AppliedTransactions.Select(t => t.TransactionId));
        var world = new WorldSimulation(_playCatalog, _cargo, hold, minerals: minerals, map: _map, meteors: meteors, satellites: satellites, structures: _stationDefinition.PlayerStructures,
            playerMines: _stationDefinition.MinesFor(ActiveHullId), mineKinds: _stationDefinition.Mines)
        {
            // The pilot's own team's satellites hold their fire and let the pilot's shots through (emulator isValidTarget).
            PlayerTeam = _team?.Index,
            PilotId = LocalProfileId,
            PilotOrigin = LocalInstallOrigin,
        };
        world.ApplyPlayerBomb(FittedBomb());
        world.ApplyPlayerMissile(FittedMissile());
        world.ApplyPlayerDefense(FittedDefense());
        if (sector is not null && !world.RestoreSector(sector))
            Notice("The saved sector belongs to another sector and was not used.", warning: true);
        // Real time keeps running toward a pending target respawn while nobody is in the sector (owner rule, Nov 1 2026).
        if (offline > TimeSpan.Zero) world.ElapseWithoutTicking((int)Math.Min(int.MaxValue, Math.Ceiling(offline.TotalSeconds * WorldSimulation.TickRate)));
        _sectorSavedWorld = null;
        if (restoreSavedShip && _session?.Profile?.Ship is { } ship)
        {
            // Each saved ship carries its own coordinate version (review R1-2): one saved in the old practice sector keeps its
            // hull and heading but starts at the spawn, whichever ship it is and whenever it is next flown.
            if (world.RestorePlayer(ShipPlacement.Position(ship, _map, world.Player.Position), ship.Heading, ship.Hull))
                world.ContinuePlayerStillness(ShipPlacement.StillTicks(ship, ClockUtcNow)); // the dock clock ran on while it was parked
        }
        return world;
    }

    /// <summary>The server-drawn warp spawn for a pilot of <paramref name="team"/> in the world with this id (same draw for the same id).</summary>
    private SpawnDefinition ResolveEntry(Guid worldId, int team, bool afterDestruction)
    {
        var sector = EffectiveCatalog().Sector;
        var warpRandom = new SeededWarpRandom(BitConverter.ToUInt64(worldId.ToByteArray(), 8) ^ 0x57415250UL);
        return afterDestruction ? TeamEntry.Respawn(sector, _map, team, 1, warpRandom) : TeamEntry.Enter(sector, _map, team, 1, warpRandom);
    }

    /// <summary>
    /// After an upgrade purchase or reload: swaps the player's statistics in place, so piles, targets, position and a destroyed
    /// ship's state are untouched (review R2-2).
    /// </summary>
    private void ApplyUpgrades()
    {
        _playCatalog = EffectiveCatalog();
        _world.ApplyPlayerDefinition(_playCatalog.Ship);
        _world.ApplyPlayerWeapon(_playCatalog.Weapon);
        _world.ApplyPlayerBomb(FittedBomb());
        _world.ApplyPlayerMissile(FittedMissile());
        _world.ApplyPlayerDefense(FittedDefense());
    }

    /// <summary>The saved sector, or null (with a notice when it was unreadable) when the sector must start afresh.</summary>
    private SectorStateDocument? LoadSector()
    {
        if (_sectorStore is null) return null;
        try
        {
            // The sector this save folder knew before the full-size map is carried over only when the map's sector was never
            // saved here; a corrupt map save starts afresh and never rewinds to the older one (review R1-1). Its piles are moved
            // onto the map by RestoreSector, so moving to the original map never refills the field or drops a pile.
            var result = _map is not null ? _sectorStore.LoadOrMigrate(_catalog.Sector.Id, LegacySectorId) : _sectorStore.Load(_catalog.Sector.Id);
            if (result.Status is SectorStateLoadStatus.Corrupt or SectorStateLoadStatus.RecoveredFromBackup)
            {
                _profileStatus = $"{_profileStatus}\n{result.Message}";
                Notice(result.Message, warning: true);
            }
            if (result.Status == SectorStateLoadStatus.Migrated)
                Notice("The sector was moved onto the full-size Rogue map; ships saved in the old sector start at Cold Harbor.");
            return result.Document;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Notice($"Sector state could not be read ({exception.Message}); the sector starts afresh.", warning: true);
            return null;
        }
    }

    /// <summary>Shows the sector message of each standing meteor shower that appeared since the last call (LIO f[23], "Meteor Shower Detected!").</summary>
    private void AnnounceMeteorShowers()
    {
        foreach (var message in _world.TakeMeteorShowerAnnouncements(ref _showersSeen)) Notice(message, warning: true);
    }

    /// <summary>Names each defense satellite the pilot destroyed since the last call (NEW message; the original text is not known).</summary>
    private void AnnounceSatelliteKills()
    {
        for (; _satelliteKillsSeen < _world.DefenseSatelliteKills.Count; _satelliteKillsSeen++)
        {
            var kill = _world.DefenseSatelliteKills[_satelliteKillsSeen];
            if (kill.HostileToAll)
            {
                Notice($"Destroyed a {kill.StructureName ?? "Null structure"}.");
                continue;
            }
            var team = _teams?.Teams.FirstOrDefault(t => t.Index == kill.Team)?.Name ?? $"team {kill.Team}";
            Notice(kill.StructureName is { } structure ? $"Destroyed {team}'s {structure}." : $"Destroyed a {team} defense satellite.");
        }
    }

    /// <summary>Shows each spawner warning (LIO f[23], "Attention! A Null Death Orb has been detected! All pilots on alert!") that appeared since the last call.</summary>
    private void AnnounceDefenseStructures()
    {
        for (; _satelliteAnnouncementsSeen < _world.DefenseSatelliteAnnouncements.Count; _satelliteAnnouncementsSeen++)
            Notice(_world.DefenseSatelliteAnnouncements[_satelliteAnnouncementsSeen].Text, warning: true);
    }

    /// <summary>Queues the pickups and kills the world recorded since the last call.</summary>
    private void ObserveWorld()
    {
        _pickups.Observe(_worldInstanceId, _world.Pickups);
        for (; _killsSeen < _world.Kills.Count; _killsSeen++) _pendingKills.Add((_sectorInstanceId, _world.Kills[_killsSeen]));
    }

    /// <summary>
    /// Saves the sector when the world has recorded a pickup or kill since the last sector save. Rewards are granted only after
    /// this returns true, so a crash between the two saves can neither refill the sector nor lose the reward (it is requeued
    /// from the sector file). Without a save folder nothing can be granted, so there is nothing to protect.
    /// </summary>
    private bool SaveSectorIfChanged(bool force = false)
    {
        if (_world is null) return true;
        if (force) _world.RecordAmmoUse();
        ObserveWorld();
        if (ReferenceEquals(_sectorSavedWorld, _world) && _sectorSavedPickups == _world.Pickups.Count && _sectorSavedKills == _world.Kills.Count)
            return true;
        // Coalesce: inside the interval the new rewards simply wait (they are in the hold and queued) for the next save.
        if (!force && ReferenceEquals(_sectorSavedWorld, _world) && _world.TickNumber - _sectorSavedTick < SectorSaveIntervalTicks)
            return false;
        return SaveSector();
    }

    /// <summary>Writes the sector state (on every pickup and kill, pause, dock, undock, reset, quit and every ten seconds of flight).</summary>
    private bool SaveSector()
    {
        if (_world is null || _sectorStore is null) return _sectorStore is null;
        _world.RecordAmmoUse(); // the saved sector must owe every round fired in it
        ObserveWorld();
        try
        {
            _sectorStore.Save(new SectorStateDocument(_sectorInstanceId, _sectorStore.UtcNow, _world.CaptureSector(),
                _otherPilotsPickups.Concat(_pickups.Pending.Select(p => new PendingPickupGrant(LocalProfileId, p.WorldInstanceId, p.Pickup))).ToArray(),
                _otherPilotsKills.Concat(_pendingKills.Select(k => new PendingKillGrant(LocalProfileId, k.SectorInstanceId, k.Kill))).ToArray()));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _profileStatus = $"Sector state could not be saved ({exception.Message}); rewards wait until it is.";
            return false;
        }
        _sectorSavedWorld = _world;
        _sectorSavedPickups = _world.Pickups.Count;
        _sectorSavedKills = _world.Kills.Count;
        _sectorSavedTick = _world.TickNumber;
        return true;
    }

    /// <summary>
    /// Saves the sector, then hull and position to the profile (on pause, dock, undock, repair, reset, quit and every ten seconds
    /// of flight). Returns the refusal when the ship condition could not be saved, so a ship change can stop instead of parking
    /// the last saved (possibly healthier) condition, which would be a free repair. Null means saved, or nothing to save.
    /// </summary>
    public RejectionReason? SaveShip()
    {
        SaveSector();
        if (_session?.Profile is null || _world is null) return null;
        var player = _world.Player;
        if (player.IsDestroyed) return null; // a wreck is recorded as a destruction (CommitDestruction), never saved as a condition
        // A pilot in spectator mode comes back at the team's entry warp, so the ship is saved there; otherwise it is saved where it is,
        // with when it last moved, so the 60-second dock clock keeps running while the pilot is away.
        var (x, y, heading) = _world.PlayerIsSpectator && SpectatorEntry() is var spawn ? (spawn.X, spawn.Y, spawn.Heading) : (player.Position.X, player.Position.Y, player.Heading);
        var stillSince = _world.PlayerIsSpectator ? (DateTimeOffset?)null : ShipPlacement.StillSince(_world.PlayerStillTicks, ClockUtcNow);
        var result = Await(_session.SaveShipAsync(player.Hull, x, y, heading, ShipPlacement.CoordinateVersionFor(_map), stillSince));
        if (!result.Saved) _profileStatus = $"Ship condition could not be saved ({result.Reason}).";
        _lastShipSaveTick = _world.TickNumber;
        return result.Saved ? null : result.Reason;
    }

    private IEnumerable<KeyValuePair<string, int>> AuthoritativeHold() =>
        (_session?.Profile?.Inventory ?? Enumerable.Empty<KeyValuePair<string, int>>())
            .Where(entry => _cargo.IsKnown(entry.Key) && entry.Value > 0);

    /// <summary>The world hold is always the saved inventory plus the pickups still waiting to be saved.</summary>
    private void ReconcileHold()
    {
        // Rounds fired but not recorded yet must be owed first, or the saved inventory would put them back in the hold.
        _world.RecordAmmoUse();
        ObserveWorld();
        _world.Cargo.ReplaceContents(_pickups.HoldContents(new Dictionary<string, int>(AuthoritativeHold()),
            _session?.Profile?.AppliedTransactions.Select(t => t.TransactionId)).ToArray());
    }

    /// <summary>
    /// Saves every pickup the world recorded (queue M7 mining slice) through the idempotent transaction core, one grant per
    /// pickup with a stable id. On a refusal the pickup stays queued and in the hold and is retried once a second (after
    /// reloading the profile when the save itself failed), so neither a failed save nor a reload loses or duplicates cargo.
    /// </summary>
    private void CommitPickups(bool force = false)
    {
        if (_world is null) return;
        if (!SaveSectorIfChanged(force)) return; // cargo is granted only once the sector that lost the pile is saved
        if (_session?.Profile is null || _pickups.Count == 0 || _nextPickupRetryTick == long.MaxValue
            || (!force && _world.TickNumber < _nextPickupRetryTick)) return;
        var outcome = Await(_pickups.CommitAsync(_session));
        if (outcome.Replayed.Count > 0 || outcome.Refused.Count > 0) ReconcileHold();
        WarnLostPickups(outcome.Refused.Select(r => r.Pickup).ToArray(), $"could not be stored ({string.Join(", ", outcome.Refused.Select(r => r.Reason).Distinct())})");
        var mined = outcome.Applied.Where(p => p.IsMineral).ToArray();
        if (mined.Length > 0)
            Notice($"Mined {string.Join(", ", mined.GroupBy(p => p.ItemId).Select(g => $"{g.Sum(p => p.Quantity)} {_stationDefinition.NameOf(g.Key)}"))} (saved at revision {_session.Profile!.Revision}).");
        if (outcome.Blocked is not { } reason)
        {
            if (_nextPickupRetryTick > 0) _profileStatus = _profileOutcome;
            _nextPickupRetryTick = 0;
            return;
        }
        _profileStatus = $"Collected cargo is not saved yet ({reason}); it stays in the hold and saving is retried.";
        _nextPickupRetryTick = _world.TickNumber + WorldSimulation.TickRate;
        if (reason is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict or RejectionReason.ProfileNotOpen)
        {
            var reload = Await(_session.ReloadAsync());
            if (!reload.Succeeded) _profileOutcome = reload.Message;
        }
    }

    // ---- Owned ships (Steve, Nov 3 2026) -------------------------------------------------------------------

    /// <summary>The hull id the player flies: the profile's active ship when it has a flyable definition, otherwise the starter.</summary>
    public string ActiveHullId => _session?.Profile?.ShipHullId is { } hull && _shipCatalogs.ContainsKey(hull) ? hull : _roster.StarterHullId;
    public bool ShipPickerVisible => _shipPickerVisible;
    public ShipPicker Picker => _shipPicker;
    public bool DestructionPending => _pendingDestruction is not null;

    /// <summary>Points the catalog, hold rules and the session's cargo cap at the active ship.</summary>
    private void FlyActiveShip()
    {
        _catalog = _shipCatalogs[ActiveHullId];
        _cargo = _stationDefinition.CreateCargoCatalog(_catalog.Ship.Cargo.Capacity);
        _session?.FlyShip(_catalog.Ship.Cargo.Capacity);
    }

    private DateTimeOffset ClockUtcNow => _sectorStore?.UtcNow ?? DateTimeOffset.UtcNow;

    /// <summary>
    /// The 60-second dock rule (CFG MaxTimeAllowed on the Repair Docks and Trade Zones): shows the world's half-time warning, and
    /// when the world sends the pilot to spectator mode, closes whatever screen is open, saves the ship at the team's entry warp and
    /// shows the ship picker, which is how a spectator enters again. The world decides both; this only displays them.
    /// </summary>
    private void ObserveDockTime()
    {
        if (_world is null) return;
        if (!ReferenceEquals(_world, _dockWorld))
        {
            _dockWorld = _world;
            _dockWarningsSeen = 0;
        }
        if (_world.DockTimeWarnings > _dockWarningsSeen)
        {
            _dockWarningsSeen = _world.DockTimeWarnings;
            if (!_world.PlayerIsSpectator)
                Notice(string.Format(System.Globalization.CultureInfo.InvariantCulture, WorldSimulation.DockTimeWarningFormat, _world.DockTimeLimitSecondsHere / 2), warning: true);
        }
        if (!_world.PlayerIsSpectator)
        {
            _spectatorShown = false;
            _spectatorEntry = null;
            return;
        }
        if (_spectatorShown) return;
        _spectatorShown = true;
        if (_stationVisible) SetStationVisible(false);
        if (_inspectionVisible) SetInspectionVisible(false);
        if (_paused)
        {
            _paused = false;
            _hud.SetMenuVisible(false);
        }
        SetSectorMapVisible(false);
        SaveShip(); // saved at the team's entry warp, where it comes back
        Notice(WorldSimulation.SentToSpectatorMessage, warning: true);
        if (_session?.Profile is { OwnedShips.Count: > 0 })
        {
            ShowShipPicker();
            _shipPicker.SetStatus($"{WorldSimulation.SentToSpectatorMessage} Choose a ship to enter.", error: true);
            return;
        }
        // Offline there is no picker: the ship enters again at once, at the team's entry warp.
        var spawn = SpectatorEntry();
        _world.ReturnFromSpectator(new System.Numerics.Vector2(spawn.X, spawn.Y), spawn.Heading);
        _spectatorEntry = null;
        _spectatorShown = false;
        Notice($"{WorldSimulation.SentToSpectatorMessage} Back at your team's entry point.", warning: true);
    }

    public bool PlayerIsSpectator => _world.PlayerIsSpectator;

    /// <summary>
    /// Where the pilot in spectator mode enters again: the emulator's unspec is an arena entry, so it goes through the team's entry
    /// warp group like any other (RT-F052). Drawn once per stay in spectator mode, so the saved ship, a relaunch and the ship
    /// picker all agree on the point.
    /// </summary>
    private SpawnDefinition SpectatorEntry()
    {
        if (_team is not { } team) return _catalog.Sector.PlayerSpawn;
        return _spectatorEntry ??= ResolveEntry(_smokeProfileRoot is null ? Guid.NewGuid() : SmokeWorldId(_smokeWorlds + 1), team.Index, afterDestruction: false);
    }

    public void ShowShipPicker()
    {
        _startingOver = false;
        _startOverHull = null;
        ShipDefinition? DefinitionOf(string id) => _shipCatalogs.TryGetValue(id, out var c) ? c.Ship : null;
        if (_newPilot is not null)
        {
            SetSectorMapVisible(false);
            _shipPicker.ShowStartingShips(_roster, DefinitionOf);
        }
        else
        {
            if (_session?.Profile is not { } profile || profile.OwnedShips.Count == 0) return; // offline: keep flying the starter
            SetSectorMapVisible(false);
            _shipPicker.Show(profile, _roster, DefinitionOf, ActiveHullId);
        }
        _shipPickerVisible = true;
        _hud.Visible = false;
    }

    /// <summary>
    /// Flies the chosen owned ship: the server parks the current ship with its saved condition and makes the chosen one active,
    /// then the world is rebuilt (the sector carries on unchanged) with the chosen ship where it was parked.
    /// </summary>
    public void ChooseShip(string hullId)
    {
        if (_newPilot is not null)
        {
            StartNewPilot(hullId);
            return;
        }
        if (_startingOver)
        {
            StartOver(hullId);
            return;
        }
        if (_session?.Profile is null) return;
        if (!_shipCatalogs.ContainsKey(hullId))
        {
            _shipPicker.SetStatus("That hull cannot be flown yet.", error: true);
            return;
        }
        var wasSpectator = _world.PlayerIsSpectator; // read before a different ship rebuilds the world (review R1-1)
        if (hullId != _session.Profile.ShipHullId)
        {
            if (SaveShip() is { } unsaved) // the ship left behind is parked exactly as it is now, or not at all
            {
                _shipPicker.SetStatus($"Could not switch ships: the current ship could not be saved ({unsaved}).", error: true);
                if (unsaved is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict) ReloadProfile();
                return;
            }
            var result = Await(_session.SelectShipAsync(hullId));
            if (!result.Saved)
            {
                _shipPicker.SetStatus($"Could not switch ships ({result.Reason}).", error: true);
                if (result.Reason is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict) ReloadProfile();
                return;
            }
            FlyActiveShip();
            _world = NewWorld(restoreSavedShip: true, loadSector: false);
            _view.SetWorld(_world);
        }
        // The chosen ship enters the game with the hull it was saved with: a damaged ship stays damaged across a relaunch or a
        // ship pick and is repaired at the station's Full Repair for 500 credits (Steve, Nov 4 2026). A ship never flown (new or
        // just bought) and a ship respawned after destruction have no saved condition, so they start at full hull.
        // Choosing a ship is how a spectator enters again (CFG ExitSpectatorMessage: "You must choose a ship before you can enter.
        // Press f11."): the emulator's unspec re-enters the arena, so the ship comes back through the team's entry warp, still damaged. That
        // holds for whichever ship was chosen: another one leaves the place it was parked and keeps its own hull.
        var entry = SpectatorEntry();
        var entryPosition = new System.Numerics.Vector2(entry.X, entry.Y);
        var returned = _world.ReturnFromSpectator(entryPosition, entry.Heading)
            || (wasSpectator && _world.RestorePlayer(entryPosition, entry.Heading, _world.Player.Hull));
        if (returned) _spectatorShown = false;
        _spectatorEntry = null;
        SaveShip();
        _shipPickerVisible = false;
        _shipPicker.Visible = false;
        _hud.Visible = !_stationVisible && !_inspectionVisible;
        Notice(returned ? $"Flying the {_catalog.Ship.Name}, back from spectator mode at your team's entry point." : $"Flying the {_catalog.Ship.Name}.");
    }

    /// <summary>
    /// A new pilot's first ship: the server creates the profile in the chosen hull, and only then does the pilot enter, at the
    /// team's entry warp with a full hull.
    /// </summary>
    private void StartNewPilot(string hullId)
    {
        var outcome = Await(_newPilot!.CreateInShipAsync(LocalProfileId, hullId, _roster));
        _profileOutcome = _profileStatus = outcome.Message;
        if (!outcome.Succeeded)
        {
            _shipPicker.SetStatus($"Could not start: {outcome.Message}", error: true);
            return;
        }
        _session = _newPilot;
        _newPilot = null;
        FlyActiveShip();
        _world = NewWorld(restoreSavedShip: true, loadSector: false);
        _view.SetWorld(_world);
        SaveShip();
        _shipPickerVisible = false;
        _shipPicker.Visible = false;
        _hud.Visible = !_stationVisible && !_inspectionVisible;
        RefreshProfileViews();
        Notice($"Welcome, pilot. Flying the {_catalog.Ship.Name}.");
    }

    /// <summary>
    /// Opens the starting ship choice for the pilot who is playing (RT-F035, the original <c>?wipecharacter</c>). Nothing changes until a
    /// ship is pressed twice.
    /// </summary>
    public bool ShowStartOver()
    {
        if (_shipPickerVisible || _stationVisible || _inspectionVisible || _keyHelpVisible || _messagingHelp.Visible) return false;
        if (StartOverRefusal() is { } refusal)
        {
            Notice(refusal, warning: true);
            return false;
        }
        SetSectorMapVisible(false);
        _shipPicker.ShowStartingShips(_roster, id => _shipCatalogs.TryGetValue(id, out var c) ? c.Ship : null, startingOver: true);
        _startingOver = true;
        _startOverHull = null;
        _shipPickerVisible = true;
        _hud.Visible = false;
        return true;
    }

    private string? StartOverRefusal() =>
        _session?.Profile is null ? "Starting over needs the saved profile; station services are offline."
        : _world.Player.IsDestroyed || _pendingDestruction is not null ? "Refused: the ship's destruction must be saved first."
        : null;

    /// <summary>Closes the start-over choice; the pilot is unchanged and the pause menu, if it was open, is back.</summary>
    public void CancelStartOver()
    {
        if (!_startingOver) return;
        if (_session?.StartOverUnconfirmed == true)
        {
            // The profile may already be the new pilot's: the old ship must not fly on against it.
            FinishStartOver(Await(_session.ConfirmStartOverAsync()));
            if (!_startingOver || _session?.StartOverUnconfirmed == true) return;
        }
        CloseShipPicker();
        Notice("Nothing was changed.");
    }

    private void CloseShipPicker()
    {
        _startingOver = false;
        _startOverHull = null;
        _shipPickerVisible = false;
        _shipPicker.Visible = false;
        _hud.Visible = !_stationVisible && !_inspectionVisible;
    }

    /// <summary>The first press names the ship and asks again; the second press of the same ship starts over in it.</summary>
    private void StartOver(string hullId)
    {
        if (_session?.StartOverUnconfirmed == true)
        {
            FinishStartOver(Await(_session.ConfirmStartOverAsync()));
            return;
        }
        if (StartOverRefusal() is { } refusal)
        {
            _shipPicker.SetStatus(refusal, error: true);
            return;
        }
        if (_startOverHull != hullId)
        {
            _startOverHull = hullId;
            var name = _shipCatalogs.TryGetValue(hullId, out var chosen) ? chosen.Ship.Name : hullId;
            _shipPicker.SetStatus($"Delete this pilot and start over in the {name}? Press {name} again to confirm.", error: true);
            return;
        }
        // What the old pilot is owed or has used is settled on the old pilot, so nothing late reaches the new one.
        CommitKills(force: true);
        CommitPickups(force: true);
        // Saved twice, so that neither the sector file nor its backup still lists a reward of the old pilot: the profile remembers only
        // its latest transactions, and an older reward read back from either file would be paid to the new pilot.
        if (!SaveSector() || !SaveSector() || _pickups.Count > 0 || _pendingKills.Count > 0)
        {
            _shipPicker.SetStatus("Refused: collected cargo or a reward is not saved yet; try again in a moment.", error: true);
            return;
        }
        FinishStartOver(Await(_session!.StartOverAsync(hullId, _roster)));
    }

    /// <summary>Moves into the new pilot's world once the start over is known to be saved; otherwise says where things stand.</summary>
    private void FinishStartOver(ShipConditionResult result)
    {
        if (!result.Saved)
        {
            _startOverHull = null;
            _shipPicker.SetStatus(_session!.StartOverUnconfirmed
                ? "The save could not be checked, so it is not known yet whether this pilot was replaced. Press any button to check again."
                : $"Could not start over: {Describe(result.Reason)} This pilot is unchanged.", error: true);
            return;
        }
        // A new pilot has chosen no team: back to the balance rule, and in through that team's entry warp.
        _teams = new TeamRoster(_teams.Teams);
        AssignTeam(TeamSwitch.Restore(_teams, LocalProfileId, null));
        FlyActiveShip();
        _world = NewWorld(restoreSavedShip: true, loadSector: false);
        _view.SetWorld(_world);
        _paused = false;
        _hud.SetMenuVisible(false);
        CloseShipPicker();
        SaveSector();
        SaveShip();
        RefreshProfileViews();
        Notice($"Started over. Flying the {_catalog.Ship.Name}.");
    }

    /// <summary>
    /// Changes ships in a home store's hangar (Steve, Nov 4 2026). The ship flown in is parked here exactly as it is; the chosen
    /// ship keeps the hull it was parked with and launches from this dock, wherever it was parked before. Refused away from a
    /// store, and while the flown ship is destroyed, so a pilot cannot dodge a fight or the destruction penalty.
    /// </summary>
    public void SwitchShipInHangar(string hullId)
    {
        if (_session?.Profile is null || !_stationVisible) return;
        if (_world.Player.IsDestroyed || _pendingDestruction is not null)
        {
            _stationScreen.SetStatus("Refused: the ship's destruction must be saved first.", error: true);
            return;
        }
        if (!_shipCatalogs.ContainsKey(hullId))
        {
            _stationScreen.SetStatus("Refused: that hull cannot be flown yet.", error: true);
            return;
        }
        if (hullId == _session.Profile.ShipHullId) return;
        var dock = _world.Player.Position;
        var heading = _world.Player.Heading;
        if (SaveShip() is { } unsaved) // the ship left behind is parked here as it is now, or the switch does not happen
        {
            _stationScreen.SetStatus($"Refused: the ship you are flying could not be saved ({Describe(unsaved)}).", error: true);
            if (unsaved is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict) ReloadProfile();
            RefreshProfileViews(rebuildStation: true);
            return;
        }
        var result = Await(_session.SwitchShipAsync(hullId, dock.X, dock.Y));
        if (!result.Saved)
        {
            _stationScreen.SetStatus($"Refused: {Describe(result.Reason)}", error: true);
            if (result.Reason is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict) ReloadProfile();
            RefreshProfileViews(rebuildStation: true);
            return;
        }
        FlyActiveShip();
        _world = NewWorld(restoreSavedShip: true, loadSector: false);
        _world.RestorePlayer(dock, heading, _world.Player.Hull); // out of this dock, with the hull it was parked with
        _view.SetWorld(_world);
        // The chosen ship now launches from this dock; until that is saved, the profile still has it where it was parked.
        var launchUnsaved = SaveShip();
        ReconcileHold();
        _stationScreen.SetStatus(launchUnsaved is { } reason
            ? $"Now flying the {_catalog.Ship.Name}, but its launch from this hangar is not saved yet ({Describe(reason)}). Saving is retried."
            : $"Now flying the {_catalog.Ship.Name}. The ship you left is parked in this hangar.", error: launchUnsaved is not null);
        Notice($"Flying the {_catalog.Ship.Name}.");
        RefreshProfileViews(rebuildStation: true);
    }

    /// <summary>
    /// When the flown ship is destroyed, records the destruction once (stable id: world instance and tick) through the transaction
    /// core, which takes 20% of the credits held and saves before acknowledging; then the ship respawns at the spawn with a full
    /// hull, keeping weapons, upgrades and cargo (Steve, Nov 3 2026). A refused save is retried once a second with the same id,
    /// and the wreck stays down meanwhile: neither a reset, a pause nor a ship save can respawn it for free. Returns true once
    /// the ship has respawned.
    /// </summary>
    private bool CommitDestruction()
    {
        if (_world is null || !_world.Player.IsDestroyed) return false;
        _pendingDestruction ??= (_worldInstanceId, _world.TickNumber);
        if (_session?.Profile is null)
        {
            // Offline (no save folder): there is no wallet to charge; the unsaved hold spills into space with the ship.
            _pickups.StartNewWorld();
            // Bought items such as space mines stay with the pilot, as they do when the loss is saved (Steve, Nov 3 2026).
            SpillCargo(_world.Cargo.Items.Where(i => !_cargo.KeptOnDestruction(i.Key)).ToArray());
            Respawn($"Ship destroyed; its cargo{WreckNotice()} dropped where it died. Station services are offline, so no credits were charged.");
            return true;
        }
        if (_world.TickNumber < _nextDestructionRetryTick) return false;
        // Cargo picked up before the destruction is saved first, so the destruction removes it with the rest of the hold and
        // no late grant can bring it back after the respawn (Steve, Nov 3 2026: cargo is lost with the ship).
        CommitPickups(force: true);
        if (_pickups.Count > 0)
        {
            Notice("Ship destroyed; saving the cargo it held before recording the loss. Retrying.", warning: true);
            _nextDestructionRetryTick = _world.TickNumber + WorldSimulation.TickRate;
            return false;
        }
        var (world, tick) = _pendingDestruction.Value;
        var result = Await(_session.RecordShipDestroyedAsync(world, tick));
        if (result.Status != TransactionStatus.Applied)
        {
            Notice($"Ship destroyed; the loss is not saved yet ({result.Reason}). Retrying.", warning: true);
            _nextDestructionRetryTick = _world.TickNumber + WorldSimulation.TickRate;
            if (result.Reason is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict or RejectionReason.ProfileNotOpen)
            {
                var reload = Await(_session.ReloadAsync());
                if (!reload.Succeeded) _profileOutcome = reload.Message;
            }
            return false;
        }
        // The server removed exactly these units from the hold; they spill into space where the ship died (Steve, Nov 4 2026).
        var lost = result.ItemDeltas.Where(d => d.Value < 0).Select(d => KeyValuePair.Create(d.Key, -d.Value)).ToArray();
        SpillCargo(lost);
        var lostUnits = lost.Sum(d => d.Value);
        Respawn($"Ship destroyed: lost {-result.CurrencyDelta:N0} credits ({TransactionProcessor.DestructionPenaltyPercent}% of your credits) and dropped {lostUnits:N0} cargo unit{(lostUnits == 1 ? "" : "s")}{WreckNotice()} where it died. Respawned at full hull with all weapons and upgrades.");
        return true;
    }

    /// <summary>
    /// Places the destroyed ship's cargo, and the hull's own wreck (VEH f[68..69], RT-F043: every original hull leaves one
    /// Wreckage), as piles where it died, once per destruction (the drop id is the destruction's world and tick, so a retry or a
    /// relaunch can never place it twice). It runs only once the destruction is recorded, so the wreck is never dropped without
    /// the penalty, and the pilot who died can never collect their own hull's wreck (review R1-1), so a death never pays. The
    /// piles carry over into the respawned world and expire according to the terrain beneath each pile (720 s in open space).
    /// </summary>
    private void SpillCargo(IReadOnlyCollection<KeyValuePair<string, int>> items)
    {
        if (_world is null || _pendingDestruction is not { } destruction) return;
        var dropId = $"{destruction.WorldInstanceId}:{destruction.Tick}";
        if (items.Count > 0) _world.DropCargo(dropId, _world.Player.Position, items);
        _world.DropHullWreck(dropId, _world.Player.Position, _catalog.Ship.Wreck, LocalProfileId, LocalInstallOrigin);
    }

    /// <summary>", and N Wreckage" for the respawn notice when the flown hull leaves a wreck.</summary>
    private string WreckNotice() => _catalog.Ship.Wreck is { } wreck && _cargo.IsKnown(wreck.ItemId)
        ? $" and {wreck.Quantity:N0} {_stationDefinition.Goods.FirstOrDefault(g => g.Id == wreck.ItemId)?.Name ?? wreck.ItemId} from the hull"
        : "";

    private void Respawn(string message)
    {
        _pendingDestruction = null;
        _nextDestructionRetryTick = 0;
        _world = NewWorld(restoreSavedShip: false, loadSector: false, afterDestruction: true);
        _view?.SetWorld(_world);
        SaveShip();
        Notice(message, warning: true);
    }

    public int PendingPickups => _pickups.Count;
    public string WorldInstanceId => _worldInstanceId;

    /// <summary>Fixed world ids for smoke runs; each smoke run uses a fresh profile, so they never repeat inside one save.</summary>
    private static Guid SmokeWorldId(int number) => new(number, 0x534D, 0x4B45, 0, 0, 0, 0, 0, 0, 0, 0);

    /// <summary>Test hook: makes the next pickup commits fail as if the save folder were unavailable.</summary>
    public void SimulatePickupSaveFailure() => _nextPickupRetryTick = long.MaxValue;
    public void ClearPickupSaveFailure() => _nextPickupRetryTick = 0;

    private void SetStationVisible(bool visible)
    {
        if (visible)
        {
            if (_session?.Profile is null)
            {
                _profileStatus = $"Station services are offline: {_profileOutcome}";
                return;
            }
            RefreshStructures();
            if (_session.DockedAt(PlayerX, PlayerY) is not { } site) return;
            SetSectorMapVisible(false);
            // Save the rounds fired on the way here, then refit: a gun that has run out gives way to the next best one.
            CommitPickups(force: true);
            ApplyUpgrades();
            UseSite(site);
        }
        _stationVisible = visible;
        _stationScreen.Visible = visible;
        SaveShip();
        _hud.Visible = !visible && !_inspectionVisible;
        RefreshProfileViews(rebuildStation: true);
    }

    /// <summary>Shows the pages of one of the sites in range; the screen offers the next one when structures stand close together.</summary>
    private void UseSite(ServiceSite site)
    {
        _dockedSite = site;
        _stationScreen.SetMode(site.Service, site.Name, site.StationId);
        _stationScreen.SetNextSite(NextSite()?.Name);
        _stationScreen.SetStatus($"Welcome to {site.Name}. {ServiceHint(site.Service)}");
    }

    /// <summary>The site after the open one among those in range, or null when it is the only one.</summary>
    private ServiceSite? NextSite()
    {
        var sites = _session?.SitesAt(PlayerX, PlayerY) ?? [];
        var open = sites.TakeWhile(s => s.StationId != _dockedSite?.StationId).Count();
        return sites.Count < 2 ? null : sites[(open + 1) % sites.Count];
    }

    private void UseNextSite()
    {
        if (!_stationVisible || NextSite() is not { } next) return;
        UseSite(next);
        RefreshProfileViews(rebuildStation: true);
    }

    private static string ServiceHint(string service) => service switch
    {
        SiteServices.Trade => "Goods and recipes trade here.",
        SiteServices.Repair => "Repairs are sold here.",
        SiteServices.Refine => "Ore is refined here.",
        SiteServices.Build => "Products are made here from what you carry.",
        _ => "Weapons, upgrades, hulls and your hangar are here. Goods sell at the Trading Posts and repairs at the Repair Docks.",
    };

    /// <summary>Places a refinery order for every unit of the recipe's input held (RT-F044); it is delivered from _Process when due.</summary>
    private void OrderRefine(string recipeId)
    {
        if (_session is null) return;
        var held = _session.Profile?.Inventory.GetValueOrDefault(_stationDefinition.RefineRecipe(recipeId)?.InputItemId ?? "") ?? 0;
        var refusal = _session.OrderRefine(recipeId, PlayerX, PlayerY, DockedSite?.StationId);
        if (refusal != RejectionReason.None)
            _stationScreen.SetStatus($"Refused: {Describe(refusal)}", error: true);
        else if (!_session.RefineOrderDue)
            _stationScreen.SetStatus($"Refining {held} {_stationDefinition.NameOf(_stationDefinition.RefineRecipe(recipeId)!.InputItemId)}...");
        DeliverRefined();
        RefreshProfileViews(rebuildStation: true);
    }

    /// <summary>Places a Trading Post order for every unit of the recipe's input held (RT-F045); it is delivered from _Process when due.</summary>
    private void OrderTrade(string tradeId)
    {
        if (_session is null) return;
        var trade = _stationDefinition.Trade(tradeId);
        var held = _session.Profile?.Inventory.GetValueOrDefault(trade?.InputItemId ?? "") ?? 0;
        var refusal = _session.OrderTrade(tradeId, PlayerX, PlayerY, DockedSite?.StationId);
        if (refusal != RejectionReason.None)
            _stationScreen.SetStatus($"Refused: {Describe(refusal)}", error: true);
        else if (!_session.TradeOrderDue)
            _stationScreen.SetStatus($"Trading {held} {_stationDefinition.NameOf(trade!.InputItemId)}...");
        DeliverTraded();
        RefreshProfileViews(rebuildStation: true);
    }

    /// <summary>Places a Repair Dock order (RT-F047); it is delivered from _Process when due, so the hull is restored after 1.5 s.</summary>
    private void OrderRepair(string repairId)
    {
        if (_session is null) return;
        var refusal = _session.OrderRepair(repairId, PlayerX, PlayerY, _world.Player.Hull, _world.Player.Definition.Defense.MaximumHull, DockedSite?.StationId);
        if (refusal != RejectionReason.None)
            _stationScreen.SetStatus($"Refused: {Describe(refusal)}", error: true);
        else if (!_session.RepairOrderDue)
            _stationScreen.SetStatus($"{_stationDefinition.NameOf(repairId)}...");
        DeliverRepaired();
        RefreshProfileViews(rebuildStation: true);
    }

    /// <summary>Commits Repair Dock orders whose time has ended, whether or not the station screen is still open.</summary>
    private void DeliverRepaired()
    {
        while (_session is { RepairOrderDue: true } session)
        {
            var delivered = Await(session.DeliverRepairedAsync());
            if (delivered is not { } d) break;
            var removed = d.Result.UpgradeId;
            ShowTransaction(d.Result, removed is null ? null : $"{d.Order.Repair.Name}: {_stationDefinition.NameOf(removed)} removed.",
                d.Order.Repair.RemovesUpgrade ? null : d.Order.Repair.Id);
        }
    }

    /// <summary>Commits Trading Post orders whose time has ended, whether or not the station screen is still open.</summary>
    private void DeliverTraded()
    {
        while (_session is { TradeOrderDue: true } session)
        {
            var delivered = Await(session.DeliverTradedAsync());
            if (delivered is not { } d) break;
            ShowTransaction(d.Result, $"Traded {d.Order.Quantity} {_stationDefinition.NameOf(d.Order.Trade.InputItemId)} for {d.Order.Quantity * d.Order.Trade.CreditsPerUnit:N0} credits.", null);
        }
    }

    /// <summary>Commits refinery orders whose time has ended, whether or not the station screen is still open.</summary>
    private void DeliverRefined()
    {
        while (_session is { RefineOrderDue: true } session)
        {
            var delivered = Await(session.DeliverRefinedAsync());
            if (delivered is not { } d) break;
            ShowTransaction(d.Result, $"Refined {d.Order.Quantity} {_stationDefinition.NameOf(d.Order.Recipe.InputItemId)} into {_stationDefinition.NameOf(d.Order.Recipe.OutputItemId)}.", null);
        }
    }

    /// <summary>Orders a product at the docked structure (RT-F055); it is delivered from _Process when due.</summary>
    private void OrderProduct(string productId)
    {
        if (_session is null) return;
        var refusal = _session.OrderProduct(productId, PlayerX, PlayerY, DockedSite?.StationId);
        if (refusal != RejectionReason.None)
            _stationScreen.SetStatus($"Refused: {Describe(refusal)}", error: true);
        else if (!_session.ProductOrderDue)
            _stationScreen.SetStatus($"{_session.ProductOrders[^1].Product.Name}...");
        DeliverProduced();
        RefreshProfileViews(rebuildStation: true);
    }

    /// <summary>Commits products whose time has ended, whether or not the station screen is still open.</summary>
    private void DeliverProduced()
    {
        while (_session is { ProductOrderDue: true } session)
        {
            var delivered = Await(session.DeliverProducedAsync());
            if (delivered is not { } d) break;
            var item = d.Order.Product.OutputItemId;
            ShowTransaction(d.Result, $"{d.Order.Product.Name}: you hold {session.Profile?.Inventory.GetValueOrDefault(item)} {_stationDefinition.NameOf(item)}.", null);
        }
    }

    private void StationTransaction(Func<StationProfileSession, Task<TransactionResult>> run, string? success, string? repairId = null)
    {
        if (_session is null) return;
        ShowTransaction(Await(run(_session)), success, repairId);
    }

    private void ShowTransaction(TransactionResult result, string? success, string? repairId)
    {
        if (_session is null) return;
        if (result.Status == TransactionStatus.Applied)
        {
            if (repairId is not null)
            {
                var restored = _world.RepairPlayerHull(_session.RepairHullPoints(repairId, _world.Player.Definition.Defense.MaximumHull));
                success = $"{_stationDefinition.NameOf(repairId)}: {restored:0} hull restored.";
                SaveShip();
            }
            // Buying or selling ammunition at a store can also change the gun that is fitted.
            if (result.UpgradeId is not null || _stationVisible) ApplyUpgrades();
            _stationScreen.SetStatus($"{success}  Saved at revision {result.Revision}.");
        }
        else
        {
            _stationScreen.SetStatus($"Refused: {Describe(result.Reason)}", error: true);
            if (result.Reason is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict) ReloadProfile();
        }
        ReconcileHold();
        RefreshProfileViews(rebuildStation: true);
    }

    private string? BlockedUpgradeText(string upgradeId) => _session?.UpgradeRefusal(upgradeId) switch
    {
        RejectionReason.UpgradeHasNoEffect => "no effect yet",
        RejectionReason.UpgradeSlotHeld => $"slot held by {(_stationDefinition.Weapons.FirstOrDefault(w => w.Id == upgradeId) is { } weapon
            ? _session!.FittedWeapon(weapon.HeldCategory)?.Name : _session!.SlotHolder(upgradeId)?.Name) ?? "an installed upgrade"}",
        RejectionReason.WeaponNotForHull => $"not for the {_catalog.Ship.Name}",
        _ => null,
    };

    private string? BlockedMunitionText(string itemId) => _session?.MunitionRefusal(itemId) switch
    {
        RejectionReason.WeaponNotForHull => $"not for the {_catalog.Ship.Name}",
        RejectionReason.UpgradeSlotHeld => $"one kind at a time: sell or lay your {_session!.OtherMineHeld(itemId)?.Name}s first",
        _ => null,
    };

    private static string Describe(RejectionReason reason) => reason switch
    {
        RejectionReason.InsufficientFunds => "not enough credits.",
        RejectionReason.InsufficientInventory => "not enough cargo to sell.",
        RejectionReason.CargoCapacityExceeded => "the hold is full.",
        RejectionReason.UpgradeAlreadyOwned => "upgrade already installed.",
        RejectionReason.UpgradeNotOwned => "that module is not installed.",
        RejectionReason.UpgradeNotSellable => "that module cannot be sold back.",
        RejectionReason.MaxAllowedExceeded => "you already hold the maximum of that item.",
        RejectionReason.StationAccessDenied => "you are no longer docked.",
        RejectionReason.NotForSale => "not traded here.",
        RejectionReason.UpgradeHasNoEffect => "this upgrade has no effect yet; nothing was charged.",
        RejectionReason.UpgradeSlotHeld => "another item already holds that slot; nothing was charged.",
        RejectionReason.WeaponNotForHull => "the ship you are flying cannot use that weapon; nothing was charged.",
        RejectionReason.ShipAlreadyOwned => "you already own that hull.",
        RejectionReason.ShipRequirementNotMet => "you need a hull of the same race first.",
        RejectionReason.SiteBusy => "another order is still being worked on.",
        RejectionReason.NothingToRepair => "nothing to repair: the hull is at maximum, the ship is destroyed or no armour is fitted; nothing was charged.",
        _ => reason.ToString(),
    };

    private void RefreshProfileViews(bool rebuildStation = false)
    {
        var profile = _session?.Profile;
        var site = _session?.DockedAt(PlayerX, PlayerY);
        var docked = profile is not null && site is not null;
        _hud.UpdateProfile(profile, site?.Name ?? _stationDefinition.Name,
            _stationDefinition, _world.Cargo.TotalWeight, _world.Cargo.Capacity, docked && !_stationVisible,
            $"{_profileStatus}\nSave folder: {_profileRoot}");
        if (rebuildStation && _stationVisible && profile is not null)
            _stationScreen.Refresh(profile, _world.Cargo.TotalWeight, _world.Cargo.Capacity, _world.Player.Hull, _playCatalog.Ship.Defense.MaximumHull,
                UpgradeEffects.Active(_stationDefinition, profile.Upgrades).Select(u => u.Id).ToHashSet(), BlockedUpgradeText, _shipCatalogs.ContainsKey, [_playCatalog.Weapon.Id, _world.Player.Bomb?.Id ?? "", _world.Player.Missile?.Id ?? "", _world.Player.Defense?.Id ?? ""], id => _weapons[id]);
    }

    /// <summary>The local services do file I/O without capturing a context, so blocking here cannot deadlock the main thread.</summary>
    private static T Await<T>(Task<T> task) => task.GetAwaiter().GetResult();

    public override void _ExitTree()
    {
        if (_initialized && _smokeTest is null)
        {
            CommitKills(force: true);
            CommitPickups(force: true);
            SaveShip();
        }
        _repository?.Dispose();
        _repository = null;
        if (_smokeProfileRoot is not null && DirAccess.DirExistsAbsolute(_smokeProfileRoot))
            try { Directory.Delete(_smokeProfileRoot, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static string ReadDefinition(string relativePath)
    {
        var path = $"res://GameData/{relativePath}";
        if (!Godot.FileAccess.FileExists(path)) throw new InvalidOperationException($"Missing packaged game definition: {path}. Build the C# project to stage JSON data.");
        return Godot.FileAccess.GetFileAsString(path);
    }

    private async void CaptureFrame()
    {
        if (DisplayServer.GetName() == "headless")
        {
            GD.PushError("CAPTURE_FAILED: a rendered display is required for screenshot capture.");
            GetTree().Quit(1);
            return;
        }
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetViewport().GetTexture().GetImage();
        var error = image.SavePng(_capturePath!);
        if (error == Error.Ok) GD.Print($"CLIENT_CAPTURE_SAVED: {_capturePath}");
        else GD.PushError($"CAPTURE_FAILED: {error}");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }
    private async void RunOriginalInputCheck()
    {
        try
        {
            var check = new OriginalContentInputCheck(_inspector, _originals!, () => _inspectionVisible,
                () => _world.TickNumber, () => _paused, NextPhysicsFrame, () => _hud.ControlsVisible);
            GetTree().Quit(await check.RunAsync() ? 0 : 1);
        }
        catch (Exception exception)
        {
            GD.PushError($"ORIGINAL_INPUT_FAILED: {exception.Message}");
            GetTree().Quit(1);
        }
    }

    private async void RunInputSmokeTest()
    {
        var inputTest = new ClientInputSmokeTest(_catalog, _hud, _sectorMap, () => _world, () => _paused, ResetSector, NextPhysicsFrame);
        if (!await inputTest.RunAsync())
        {
            GetTree().Quit(1);
            return;
        }
        if (!new ClientSoundSmokeTest(this, _hud, _catalog).Run() || !ClientShotArtSmokeTest.Run(_catalog) || !ClientLevelArtSmokeTest.Run())
        {
            GetTree().Quit(1);
            return;
        }
        if (!await new ClientEffectsSmokeTest(this, () => _world, ResetSector, NextPhysicsFrame).RunAsync())
        {
            GetTree().Quit(1);
            return;
        }
        var stationTest = new ClientStationSmokeTest(this, _hud, () => _world, ResetSector, NextPhysicsFrame);
        if (!await stationTest.RunAsync())
        {
            GetTree().Quit(1);
            return;
        }
        // The scripted flight and combat checks fly the open practice sector (no walls), as before the full-size map.
        _smokeTest = new ClientSmokeTest(_practiceCatalog) { Report = message => GD.Print(message) };
        _world = _smokeTest.World;
        _view.SetWorld(_world);
    }

    /// <summary>For the smoke test: gives the running game these sounds and pictures, and returns the ones it had.</summary>
    internal (FlightSounds? Sounds, ShotEffects? Shots) SwapEffects(FlightSounds? sounds, ShotEffects? shots)
    {
        var before = (_sounds, _view.Shots);
        _sounds?.StopEngine();
        (_sounds, _view.Shots) = (sounds, shots);
        return before;
    }

    private async Task NextPhysicsFrame()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

}

