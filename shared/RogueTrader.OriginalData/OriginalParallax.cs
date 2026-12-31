namespace RogueTrader.OriginalData;

/// <summary>
/// One LIO type 9 (Parallax) row of the pinned Rogue.lio (RT-F287..RT-F291), data only. The common header
/// f[0]..f[9] follows <see cref="OriginalLioObject"/>; the type fields f[10]..f[20] stay raw in
/// <see cref="TypeFields"/>. No meaning is assigned to f[10], f[11] or f[19] (or any other type field):
/// they are preserved verbatim and left visible as uninterpreted. No rendering, sprite resolution or
/// parallax motion is done here.
/// </summary>
public sealed record OriginalParallax(
    int Row, int Id, string Name, int X, int Y, int Width, int Height, int RelativeId, int HuntFrequency,
    IReadOnlyList<RawField> TypeFields)
{
    /// <summary>LIO type number of a parallax row.</summary>
    public const int LioType = 9;

    /// <summary>Total field count of a parallax row in the pinned file (f[0]..f[20]).</summary>
    public const int FieldCount = 21;

    /// <summary>First type-specific field index; <see cref="TypeFields"/>[i] is source field f[10+i].</summary>
    public const int FirstTypeFieldIndex = 10;

    /// <summary>Reads a parallax row from an LIO row; throws when the row is not a parallax row or has the wrong field count.</summary>
    public static OriginalParallax From(OriginalLioObject row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Kind != OriginalLioKind.Parallax)
            throw new OriginalDataException($"LIO row {row.Row} is a {row.Kind}, not a Parallax.");
        var r = row.Record;
        if (r.FieldCount != FieldCount)
            throw new OriginalDataFormatException(r.SourceFile, r.RowNumber, null, $"parallax row has {r.FieldCount} fields, expected {FieldCount}.");
        return new OriginalParallax(r.RowNumber, row.Id, row.Name.Trim('"'), row.X, row.Y, row.Width, row.Height, row.RelativeId, row.HuntFrequency,
            row.TypeFields);
    }

    /// <summary>Every parallax row of the LIO rows, in file order.</summary>
    public static IReadOnlyList<OriginalParallax> FromLio(IEnumerable<OriginalLioObject> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return rows.Where(r => r.Kind == OriginalLioKind.Parallax).Select(From).ToArray();
    }

    /// <summary>Every parallax row of the pinned, hash-verified Rogue.lio, in file order.</summary>
    public static IReadOnlyList<OriginalParallax> LoadRogue(string assetsRoot) => FromLio(OriginalLio.LoadRogue(assetsRoot));
}
