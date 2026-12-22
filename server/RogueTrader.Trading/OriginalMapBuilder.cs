using System.Globalization;
using System.Text.Json;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.Trading;

/// <summary>Where a derived sector's player spawn came from: the LIO warp row and its raw position and box.</summary>
public sealed record SectorSpawnSource(int LioRow, string Name, int X, int Y, int Width, int Height, int WarpGroup, int WarpMode, int WarpModeParameter);

/// <summary>The document behind <c>data/sectors/rogue_map.json</c>; <see cref="SectorMap.FromJson"/> reads it.</summary>
public sealed record SectorMapDocument(string Id, string EvidenceClassification, string Source, IReadOnlyList<string> NewRules,
    int Width, int Height, int TileSize, SectorMapOffset LioOffset, IReadOnlyList<int> TerrainPrizeExpireSeconds, IReadOnlyList<TerrainRule> TerrainRules, string TileEncoding,
    int BlockedTiles, IReadOnlyDictionary<string, int> TerrainTiles, string Tiles,
    int InitialEntryWarpGroup, int RespawnWarpGroup, IReadOnlyList<WarpFieldDefinition> WarpFields)
{
    public string ToJson() => JsonSerializer.Serialize(this, StationDefinition.Json).ReplaceLineEndings("\n") + "\n";

    /// <summary>Reads a document written by <see cref="ToJson"/>.</summary>
    public static SectorMapDocument FromJson(string json) =>
        JsonSerializer.Deserialize<SectorMapDocument>(json, StationDefinition.Json) ?? throw new JsonException("Empty sector map document.");
}

public sealed record SectorMapOffset(int X, int Y);

/// <summary>
/// Derives the full-size Rogue sector from the pinned originals (G10 F10, Steve's "continue on the next major tasks",
/// November 4, 2026): the tile map (walls and terrain) from LVL/Rogue.lvl through the G6 reader, each terrain's drop life from
/// CFG [Terrain0..15] PrizeExpire, and the player spawn from the LIO warp the CFG's initial entry group sends a player to.
/// World coordinates are map pixels (see <see cref="SectorMap"/>). The NEW parts are listed in <see cref="MapNewRules"/> and
/// in the sector's evidence note.
/// </summary>
public static class OriginalMapBuilder
{
    public const string MapId = "rogue_map";
    public const string SectorId = "rogue";

    /// <summary>
    /// Pixels the emulator subtracts from every LIO position (LVL/Rogue.lvl OffsetX = OffsetY = 3 tiles, × 16). Pinned by
    /// <c>OriginalMapTests</c> against the LVL header, so builders that do not read the LFS-only LVL can still use it.
    /// </summary>
    public const int LioOffsetPixels = 48;

    /// <summary>NEW: centre of the practice range (targets and asteroids of <c>first_contact.json</c>), in open space east of Cold Harbor.</summary>
    public const float PracticeRangeX = 4400, PracticeRangeY = 1600;

    /// <summary>The team the first pilot joins: CFG [TeamInfo0] Cold Harbor (Steve, November 4, 2026).</summary>
    public const int PilotTeam = 0;

    /// <summary>
    /// CFG [TeamInfo4] Free Traders (RT-F053): MaxPlayers 10, no station area and no SpecificTeam warp in LIO, so it enters and
    /// respawns through the Unassigned escape of warp group 0 (DeepSpaceWarpA). Pilots join it only by choice.
    /// </summary>
    public const int FreeTradersTeam = 4;

    private const int UnassignedMode = 1;

    /// <summary>CFG [Terrain10], the SpaceDock store zone around each team's station. Spawns and stores sit on it.</summary>
    public const int StoreZoneTerrain = 10;

    private const int WarpType = 4;
    private const int FWarpGroup = 14, FWarpMode = 15, FWarpModeParameter = 16;
    private const int SpecificTeamMode = 2;

    private const string WarpRule =
        "Warp rows: every LIO type 4 row is carried in WarpFields in file order (raw LIO position kept in lioX/lioY; x/y = LIO minus the 48 pixel LVL offset, the box centre). Field meaning follows the emulator (LioInfo.WarpField.cs, Logic_Lio.Warp at bb97579; RECONSTRUCTED). initialEntryWarpGroup = CFG [WarpGroup] InitialEntry, respawnWarpGroup = the warp= of [Event] KilledByEnemy/KilledByTeam.";

    public static readonly IReadOnlyList<string> MapNewRules =
    [
        "Tiles: blocked = LVL plane 2 physics (low 5 bits) is not 0, terrain = TerrainLookup[plane 0 & 0x7F] mod 16, 16 pixels per tile: the G6 reader's emulator readings (RECONSTRUCTED). Height rules (PhysicsLow/High) are not applied; every non-zero physics tile blocks.",
        "World coordinates are map pixels from the top-left tile. LIO positions are moved by the LVL OffsetX/OffsetY (3 tiles = 48 pixels) as the emulator does (Logic_Lio.Warp, ArenaLio.hideSpawn).",
        "A ship bounces off a blocked tile as the emulator's bot does (MovementController at bb97579): its centre point is tested, the velocity components whose tile index changed reverse, and the velocity is scaled by VEH BouncePercent/1000. The emulator's 0.7 vertical screen factor is not applied (NEW). Shots stop at the first blocked tile.",
        "A drop lasts the PrizeExpire of the terrain it lands on (CFG [Terrain0] 720 s in open space; [Terrain9] repair docks, [Terrain10] SpaceDock store zones and [Terrain15] refinery and trade zones 120 s), as the emulator takes the terrain under the drop.",
        "Tile bytes: bit 4 = blocked, bits 0-3 = terrain; run-length encoded as (LEB128 run length, tile byte) pairs, base 64.",
    ];

    // ---- Map ----------------------------------------------------------------------------------------------------------

    public static SectorMapDocument BuildMap(string assetsRoot)
    {
        var level = OriginalLevel.LoadRogue(assetsRoot);
        var cfg = OriginalCfg.LoadRogue(assetsRoot);
        return BuildMap(level, cfg, OriginalWarpField.LoadRogue(assetsRoot));
    }

    public static SectorMapDocument BuildMap(OriginalLevel level, OriginalCfg cfg, IReadOnlyList<OriginalWarpField> warps)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(cfg);
        ArgumentNullException.ThrowIfNull(warps);
        var grid = level.CollisionGrid;
        if (OriginalCollisionGrid.TileSizePixels != SectorMap.TileSize)
            throw new OriginalDataException($"The G6 tile size {OriginalCollisionGrid.TileSizePixels} is not the simulation's {SectorMap.TileSize}.");
        if (level.OffsetX * SectorMap.TileSize != LioOffsetPixels || level.OffsetY * SectorMap.TileSize != LioOffsetPixels)
            throw new OriginalDataException($"LVL offset ({level.OffsetX}, {level.OffsetY}) tiles is not the pinned {LioOffsetPixels} pixels.");
        var tiles = new byte[grid.Width * grid.Height];
        var blocked = 0;
        var terrainTiles = new SortedDictionary<int, int>();
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            var terrain = grid.TerrainAt(x, y);
            var isBlocked = grid.IsBlocked(x, y);
            tiles[y * grid.Width + x] = (byte)((isBlocked ? SectorMap.BlockedBit : 0) | terrain);
            if (isBlocked) blocked++;
            terrainTiles[terrain] = terrainTiles.GetValueOrDefault(terrain) + 1;
        }
        var expire = new int[SectorMap.TerrainCount];
        var rules = new TerrainRule[SectorMap.TerrainCount];
        var lines = new List<string>();
        for (var t = 0; t < expire.Length; t++)
        {
            var section = cfg.Section($"Terrain{t}");
            var entry = section.Find("PrizeExpire") ?? throw new OriginalDataException($"CFG [Terrain{t}] has no PrizeExpire.");
            expire[t] = section.Int("PrizeExpire");
            lines.Add(entry.LineNumber.ToString(CultureInfo.InvariantCulture));
            rules[t] = TerrainRuleOf(section);
        }
        return new SectorMapDocument(MapId, "ORIGINAL+RECONSTRUCTED+NEW",
            $"Derived by OriginalMapBuilder from pinned {OriginalLevel.LvlRogue.RelativePath} (version {level.Version}, {grid.Width} x {grid.Height} tiles, offset {level.OffsetX}, {level.OffsetY}) through the G6 reader, and {OriginalCfg.Rogue.RelativePath} [Terrain0..15] PrizeExpire (lines {string.Join(", ", lines)}), Safety, DeleteLiveWeapons, EnergyRate, MaxTimeAllowed and TeamChangeEnabled; regenerate, never hand-edit.",
            MapNewRules, grid.Width, grid.Height, SectorMap.TileSize, new SectorMapOffset(level.OffsetX * SectorMap.TileSize, level.OffsetY * SectorMap.TileSize),
            expire, rules, "rle-leb128-base64", blocked,
            terrainTiles.ToDictionary(p => p.Key.ToString(CultureInfo.InvariantCulture), p => p.Value),
            Convert.ToBase64String(SectorMap.EncodeTiles(tiles)), 0, 0, [])
            .WithWarpRows(cfg, warps);
    }

    /// <summary>
    /// The document with its warp rows and warp-group numbers (re)derived from the CFG and the pinned LIO's type 4 rows. Used by
    /// <see cref="BuildMap(OriginalLevel, OriginalCfg, IReadOnlyList{OriginalWarpField})"/>; also lets the warp part be
    /// regenerated on a checkout that lacks the Git LFS content of the LVL (the tiles are kept as they are).
    /// </summary>
    public static SectorMapDocument WithWarpRows(this SectorMapDocument document, OriginalCfg cfg, IReadOnlyList<OriginalWarpField> warps)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(cfg);
        ArgumentNullException.ThrowIfNull(warps);
        var rules = document.NewRules.Where(r => !r.StartsWith("Warp rows:", StringComparison.Ordinal)).ToList();
        rules.Insert(rules.FindIndex(r => r.StartsWith("Tile bytes:", StringComparison.Ordinal)), WarpRule);
        return document with
        {
            NewRules = rules,
            Source = document.Source.Replace("Safety, DeleteLiveWeapons and EnergyRate;", "Safety, DeleteLiveWeapons, EnergyRate, MaxTimeAllowed and TeamChangeEnabled;", StringComparison.Ordinal),
            TerrainRules = Enumerable.Range(0, SectorMap.TerrainCount).Select(t => TerrainRuleOf(cfg.Section($"Terrain{t}"))).ToArray(),
            InitialEntryWarpGroup = cfg.Section("WarpGroup").Int("InitialEntry"),
            RespawnWarpGroup = RespawnGroup(cfg),
            WarpFields = warps.Select(w => new WarpFieldDefinition(w.Row, w.Name, w.X, w.Y, World(w.X), World(w.Y), w.Width, w.Height, w.RelativeId, w.HuntFrequency,
                w.MinPlayerCount, w.MaxPlayerCount, w.MinPlayersInArea, w.MaxPlayersInArea, w.WarpGroup, (WarpFieldMode)(int)w.Mode, w.ModeParameter, w.SkillLogic)).ToArray(),
        };
    }

    private static TerrainRule TerrainRuleOf(CfgSection section) =>
        new(Flag(section, "Safety"), Flag(section, "DeleteLiveWeapons"), section.Int("EnergyRate"), section.Int("MaxTimeAllowed"), Flag(section, "TeamChangeEnabled"));

    /// <summary>CFG [Event] KilledByEnemy and KilledByTeam both send a destroyed ship through one warp group (<c>reset,warp=0</c> on Rogue).</summary>
    private static int RespawnGroup(OriginalCfg cfg)
    {
        var section = cfg.Section("Event");
        var enemy = OriginalWarpGroup.GroupOfEvent(section.Find("KilledByEnemy")?.Value ?? throw new OriginalDataException("CFG [Event] has no KilledByEnemy."));
        var team = OriginalWarpGroup.GroupOfEvent(section.Find("KilledByTeam")?.Value ?? throw new OriginalDataException("CFG [Event] has no KilledByTeam."));
        return enemy is { } g && enemy == team ? g : throw new OriginalDataException("CFG [Event] KilledByEnemy and KilledByTeam do not name one warp group.");
    }

    private static bool Flag(CfgSection section, string key) => section.Int(key) switch
    {
        0 => false,
        1 => true,
        var other => throw new OriginalDataException($"CFG [{section.Name}] {key}={other} is not 0 or 1."),
    };

    // ---- Sector -------------------------------------------------------------------------------------------------------

    /// <summary>An LIO position as a map position (the emulator's offset; see <see cref="LioOffsetPixels"/>).</summary>
    public static float World(int lio) => lio - LioOffsetPixels;

    /// <summary>
    /// The full-size sector. Every team that the CFG's [WarpGroup] InitialEntry group has a SpecificTeam warp for becomes a
    /// joinable team, in CFG order, spawning at the open point nearest the centre of its first warp box (Cold Harbor SpawnA for
    /// team 0, which is also <see cref="SectorDefinition.PlayerSpawn"/>). The NEW practice range of <paramref name="practice"/>
    /// is moved, unchanged in shape, to <see cref="PracticeRangeX"/>, <see cref="PracticeRangeY"/>.
    /// </summary>
    public static (SectorDefinition Sector, IReadOnlyList<SectorSpawnSource> Spawns) BuildSector(string assetsRoot, SectorDefinition practice, SectorMap map)
    {
        var cfg = OriginalCfg.LoadRogue(assetsRoot);
        var lio = RawRecordReader.Parse(AssetIntegrity.ReadVerified(assetsRoot, OriginalSafeZones.LioRogue), OriginalSafeZones.LioRogue.RelativePath);
        return BuildSector(lio, cfg, practice, map);
    }

    public static (SectorDefinition Sector, IReadOnlyList<SectorSpawnSource> Spawns) BuildSector(IReadOnlyList<RawRecord> lio, OriginalCfg cfg,
        SectorDefinition practice, SectorMap map)
    {
        ArgumentNullException.ThrowIfNull(lio);
        ArgumentNullException.ThrowIfNull(cfg);
        ArgumentNullException.ThrowIfNull(practice);
        ArgumentNullException.ThrowIfNull(map);
        var initialEntryGroup = cfg.Section("WarpGroup").Int("InitialEntry");
        var warps = lio.Where(r => r.FieldCount > FWarpModeParameter && r.Value(0) == WarpType.ToString(CultureInfo.InvariantCulture)
            && r.Int(FWarpGroup).Value == initialEntryGroup && r.Int(FWarpMode).Value == SpecificTeamMode).ToArray();
        var teams = new List<TeamDefinition>();
        var sources = new List<SectorSpawnSource>();
        for (var index = 0; index < OriginalTeamInfo.TeamCount; index++)
        {
            var warp = warps.FirstOrDefault(r => r.Int(FWarpModeParameter).Value == index);
            if (warp is null) continue;
            var info = OriginalTeamInfo.Read(cfg, index);
            var source = new SectorSpawnSource(warp.RowNumber, warp.Value(3).Trim('"'), warp.Int(4).Value, warp.Int(5).Value, warp.Int(6).Value, warp.Int(7).Value,
                warp.Int(FWarpGroup).Value, warp.Int(FWarpMode).Value, warp.Int(FWarpModeParameter).Value);
            var point = map.NearestOpen(new System.Numerics.Vector2(World(source.X), World(source.Y)), source.Width / 2f, source.Height / 2f, StoreZoneTerrain)
                ?? throw new OriginalDataException($"LIO row {source.LioRow} '{source.Name}' has no open tile in its box.");
            sources.Add(source);
            teams.Add(new TeamDefinition
            {
                Index = index,
                Name = info.Name,
                MaxPlayers = info.MaxPlayers,
                Spawn = practice.PlayerSpawn with { X = point.X, Y = point.Y },
                HomeStationId = OriginalStationBuilder.StoreIdOf(index, info.Name),
            });
        }
        if (teams.Count == 0 || teams[0].Index != PilotTeam)
            throw new OriginalDataException($"CFG [WarpGroup] InitialEntry={initialEntryGroup} has no SpecificTeam warp for team {PilotTeam}.");
        // Free Traders (RT-F053): CFG [TeamInfo4]. No station area, no home store and no SpecificTeam warp: the pilot enters through
        // the Unassigned escape of the InitialEntry group (DeepSpaceWarpA). The spawn recorded is only the fallback (NEW: the open
        // tile nearest the escape box centre); WarpResolver draws the real one.
        var freeInfo = OriginalTeamInfo.Read(cfg, FreeTradersTeam);
        if (freeInfo.Name != "Free Traders") throw new OriginalDataException($"CFG [TeamInfo{FreeTradersTeam}] is '{freeInfo.Name}', not Free Traders.");
        var escape = lio.FirstOrDefault(r => r.FieldCount > FWarpModeParameter && r.Value(0) == WarpType.ToString(CultureInfo.InvariantCulture)
                && r.Int(FWarpGroup).Value == initialEntryGroup && r.Int(FWarpMode).Value == UnassignedMode)
            ?? throw new OriginalDataException($"CFG [WarpGroup] InitialEntry={initialEntryGroup} has no Unassigned warp for the Free Traders.");
        var escapeSpawn = map.NearestOpen(new System.Numerics.Vector2(World(escape.Int(4).Value), World(escape.Int(5).Value)), escape.Int(6).Value / 2f, escape.Int(7).Value / 2f)
            ?? throw new OriginalDataException($"LIO row {escape.RowNumber} has no open tile in its box.");
        teams.Add(new TeamDefinition
        {
            Index = FreeTradersTeam,
            Name = freeInfo.Name,
            MaxPlayers = freeInfo.MaxPlayers,
            Spawn = practice.PlayerSpawn with { X = escapeSpawn.X, Y = escapeSpawn.Y },
            HomeStationId = null,
            AutoBalanced = false,
        });
        float dx = PracticeRangeX - practice.PlayerSpawn.X, dy = PracticeRangeY - practice.PlayerSpawn.Y;
        var spawns = string.Join("; ", sources.Select((s, i) => $"team {s.WarpModeParameter} {teams[i].Name}: LIO row {s.LioRow} '{s.Name}' ({s.X}, {s.Y}, box {s.Width} x {s.Height})"));
        var sector = practice with
        {
            Id = SectorId,
            Name = "Rogue",
            EvidenceClassification = "ORIGINAL+NEW",
            MapFile = $"{MapId}.json",
            PlayerSpawn = teams[0].Spawn,
            Targets = practice.Targets.Select(t => t with { X = t.X + dx, Y = t.Y + dy }).ToArray(),
            Asteroids = practice.Asteroids.Select(a => a with { X = a.X + dx, Y = a.Y + dy }).ToArray(),
            Teams = teams,
            Evidence =
            [
                $"Map: {MapId}.json, the pinned LVL/Rogue.lvl at map-pixel scale (1 world unit = 1 original pixel).",
                $"Teams and spawns: the SpecificTeam warps of CFG [WarpGroup] InitialEntry={initialEntryGroup} ({spawns}), minus the LVL offset {LioOffsetPixels}; names and MaxPlayers from CFG [TeamInfoN]. The team spawn recorded here (NEW: the open store-zone (terrain 10) point nearest the centre of the team's first warp box) is only the fallback and the catalog's PlayerSpawn; a pilot who enters or respawns is placed by the warp group itself (WarpResolver over rogue_map.json WarpFields, RT-F052: a random valid row of the team, centre or an open random point in its box).",
                $"NEW (Steve, November 4, 2026): the first pilot joins team {PilotTeam} ({teams[0].Name}); after that each pilot joins the team with the fewest pilots, ties going to the lower team (CFG [Arena] ForceEvenTeams=0: the original did not force even teams).",
                $"Free Traders: CFG [TeamInfo{FreeTradersTeam}] Free Traders (MaxPlayers {freeInfo.MaxPlayers}) has no station area and no SpecificTeam warp, so it has no home store and enters and respawns through the Unassigned escape of warp group {initialEntryGroup}, LIO row {escape.RowNumber} '{escape.Value(3).Trim('"')}' (RT-F053). Its recorded spawn is only the fallback (NEW: the open tile nearest that box's centre). Pilots join it only by choice (autoBalanced=false), never through the balance rule.",
                $"NEW: the practice targets and asteroids of first_contact.json, moved unchanged to ({PracticeRangeX}, {PracticeRangeY}) in open space east of Cold Harbor.",
            ],
        };
        return (sector, sources);
    }

    public static string SectorToJson(SectorDefinition sector) =>
        JsonSerializer.Serialize(sector, StationDefinition.Json).ReplaceLineEndings("\n") + "\n";
}
