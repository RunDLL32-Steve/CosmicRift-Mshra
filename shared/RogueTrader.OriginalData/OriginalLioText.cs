namespace RogueTrader.OriginalData;

/// <summary>
/// One LIO type 8 (Text) row of the pinned Rogue.lio (RT-F297), every field the emulator reads (f[10]..f[12]).
/// Field order and meaning follow <c>LioInfo.Text.cs</c> at bb97579 (RECONSTRUCTED, as in
/// <see cref="OriginalLioKind"/>). The text is kept verbatim as decoded: no display, rendering or trigger
/// behaviour is implied. This is a data-clause decode pin only.
/// </summary>
public sealed record OriginalLioText(
    int Row, int Id, string Name, int X, int Y, int Width, int Height, int RelativeId, int HuntFrequency,
    int Color, int Frequency, string Text)
{
    /// <summary>LIO type number of a text row.</summary>
    public const int LioType = 8;

    /// <summary>Total field count of a text row in the pinned file (f[0]..f[12]).</summary>
    public const int FieldCount = 13;

    public const int FColor = 10, FFrequency = 11, FText = 12;

    /// <summary>Reads a text row from an LIO row; throws when the row is not a text row or has the wrong field count.</summary>
    public static OriginalLioText From(OriginalLioObject row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Kind != OriginalLioKind.Text)
            throw new OriginalDataException($"LIO row {row.Row} is a {row.Kind}, not a Text.");
        var r = row.Record;
        if (r.FieldCount != FieldCount)
            throw new OriginalDataFormatException(r.SourceFile, r.RowNumber, null, $"text row has {r.FieldCount} fields, expected {FieldCount}.");
        return new OriginalLioText(r.RowNumber, row.Id, row.Name, row.X, row.Y, row.Width, row.Height, row.RelativeId, row.HuntFrequency,
            r.Int(FColor).Value, r.Int(FFrequency).Value, r.Value(FText));
    }

    /// <summary>Every text row of the LIO rows, in file order.</summary>
    public static IReadOnlyList<OriginalLioText> FromLio(IEnumerable<OriginalLioObject> rows) =>
        rows.Where(r => r.Kind == OriginalLioKind.Text).Select(From).ToArray();

    /// <summary>Every text row of the pinned, hash-verified Rogue.lio, in file order.</summary>
    public static IReadOnlyList<OriginalLioText> LoadRogue(string assetsRoot) => FromLio(OriginalLio.LoadRogue(assetsRoot));
}
