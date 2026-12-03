namespace RogueTrader.OriginalData;

/// <summary>
/// How a warp row is offered to a player, f[15] of an LIO type 4 row. Names follow the InfantryOnline emulator
/// (<c>LioInfo.WarpField.WarpMode</c>, bb97579); the emulator's <c>Warp.cs</c> acts on <see cref="SpecificTeam"/> and
/// <see cref="Unassigned"/> only, the other three behave like <see cref="Anybody"/> there (RECONSTRUCTED).
/// </summary>
public enum OriginalWarpMode
{
    Anybody = 0,
    Unassigned = 1,
    SpecificTeam = 2,
    TeamMultiple = 3,
    SessionMultiple = 4,
}

/// <summary>
/// One LIO type 4 (WarpField) row of the pinned Rogue.lio, every field the emulator reads (RT-F052). General fields f[3]..f[9] and
/// type fields f[10]..f[17] follow <c>LioInfo.cs</c> / <c>LioInfo.WarpField.cs</c> at bb97579 (the emulator is a reconstruction of
/// the original server: RECONSTRUCTED). X/Y are the raw LIO position (the emulator subtracts the LVL offset, 48 pixels on Rogue, to
/// get a map position); the box is X/Y +- Width/2, Height/2 as <c>Logic_Lio.Warp</c> and <c>getPlayersInBox</c> halve it.
/// </summary>
public sealed record OriginalWarpField(
    int Row, int Id, string Name, int X, int Y, int Width, int Height, int RelativeId, int HuntFrequency,
    int MinPlayerCount, int MaxPlayerCount, int MinPlayersInArea, int MaxPlayersInArea,
    int WarpGroup, OriginalWarpMode Mode, int ModeParameter, string SkillLogic)
{
    /// <summary>LIO type number of a warp field row.</summary>
    public const int LioType = 4;

    /// <summary>Total field count of a warp row in the pinned file (f[0]..f[17]).</summary>
    public const int FieldCount = 18;

    public const int FMinPlayerCount = 10, FMaxPlayerCount = 11, FMinPlayersInArea = 12, FMaxPlayersInArea = 13,
        FWarpGroup = 14, FWarpMode = 15, FWarpModeParameter = 16, FSkillLogic = 17;

    /// <summary>Reads a warp row from an LIO row; throws when the row is not a warp field or carries an unknown mode.</summary>
    public static OriginalWarpField From(OriginalLioObject row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Kind != OriginalLioKind.WarpField)
            throw new OriginalDataException($"LIO row {row.Row} is a {row.Kind}, not a WarpField.");
        var r = row.Record;
        if (r.FieldCount != FieldCount)
            throw new OriginalDataFormatException(r.SourceFile, r.RowNumber, null, $"warp row has {r.FieldCount} fields, expected {FieldCount}.");
        var mode = r.Int(FWarpMode).Value;
        if (!Enum.IsDefined(typeof(OriginalWarpMode), mode))
            throw new OriginalDataFormatException(r.SourceFile, r.RowNumber, FWarpMode, $"unknown warp mode {mode}.");
        return new OriginalWarpField(r.RowNumber, row.Id, row.Name.Trim('"'), row.X, row.Y, row.Width, row.Height, row.RelativeId, row.HuntFrequency,
            r.Int(FMinPlayerCount).Value, r.Int(FMaxPlayerCount).Value, r.Int(FMinPlayersInArea).Value, r.Int(FMaxPlayersInArea).Value,
            r.Int(FWarpGroup).Value, (OriginalWarpMode)mode, r.Int(FWarpModeParameter).Value, r.Value(FSkillLogic));
    }

    /// <summary>Every warp row of the LIO rows, in file order.</summary>
    public static IReadOnlyList<OriginalWarpField> FromLio(IEnumerable<OriginalLioObject> rows) =>
        rows.Where(r => r.Kind == OriginalLioKind.WarpField).Select(From).ToArray();

    /// <summary>Every warp row of the pinned, hash-verified Rogue.lio, in file order.</summary>
    public static IReadOnlyList<OriginalWarpField> LoadRogue(string assetsRoot) => FromLio(OriginalLio.LoadRogue(assetsRoot));
}

/// <summary>
/// The warp rows that share one f[14] warp group number (RT-F052). The CFG names groups by number: <c>[WarpGroup] InitialEntry</c>
/// and <c>LostVehicle</c> are 0 on Rogue, and [Event] strings send a player through a group with <c>warp=N</c>
/// (<c>JoinTeam=...,warp=0</c>, <c>KilledByEnemy=reset,warp=0</c>). Group 0 holds the team spawns, group 9 the Random Hyper Jump
/// and group 10 the Hyper Buoy warp.
/// </summary>
public sealed record OriginalWarpGroup(int Id, IReadOnlyList<OriginalWarpField> Fields)
{
    /// <summary>Groups the rows by f[14], ordered by group number; rows keep file order inside a group.</summary>
    public static IReadOnlyList<OriginalWarpGroup> Group(IEnumerable<OriginalWarpField> fields) =>
        fields.GroupBy(f => f.WarpGroup).OrderBy(g => g.Key).Select(g => new OriginalWarpGroup(g.Key, g.ToArray())).ToArray();

    /// <summary>The warp group a CFG event string sends a player through (the <c>warp=N</c> option), or null when it has none.</summary>
    public static int? GroupOfEvent(string eventString)
    {
        ArgumentNullException.ThrowIfNull(eventString);
        foreach (var part in eventString.Split(','))
        {
            var p = part.Trim();
            if (p.StartsWith("warp=", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(p.AsSpan(5), System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var n))
                return n;
        }
        return null;
    }
}
