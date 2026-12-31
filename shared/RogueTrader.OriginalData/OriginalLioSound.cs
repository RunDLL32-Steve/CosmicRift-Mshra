namespace RogueTrader.OriginalData;

/// <summary>
/// One LIO type 7 (Sound) row of the pinned Rogue.lio (RT-F329–RT-F334). Header fields f[0]..f[9] follow
/// <c>LioInfo.cs</c> and type fields f[10]..f[28] follow <c>LioInfo.Sound.cs</c> at bb97579 (the emulator is a
/// reconstruction of the original server: RECONSTRUCTED, labels only, not native evidence). The emulator reads
/// nothing at f[29]; <see cref="TrailingField"/> preserves that raw value unread and no meaning is assigned to it.
/// The box (X/Y/Width/Height) is kept as the file's own numbers only: it is not a docking boundary, trigger region,
/// or safe zone, and no playback, docking, store, or entry/exit behaviour is implied. Units and trigger semantics
/// of Frequency, PlayOdds, TriggerDelay and MaxPlayerCount are not interpreted.
/// </summary>
public sealed record OriginalLioSound(
    int Row, int Id, string Name, int X, int Y, int Width, int Height, int RelativeId, int HuntFrequency,
    int Frequency, int PlayOdds, bool IsTriggeredOnEntry, int TriggerDelay, int SoundVolume, int MinPlayerCount,
    int MaxPlayerCount, int InactiveFrame, string SoundGfxBlobName, string SoundGfxBlobId, int LightPermutation,
    int PaletteOffset, int Hue, int Saturation, int Value, int AnimationTime, string SoundBlobName, string SoundBlobId,
    int Simultaneous, int TrailingField)
{
    /// <summary>LIO type number of a Sound row.</summary>
    public const int LioType = 7;

    /// <summary>Total field count of a Sound row in the pinned file (f[0]..f[29]).</summary>
    public const int FieldCount = 30;

    public const int FFrequency = 10, FPlayOdds = 11, FIsTriggeredOnEntry = 12, FTriggerDelay = 13,
        FSoundVolume = 14, FMinPlayerCount = 15, FMaxPlayerCount = 16, FInactiveFrame = 17,
        FSoundGfxBlobName = 18, FSoundGfxBlobId = 19, FLightPermutation = 20, FPaletteOffset = 21, FHue = 22,
        FSaturation = 23, FValue = 24, FAnimationTime = 25, FSoundBlobName = 26, FSoundBlobId = 27,
        FSimultaneous = 28, FTrailingField = 29;

    /// <summary>Reads a Sound row from an LIO row; throws when the row is not a Sound row or has the wrong field count.</summary>
    public static OriginalLioSound From(OriginalLioObject row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Kind != OriginalLioKind.Sound)
            throw new OriginalDataException($"LIO row {row.Row} is a {row.Kind}, not a Sound row.");
        var r = row.Record;
        if (r.FieldCount != FieldCount)
            throw new OriginalDataFormatException(r.SourceFile, r.RowNumber, null, $"sound row has {r.FieldCount} fields, expected {FieldCount}.");
        return new OriginalLioSound(r.RowNumber, row.Id, row.Name.Trim('"'), row.X, row.Y, row.Width, row.Height,
            row.RelativeId, row.HuntFrequency,
            r.Int(FFrequency).Value, r.Int(FPlayOdds).Value, r.Int(FIsTriggeredOnEntry).Value != 0,
            r.Int(FTriggerDelay).Value, r.Int(FSoundVolume).Value, r.Int(FMinPlayerCount).Value,
            r.Int(FMaxPlayerCount).Value, r.Int(FInactiveFrame).Value, QuotedString(r, FSoundGfxBlobName),
            QuotedString(r, FSoundGfxBlobId), r.Int(FLightPermutation).Value, r.Int(FPaletteOffset).Value,
            r.Int(FHue).Value, r.Int(FSaturation).Value, r.Int(FValue).Value, r.Int(FAnimationTime).Value,
            QuotedString(r, FSoundBlobName), QuotedString(r, FSoundBlobId), r.Int(FSimultaneous).Value,
            r.Int(FTrailingField).Value);
    }

    /// <summary>Every Sound row of the LIO rows, in file order; other kinds are skipped.</summary>
    public static IReadOnlyList<OriginalLioSound> FromLio(IEnumerable<OriginalLioObject> rows) =>
        rows.Where(r => r.Kind == OriginalLioKind.Sound).Select(From).ToArray();

    /// <summary>Every Sound row of the pinned, hash-verified Rogue.lio, in file order.</summary>
    public static IReadOnlyList<OriginalLioSound> LoadRogue(string assetsRoot) => FromLio(OriginalLio.LoadRogue(assetsRoot));

    // CSVReader.GetQuotedString: replace '"' with a space, then trim whitespace. RawRecord.Value has already
    // stripped the surrounding quotes, so this cleans any stray quote or padding inside the value.
    private static string QuotedString(RawRecord r, int index) => r.Value(index).Replace("\"", " ").Trim();
}
