using Godot;
using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.Client;

/// <summary>
/// Queue M8 provisional station screen. It shows the pages of the one service the docked site offers (Steve, Nov 4 2026):
/// the Trading Outpost page at a Trading Post, Repairs at a Repair Dock, the Refinery page at a refinery, and Upgrades, Weapons,
/// Ship Hulls and the Hangar (change ships) at a team's home store. It only raises requests and renders the authoritative profile it
/// is given; it never changes wallet, cargo, upgrades or ships itself. Layout and wording are NEW testbed UI, not the native
/// store (RT-F025/F026 stay open).
/// </summary>
public partial class StationScreen : CanvasLayer
{
    /// <summary>The pilot asked the Trading Post to trade all of a recipe's input (the original trades every unit held).</summary>
    public event Action<string>? TradeRequested;
    /// <summary>True while an order for this input item is still being traded; set by the client from the session.</summary>
    public Func<string, bool> IsTrading { get; set; } = _ => false;
    public event Action<string>? RepairRequested;
    /// <summary>True while a Repair Dock order is still being worked on; set by the client from the session.</summary>
    public Func<bool> IsRepairing { get; set; } = () => false;
    public event Action<string>? UpgradeRequested;
    /// <summary>The pilot pressed SELL on an installed upgrade or armour (resale at its original ITM f[15] price, RT-F049).</summary>
    public event Action<string>? SellUpgradeRequested;
    /// <summary>The pilot asked the refinery to refine all of a recipe's input (the original refines every unit held).</summary>
    public event Action<string>? RefineRequested;
    /// <summary>True while an order for this input item is still being refined; set by the client from the session.</summary>
    public Func<string, bool> IsRefining { get; set; } = _ => false;
    /// <summary>Buy (positive) or sell back (negative) this many space mines at the home store.</summary>
    public event Action<string, int>? MunitionRequested;
    /// <summary>Why this mine cannot be bought now; null when it can.</summary>
    public Func<string, string?> BlockedMunition { get; set; } = _ => null;
    /// <summary>The pilot asked the docked structure to make a product (RT-F055).</summary>
    public event Action<string>? ProductRequested;
    /// <summary>True while a product is still being made; set by the client from the session.</summary>
    public Func<bool> IsProducing { get; set; } = () => false;
    public event Action<string>? BuyShipRequested;
    /// <summary>The pilot pressed FLY on an owned ship in the Hangar.</summary>
    public event Action<string>? SwitchShipRequested;
    public event Action? CloseRequested;
    /// <summary>The pilot asked for the next site in range (structures built close together).</summary>
    public event Action? NextSiteRequested;

    private readonly StationDefinition _station;
    private Label _credits = null!;
    private Label _cargo = null!;
    private Label _hull = null!;
    private Label _revision = null!;
    private Label _status = null!;
    private VBoxContainer _market = null!;
    private VBoxContainer _repairs = null!;
    private VBoxContainer _upgrades = null!;
    private VBoxContainer _refinery = null!;
    private VBoxContainer _weapons = null!;
    private VBoxContainer _hulls = null!;
    private VBoxContainer _hangar = null!;
    private Label _title = null!;
    private Button _nextSite = null!;
    private string _service = SiteServices.Store;
    private string _siteName;
    private string? _siteId;
    private TabContainer _tabs = null!;

    // Page order in the tab container.
    private const int MarketTab = 0, RepairsTab = 1, UpgradesTab = 2, RefineryTab = 3, HullsTab = 4, HangarTab = 5, WeaponsTab = 6;

    public void ShowTab(int index) => _tabs.CurrentTab = Math.Clamp(index, 0, _tabs.GetTabCount() - 1);

    public StationScreen(StationDefinition station)
    {
        _station = station;
        _siteName = station.Name;
        Layer = 5;
    }

    public string CreditsText => _credits.Text;
    public string StatusText => _status.Text;

    public override void _Ready()
    {
        var root = new Control { Name = "Station" };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var shade = new ColorRect { Color = new Color(0.015f, 0.03f, 0.05f, 0.82f), MouseFilter = Control.MouseFilterEnum.Stop };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(shade);
        var box = FlightHud.Panel();
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        box.OffsetLeft = -380;
        box.OffsetRight = 380;
        box.OffsetTop = -290;
        box.OffsetBottom = 290;
        root.AddChild(box);
        var column = FlightHud.Column(box);
        _title = FlightHud.Label(_station.Name.ToUpperInvariant(), 26, FlightHud.TextColor);
        _title.Name = "StationTitle";
        column.AddChild(_title);
        column.AddChild(FlightHud.Label("DOCKED  /  ORIGINAL DATA, PROVISIONAL RULES", 12, FlightHud.Teal));

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 22);
        column.AddChild(header);
        _credits = FlightHud.Label("", 18, FlightHud.TextColor);
        _credits.Name = "StationCredits";
        header.AddChild(_credits);
        _cargo = FlightHud.Label("", 14, FlightHud.Muted);
        header.AddChild(_cargo);
        _hull = FlightHud.Label("", 14, FlightHud.Muted);
        header.AddChild(_hull);
        _revision = FlightHud.Label("", 12, FlightHud.Muted);
        column.AddChild(_revision);
        column.AddChild(new HSeparator());

        _tabs = new TabContainer { CustomMinimumSize = new Vector2(0, 330), SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        column.AddChild(_tabs);
        _market = Page(_tabs, "Trading Outpost");
        _repairs = Page(_tabs, "Repairs");
        _upgrades = Page(_tabs, "Upgrades");
        _refinery = Page(_tabs, "Refinery");
        _hulls = Page(_tabs, "Ship Hulls");
        _hangar = Page(_tabs, "Hangar");
        _weapons = Page(_tabs, "Weapons");
        SetMode(_service, _siteName);

        _status = FlightHud.Label("", 14, FlightHud.TextColor);
        _status.Name = "StationStatus";
        _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _status.CustomMinimumSize = new Vector2(0, 36);
        column.AddChild(_status);
        var close = FlightHud.Button("UNDOCK  /  ESC");
        close.Name = "StationClose";
        close.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        close.Pressed += () => CloseRequested?.Invoke();
        _nextSite = FlightHud.Button("");
        _nextSite.Name = "StationNextSite";
        _nextSite.Visible = false;
        _nextSite.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _nextSite.Pressed += () => NextSiteRequested?.Invoke();
        var bottom = new HBoxContainer();
        bottom.AddChild(_nextSite);
        bottom.AddChild(close);
        column.AddChild(bottom);
    }

    /// <summary>Offers the next site in range by name; null when the open one is the only one.</summary>
    public void SetNextSite(string? name)
    {
        _nextSite.Visible = name is not null;
        _nextSite.Text = name is null ? "" : $"GO TO {name.ToUpperInvariant()}";
    }

    /// <summary>The pages a site of <paramref name="service"/> offers, the first one shown when docking.</summary>
    public static IReadOnlyList<int> PagesOf(string service) => service switch
    {
        SiteServices.Trade or SiteServices.Build => [MarketTab],
        SiteServices.Repair => [RepairsTab],
        SiteServices.Refine => [RefineryTab],
        _ => [UpgradesTab, WeaponsTab, HullsTab, HangarTab],
    };

    /// <summary>Shows only the pages of the docked site's service and its name as the title.</summary>
    /// <param name="siteId">The docked site, for a built structure's own recipes and products; null for the fixed sites' shared ones.</param>
    public void SetMode(string service, string siteName, string? siteId = null)
    {
        _siteId = siteId;
        _service = service;
        _siteName = siteName;
        if (_tabs is null) return;
        var pages = PagesOf(service);
        for (var i = 0; i < _tabs.GetTabCount(); i++) _tabs.SetTabHidden(i, !pages.Contains(i));
        _tabs.SetTabTitle(MarketTab, service == SiteServices.Build ? "Manufactory" : "Trading Outpost");
        _tabs.CurrentTab = pages[0];
        _title.Text = siteName.ToUpperInvariant();
    }

    public string Service => _service;
    /// <summary>What else a weapon's shot does, for its tooltip.</summary>
    private static string FlightText(WeaponDefinition weapon)
    {
        var text = "";
        var shot = weapon.Shots?[0].Projectile ?? weapon;
        if (weapon.Clip is { } clip) text += $" Fires {clip.Shots} shots, then waits for a refill every {clip.ReloadSeconds:0.##} s.";
        if (shot.Bounces is { } bounces) text += $" Bounces off walls {bounces} time{(bounces == 1 ? "" : "s")}.";
        if (shot.PassesThrough == true) text += " Flies through walls and rocks.";
        if (shot.ArmSeconds is { } arm) text += $" Cannot hit a ship in its first {arm:0.##} s.";
        if (shot.Fragments is { } pieces) text += $" Bursts into {pieces.Sum(p => p.Count)} pieces.";
        if (shot.Disables is { } off)
            text += (off.RechargeSeconds > 0 ? $" Stops energy recharge for {off.RechargeSeconds:0.#} s." : "") + (off.ThrustSeconds > 0 ? $" Stops thrust for {off.ThrustSeconds:0.#} s." : "");
        return text;
    }

    public bool RefineryMode => _service == SiteServices.Refine;
    public string TitleText => _title.Text;
    public int CurrentTab => _tabs.CurrentTab;

    public void SetStatus(string text, bool error = false)
    {
        _status.Text = text;
        _status.AddThemeColorOverride("font_color", error ? new Color("f4b66b") : FlightHud.TextColor);
    }

    /// <summary>Rebuilds every row from the authoritative profile, the ship's hull and the active upgrade set.</summary>
    /// <param name="blockedUpgrade">Why an unowned upgrade cannot become active (null when it can); such rows are disabled.</param>
    /// <param name="canFly">Whether this build can fly a hull (the Hangar disables the others).</param>
    /// <param name="fittedWeapons">The ids of the gun, the bomb projector, the missile launcher and the defensive weapon the ship flies with.</param>
    /// <param name="weapon">The definition of a weapon the stores sell.</param>
    public void Refresh(PlayerProfile profile, long cargoWeight, long cargoCapacity, float hull, float maximumHull, IReadOnlySet<string> activeUpgrades,
        Func<string, string?> blockedUpgrade, Func<string, bool> canFly,
        IReadOnlyCollection<string> fittedWeapons, Func<string, WeaponDefinition> weapon)
    {
        _credits.Text = $"CREDITS  {profile.Wallet:N0}";
        _cargo.Text = $"CARGO  {cargoWeight:N0} / {cargoCapacity:N0}";
        _hull.Text = $"HULL  {hull:0} / {maximumHull:0}";
        _revision.Text = $"Profile {profile.ProfileId}  ·  revision {profile.Revision}  ·  every purchase is saved before it is shown";

        Clear(_market);
        if (_service != SiteServices.Build) AddTrades(profile);
        AddProducts(_market, profile);

        Clear(_refinery);
        if (_station.Refinery is { } refinery)
        {
            _refinery.AddChild(FlightHud.Label("Original refinery recipes: every unit held is refined, one for one, free. Tellerium and Krandazite take 1.5 s; one timed order at a time.", 12, FlightHud.Muted));
            _refinery.AddChild(Row(Cell("RECIPE", 150, true), Cell("INPUT", 120, true), Cell("HELD", 50, true), Cell("OUTPUT", 130, true), Cell("TIME", 60, true)));
            foreach (var recipe in refinery.Recipes)
            {
                var held = profile.Inventory.GetValueOrDefault(recipe.InputItemId);
                var refining = IsRefining(recipe.InputItemId);
                _refinery.AddChild(Row(Cell(recipe.Name, 150), Cell(_station.NameOf(recipe.InputItemId), 120), Cell(held.ToString(), 50),
                    Cell(_station.NameOf(recipe.OutputItemId), 130),
                    Cell(recipe.Duration > TimeSpan.Zero ? $"{recipe.Duration.TotalSeconds:0.#} s" : "at once", 60),
                    ActionButton(refining ? "REFINING" : "REFINE", $"refineall:{recipe.Id}", held == 0 || refining, () => RefineRequested?.Invoke(recipe.Id))));
            }
        }

        Clear(_repairs);
        var canRepair = hull > 0 && hull < maximumHull;
        var repairing = IsRepairing();
        _repairs.AddChild(FlightHud.Label(canRepair
            ? "Original Repair Dock services: each takes 1.5 s, one at a time." + (_station.StructureAt(_siteId) is null ? " Full Repair is Steve's addition." : "")
            : hull <= 0 ? "The ship is destroyed; it respawns once the loss is saved." : "Hull is at maximum: nothing to repair.", 12, FlightHud.Muted));
        foreach (var repair in _station.RepairsAt(_siteId))
        {
            var armour = repair.RemovesUpgrade ? _station.RemovalOrder(repair).FirstOrDefault(profile.Upgrades.Contains) : null;
            var usable = repair.RemovesUpgrade ? armour is not null && hull > 0 : canRepair;
            var effect = repair.RemovesUpgrade ? (armour is null ? "no armour fitted" : $"removes {_station.NameOf(armour)}")
                : repair.RestoresFullHull ? "full hull" : $"+{repair.HullPoints:0} hull";
            _repairs.AddChild(Row(Cell(repair.Name, 200), Cell(effect, 160), Cell($"{repair.Price:N0} cr", 70),
                Cell(repair.Duration > TimeSpan.Zero ? $"{repair.Duration.TotalSeconds:0.#} s" : "at once", 60),
                ActionButton(repairing ? "WORKING" : "REPAIR", $"repair:{repair.Id}", !usable || repairing, () => RepairRequested?.Invoke(repair.Id))));
        }

        Clear(_hulls);
        _hulls.AddChild(FlightHud.Label("Original hull exchanges. You keep every ship you own, one of each; change ships in the Hangar or when the game loads. A hull needs one you own of the same race.", 12, FlightHud.Muted));
        foreach (var ship in _station.Ships ?? [])
        {
            var owned = profile.OwnedShips.ContainsKey(ship.HullId);
            var eligible = ship.RequiresOneOf is not { Count: > 0 } requires || requires.Any(profile.OwnedShips.ContainsKey);
            var state = owned ? "OWNED" : eligible ? "BUY" : "-";
            var button = ActionButton(state, $"ship:{ship.HullId}", owned || !eligible, () => BuyShipRequested?.Invoke(ship.HullId));
            var note = owned ? (ship.HullId == profile.ShipHullId ? "flying now" : "in your hangar") : eligible ? "" : "needs a same-race hull";
            _hulls.AddChild(Row(Cell(ship.Name, 160), Cell($"{ship.Price:N0} cr", 90), Cell(note, 200), button));
        }
        if (_station.Ships is not { Count: > 0 }) _hulls.AddChild(FlightHud.Label("No hulls are sold here.", 14, FlightHud.Muted));

        Clear(_hangar);
        _hangar.AddChild(FlightHud.Label("Your ships. Pick one to fly it out of this dock with the hull it was parked with; the ship you leave stays parked here.", 12, FlightHud.Muted));
        var names = (_station.Ships ?? []).ToDictionary(h => h.HullId, h => h.Name);
        foreach (var (hullId, parked) in profile.OwnedShips)
        {
            var flying = hullId == profile.ShipHullId;
            var condition = flying ? $"hull {hull:0} / {maximumHull:0}" : parked is null ? "full hull" : $"hull {parked.Hull:0}";
            var fly = ActionButton(flying ? "FLYING" : "FLY", $"hangar:{hullId}", flying || !canFly(hullId), () => SwitchShipRequested?.Invoke(hullId));
            _hangar.AddChild(Row(Cell(names.GetValueOrDefault(hullId, hullId), 160), Cell(condition, 120),
                Cell(flying ? "flying now" : canFly(hullId) ? "parked" : "not flyable in this build yet", 170), fly));
        }

        Clear(_weapons);
        _weapons.AddChild(FlightHud.Label("Original weapons and prices. Each slot (gun, bombs, missiles, defensive) uses the best-priced weapon you bought.", 12, FlightHud.Muted));
        _weapons.AddChild(FlightHud.Label("With no bought gun, or no ammunition for it, the ship uses its own gun. A bought gun is used on all your ships that can carry it; sell it to go back.", 12, FlightHud.Muted));
        var slot = 0;
        foreach (var gun in _station.Weapons)
        {
            if (gun.HeldCategory != slot && slot == WeaponFitting.GunSlot) AddAmmunition(profile);
            if (gun.HeldCategory != slot)
                _weapons.AddChild(FlightHud.Label(gun.HeldCategory switch
                {
                    WeaponFitting.BombSlot => $"BOMBS  /  {FlightInput.Display("flight_bomb")} TO FIRE",
                    WeaponFitting.MissileSlot => $"MISSILES  /  {FlightInput.Display("flight_missile")} TO FIRE",
                    WeaponFitting.DefenseSlot => $"DEFENSIVE WEAPONS  /  {FlightInput.Display(FlightInput.DefenseAction)} TO FIRE",
                    _ => "GUNS",
                }, 11, FlightHud.Teal));
            slot = gun.HeldCategory;
            var stats = weapon(gun.Id);
            var fitted = fittedWeapons.Contains(gun.Id);
            var owned = profile.Upgrades.Contains(gun.Id);
            var blocked = owned || fitted ? null : blockedUpgrade(gun.Id);
            var empty = owned && gun.AmmoItemId is { } needs && profile.Inventory.GetValueOrDefault(needs) < (gun.AmmoPerShot ?? 1);
            var button = ActionButton(fitted ? "FITTED" : empty ? "NO AMMO" : owned ? "OWNED" : blocked is null ? "BUY" : "-", $"weapon:{gun.Id}",
                fitted || owned || blocked is not null, () => UpgradeRequested?.Invoke(gun.Id));
            button.TooltipText = blocked ?? "";
            // A carrier missile is described by what it bursts into, a group by its number of shots.
            var pieces = stats.Shots?.Sum(s => s.Count) ?? 1;
            var drain = $"{stats.ShieldDrain ?? 0:0}";
            if (stats.Damage == 0 && stats.Fragments is { Count: > 0 } burst)
            {
                var piece = burst[0].Projectile;
                (stats, pieces) = (stats with { Damage = piece.Damage, ShieldDrain = piece.ShieldDrain, DamageType = piece.DamageType, Blast = piece.Blast }, burst.Sum(s => s.Count));
                // The BioMissile Storm's pieces do not all drain the same.
                var (least, most) = (burst.Min(s => s.Projectile.ShieldDrain ?? 0), burst.Max(s => s.Projectile.ShieldDrain ?? 0));
                drain = least == most ? $"{most:0}" : $"{least:0}-{most:0}";
            }
            var summary = Cell($"{(pieces > 1 ? $"{pieces} x " : "")}hull {stats.Damage:0.#}  drain {drain}  energy {stats.EnergyCost:0}  {1 / stats.CooldownSeconds:0.#}/s{(gun.AmmoItemId is null ? "" : "  + ammo")}", 352);
            summary.TooltipText = $"{(stats.DamageType is { } type ? $"{type} hull damage." : "No hull damage.")} {(stats.MuzzleVelocity > 0 ? $"Range {stats.MuzzleVelocity * stats.LifetimeSeconds:N0} from a ship at rest." : $"Left behind the ship for {stats.LifetimeSeconds:0.#} s.")}"
                + (stats.Blast is { } blast ? $" Blast reaches {blast.Reach:0} from a ship's edge{(blast.HurtsOwner ? ", your own ship included" : "")}." : "");
            summary.TooltipText += FlightText(stats);
            summary.MouseFilter = Control.MouseFilterEnum.Pass;
            if (gun.AmmoItemId is { } ammoId) summary.TooltipText += $" Uses {_station.NameOf(ammoId)}.";
            var sell = ActionButton(gun.Sell is { } credits ? $"SELL {credits:N0}" : "NO SALE", $"sellupgrade:{gun.Id}", !owned || gun.Sell is null, () => SellUpgradeRequested?.Invoke(gun.Id));
            _weapons.AddChild(Row(Cell(gun.Name, 200), Cell($"{gun.Price:N0} cr", 80), summary, button, sell));
            if (blocked is not null) _weapons.AddChild(FlightHud.Label($"    {blocked}", 11, FlightHud.Muted));
        }

        Clear(_upgrades);
        foreach (var munition in _station.Munitions)
        {
            var held = profile.Inventory.GetValueOrDefault(munition.Id);
            var room = Math.Max(0, munition.MaxCarried - held);
            var blocked = BlockedMunition(munition.Id);
            var affordable = blocked is not null ? 0 : munition.Buy == 0 ? room : (int)Math.Min(room, profile.Wallet / munition.Buy);
            if (munition == _station.Munitions[0])
                _upgrades.AddChild(FlightHud.Label($"SPACE MINES  /  {FlightInput.Display(FlightInput.MineAction)} TO LAY", 11, FlightHud.Teal));
            _upgrades.AddChild(Row(Cell(munition.Name, 130), Cell($"{munition.Buy:N0} cr", 60), Cell($"held {held} / {munition.MaxCarried}", 100),
                ActionButton("BUY 1", $"munition:{munition.Id}", affordable == 0, () => MunitionRequested?.Invoke(munition.Id, 1)),
                ActionButton("FILL", $"munitionfill:{munition.Id}", affordable == 0, () => MunitionRequested?.Invoke(munition.Id, affordable)),
                ActionButton("SELL 1", $"munitionsell:{munition.Id}", held == 0, () => MunitionRequested?.Invoke(munition.Id, -1))));
            var m = munition.Mine;
            _upgrades.AddChild(FlightHud.Label(blocked is not null ? char.ToUpperInvariant(blocked[0]) + blocked[1..] + "." : $"Up to {m.MaxLivePerPlayer} at once, one every {m.DropIntervalSeconds:0.##} s; "
                + $"goes off within {m.ProximityRadius:0} px, drains up to {m.ShieldDrainInner:0} shield and does up to {m.DamageInner:0} {m.DamageType} hull damage in {m.BlastRadius:0} px, lasts {m.LifetimeSeconds:0} s. Kept if the ship is destroyed.", 12, FlightHud.Muted));
            // What else the blast does stands on its own line, so the page grows no wider.
            if (blocked is null && m.Fragments is [var piece, ..] all)
                _upgrades.AddChild(FlightHud.Label($"Bursts into {all.Sum(p => p.Count)} pieces that fly out all round. Each drains {piece.Projectile.ShieldDrain ?? 0:0} shield or does {piece.Projectile.Damage:0} {piece.Projectile.DamageType} hull damage, and bounces off walls.", 12, FlightHud.Muted));
            if (blocked is null && m.Disables is { } off)
                _upgrades.AddChild(FlightHud.Label($"Stops thrust, turning, fire and energy recharge for {off.ThrustSeconds:0.#} s on enemy ships within {off.Radius:0} px.", 12, FlightHud.Muted));
        }
        if (_station.Structures.Count > 0)
            _upgrades.AddChild(FlightHud.Label($"STRUCTURE KITS  /  {FlightInput.Display(FlightInput.BuildAction)} IN FLIGHT TO BUILD", 11, FlightHud.Teal));
        foreach (var tool in _station.Tools)
        {
            var held = profile.Inventory.GetValueOrDefault(tool.Id);
            _upgrades.AddChild(Row(Cell(tool.Name, 190), Cell($"{tool.Buy:N0} cr", 60), Cell($"held {held} / {tool.MaxCarried}", 100),
                ActionButton("BUY 1", $"kit:{tool.Id}", held >= tool.MaxCarried || profile.Wallet < tool.Buy, () => MunitionRequested?.Invoke(tool.Id, 1)),
                ActionButton($"SELL {tool.Sell:N0}", $"kitsell:{tool.Id}", held == 0, () => MunitionRequested?.Invoke(tool.Id, -1))));
        }
        foreach (var kit in _station.Structures.Where(s => s.Buy > 0 || profile.Inventory.ContainsKey(s.Id)))
        {
            var held = profile.Inventory.GetValueOrDefault(kit.Id);
            var blocked = BlockedMunition(kit.Id);
            _upgrades.AddChild(Row(Cell(kit.Name, 190), Cell(kit.Buy > 0 ? $"{kit.Buy:N0} cr" : "not sold", 60), Cell($"held {held} / {kit.MaxCarried}", 100),
                ActionButton("BUY 1", $"kit:{kit.Id}", kit.Buy == 0 || blocked is not null || held >= kit.MaxCarried || profile.Wallet < kit.Buy, () => MunitionRequested?.Invoke(kit.Id, 1)),
                ActionButton(kit.Buy > 0 ? $"SELL {kit.Sell:N0}" : "NO SALE", $"kitsell:{kit.Id}", held == 0 || kit.Buy == 0, () => MunitionRequested?.Invoke(kit.Id, -1))));
            _upgrades.AddChild(FlightHud.Label(blocked is not null ? char.ToUpperInvariant(blocked[0]) + blocked[1..] + "." : $"Builds a {kit.Structure.Kind.Name} for your team where your ship is ({kit.Structure.Kind.MaximumHull:0} hull).{(kit.Structure.RequiredItemId is { } needs ? $" Needs a {_station.NameOf(needs)}." : "")} Kept if the ship is destroyed.", 12, FlightHud.Muted));
        }
        _upgrades.AddChild(FlightHud.Label("Original modules and prices. Effects are provisional; one active item per slot.", 12, FlightHud.Muted));
        foreach (var family in _station.Upgrades.GroupBy(u => u.Family))
        {
            _upgrades.AddChild(FlightHud.Label(family.Key.ToUpperInvariant(), 11, FlightHud.Teal));
            foreach (var upgrade in family)
            {
                var owned = profile.Upgrades.Contains(upgrade.Id);
                var blocked = owned ? null : blockedUpgrade(upgrade.Id);
                var state = owned ? (activeUpgrades.Contains(upgrade.Id) ? "ACTIVE" : "OWNED") : blocked is null ? "BUY" : "-";
                var button = ActionButton(state, $"upgrade:{upgrade.Id}", owned || blocked is not null, () => UpgradeRequested?.Invoke(upgrade.Id));
                button.TooltipText = blocked ?? "";
                var effect = Cell(blocked ?? (upgrade.Effect.Armor is { } armor ? ArmorSummary(armor) : Summary(upgrade.Effect)), 200);
                if (blocked is null && upgrade.Effect.Armor is not null)
                {
                    // Armour rows show the protection; the full effect, speed penalty included, is in the tooltip.
                    effect.TooltipText = ArmorDetail(upgrade.Effect.Armor) + "\n" + Summary(upgrade.Effect with { Armor = null });
                    effect.MouseFilter = Control.MouseFilterEnum.Pass;
                }
                var resale = upgrade.Sell is { } credits ? $"SELL {credits:N0}" : "NO SALE";
                var sell = ActionButton(resale, $"sellupgrade:{upgrade.Id}", !owned || upgrade.Sell is null, () => SellUpgradeRequested?.Invoke(upgrade.Id));
                sell.TooltipText = upgrade.Sell is null ? "This module cannot be sold back." : "Sell the installed module back at its original resale price.";
                _upgrades.AddChild(Row(Cell(upgrade.Name, 190), Cell($"{upgrade.Price:N0} cr", 80), effect, button, sell));
            }
        }
    }

    /// <summary>The recipes the docked Trading Post or outpost buys goods for.</summary>
    private void AddTrades(PlayerProfile profile)
    {
        var trades = _station.TradesAt(_siteId);
        _market.AddChild(FlightHud.Label("Original Trading Outpost recipes: every unit held is traded for its credits. "
            + (trades.Any(t => t.Duration > TimeSpan.Zero) ? "Refined ore takes 1.5 s; one timed order at a time." : "Every trade here is instant."), 12, FlightHud.Muted));
        _market.AddChild(Row(Cell("RECIPE", 150, true), Cell("INPUT", 150, true), Cell("HELD", 50, true), Cell("CR / UNIT", 70, true), Cell("TIME", 60, true)));
        foreach (var trade in trades)
        {
            var held = profile.Inventory.GetValueOrDefault(trade.InputItemId);
            var trading = IsTrading(trade.InputItemId);
            _market.AddChild(Row(Cell(trade.Name, 150), Cell(_station.NameOf(trade.InputItemId), 150), Cell(held.ToString(), 50),
                Cell(trade.CreditsPerUnit.ToString("N0"), 70),
                Cell(trade.Duration > TimeSpan.Zero ? $"{trade.Duration.TotalSeconds:0.#} s" : "at once", 60),
                ActionButton(trading ? "TRADING" : "TRADE", $"sellall:{trade.InputItemId}", held == 0 || trading, () => TradeRequested?.Invoke(trade.Id))));
        }
        var untraded = profile.Inventory.Where(p => p.Value > 0 && trades.All(t => t.InputItemId != p.Key)).ToArray();
        if (untraded.Length > 0)
            _market.AddChild(FlightHud.Label("Not traded here: " + string.Join(", ", untraded.Select(p => $"{_station.NameOf(p.Key)} x{p.Value}")), 12, FlightHud.Muted));
    }

    /// <summary>What the docked structure makes: kits at a Rogue Trader Outpost, kits or missiles at a manufactory.</summary>
    private void AddProducts(VBoxContainer page, PlayerProfile profile)
    {
        if (_station.StructureAt(_siteId) is not { Products.Count: > 0 } structure) return;
        page.AddChild(FlightHud.Label("BUILD  /  ORIGINAL PRODUCTS, ONE ORDER AT A TIME", 11, FlightHud.Teal));
        var working = IsProducing();
        foreach (var product in structure.Products)
        {
            var held = profile.Inventory.GetValueOrDefault(product.InputItemId);
            var full = profile.Inventory.GetValueOrDefault(product.OutputItemId) >= (_station.MaxCarried(product.OutputItemId) ?? int.MaxValue);
            var lacking = full || held < product.InputQuantity || profile.Wallet < product.Cost;
            page.AddChild(Row(Cell(product.Name, 250), Cell($"{product.InputQuantity} {_station.NameOf(product.InputItemId)}", 100), Cell(held.ToString(), 50),
                Cell($"{product.Cost:N0} cr", 70), Cell(product.Duration > TimeSpan.Zero ? $"{product.Duration.TotalSeconds:0.#} s" : "at once", 60),
                ActionButton(working ? "WORKING" : full ? "FULL" : "BUILD", $"product:{product.Id}", lacking || working, () => ProductRequested?.Invoke(product.Id))));
        }
    }

    /// <summary>Rounds for the weapons the flown ship can carry, and any other rounds the pilot still holds.</summary>
    private void AddAmmunition(PlayerProfile profile)
    {
        var usable = _station.Weapons.Where(w => w.Hulls.Contains(profile.ShipHullId ?? "")).Select(w => w.AmmoItemId).ToHashSet();
        var rows = _station.Ammunition.Where(a => usable.Contains(a.Id) || profile.Inventory.ContainsKey(a.Id)).ToList();
        if (rows.Count == 0) return;
        _weapons.AddChild(FlightHud.Label("AMMUNITION  /  KEPT IF THE SHIP IS DESTROYED", 11, FlightHud.Teal));
        foreach (var ammo in rows)
        {
            var held = profile.Inventory.GetValueOrDefault(ammo.Id);
            var room = Math.Max(0, ammo.MaxCarried - held);
            var affordable = ammo.Buy == 0 ? room : (int)Math.Min(room, profile.Wallet / ammo.Buy);
            var some = Math.Min(50, affordable);
            _weapons.AddChild(Row(Cell(ammo.Name, 190), Cell($"{ammo.Buy:N0} cr", 50), Cell($"held {held} / {ammo.MaxCarried}", 120),
                ActionButton($"BUY {Math.Max(1, some)}", $"ammo:{ammo.Id}", some == 0, () => MunitionRequested?.Invoke(ammo.Id, some)),
                ActionButton("FILL", $"ammofill:{ammo.Id}", affordable == 0, () => MunitionRequested?.Invoke(ammo.Id, affordable)),
                ActionButton("SELL ALL", $"ammosell:{ammo.Id}", held == 0, () => MunitionRequested?.Invoke(ammo.Id, -held))));
        }
    }

    private static string Summary(UpgradeEffect e)
    {
        var parts = new List<string>();
        void Add(string name, float value) { if (value != 0) parts.Add($"{name} {value * 100:+0.#;-0.#}%"); }
        Add("thrust", e.ForwardThrust);
        Add("speed", e.MaximumSpeed);
        Add("turn", e.RotationSpeed);
        Add("energy", e.MaximumEnergy);
        Add("regen", e.EnergyRegeneration);
        if (e.MaximumHull != 0) parts.Add($"hull +{e.MaximumHull:0}");
        return parts.Count == 0 ? "no effect yet" : string.Join(", ", parts);
    }

    /// <summary>Compact protection, for example "Kin 2+10% Exp 1+10% En 4%": ignored hull points, then the share of the rest stopped.</summary>
    private static string ArmorSummary(ShipArmor armor)
    {
        static string One(string name, ArmorProtection p) =>
            p.Ignore == 0 && p.Reduction == 0 ? ""
            : p.Ignore == 0 ? $"{name} {p.Reduction * 100:0.#}%"
            : p.Reduction == 0 ? $"{name} {p.Ignore:0.#}"
            : $"{name} {p.Ignore:0.#}+{p.Reduction * 100:0.#}%";
        var parts = new[] { One("Kin", armor.Kinetic), One("Exp", armor.Explosive), One("En", armor.Energy) }.Where(p => p.Length > 0).ToList();
        return parts.Count == 0 ? "no protection" : string.Join(" ", parts);
    }

    private static string ArmorDetail(ShipArmor armor)
    {
        static string One(string name, ArmorProtection p) =>
            $"{name}: ignores {p.Ignore:0.#} hull points of each hit, then stops {p.Reduction * 100:0.#}% of the rest";
        return string.Join("\n", One("Kinetic", armor.Kinetic), One("Explosive", armor.Explosive), One("Energy", armor.Energy));
    }

    private static VBoxContainer Page(TabContainer tabs, string name)
    {
        var scroll = new ScrollContainer { Name = name, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        tabs.AddChild(scroll);
        var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(column);
        return column;
    }

    private static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static HBoxContainer Row(params Control[] cells)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        foreach (var cell in cells) row.AddChild(cell);
        return row;
    }

    private static Label Cell(string text, float width, bool heading = false)
    {
        var label = FlightHud.Label(text, heading ? 11 : 14, heading ? FlightHud.Teal : FlightHud.TextColor);
        label.CustomMinimumSize = new Vector2(width, 0);
        return label;
    }

    private static Button ActionButton(string text, string action, bool disabled, Action pressed)
    {
        var button = FlightHud.Button(text);
        button.CustomMinimumSize = new Vector2(78, 30);
        button.Disabled = disabled;
        button.SetMeta("station_action", action);
        button.Pressed += pressed;
        return button;
    }
}
