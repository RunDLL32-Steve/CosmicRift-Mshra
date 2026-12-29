namespace RogueTrader.OriginalData;

/// <summary>
/// One LIO type 7 docking row of the pinned Rogue.lio (RT-F065, data only): the header fields f[2]..f[7] and the
/// sound archive/member f[26]/f[27], kept raw. Fields f[8]..f[25] and f[28]/f[29] are not decoded; the underlying
/// <see cref="RawRecord"/> keeps them by index. This is a narrow parsed row view through <see cref="RawRecordReader"/>,
/// not the raw-text sightings in <see cref="OriginalSafeZones"/> and not any docking, door or safe-zone behaviour.
/// </summary>
public sealed record OriginalDockingRecord(
    int Row, int Id, string Name, int X, int Y, int Width, int Height, string SoundArchive, string SoundName, RawRecord Record);

public static class OriginalDockingRecords
{
    /// <summary>LIO type number of a docking (Sound) row: f[0].</summary>
    public const int RecordType = 7;
    /// <summary>Version token of every row of the pinned Rogue.lio: f[1].</summary>
    public const string SupportedVersion = "v23";
    /// <summary>Field count of a type 7 row in the pinned file.</summary>
    public const int FieldCount = 30;
    /// <summary>Sound archive of a docking row: f[26].</summary>
    public const string SoundArchive = "SFAmbient";
    /// <summary>Sound member of a docking row: f[27].</summary>
    public const string SoundName = "docking_proceedure";
    public const int SoundArchiveField = 26;
    public const int SoundNameField = 27;

    /// <summary>Row numbers (1-based physical lines) of the 13 docking rows in the pinned Rogue.lio, in file order.</summary>
    public static readonly IReadOnlyList<int> ExpectedRows =
        [12, 40, 41, 42, 43, 44, 45, 46, 47, 48, 60, 61, 62];

    /// <summary>Reads, hash-verifies and parses the pinned LIO/Rogue.lio (the <see cref="OriginalSafeZones.LioRogue"/> pin).</summary>
    public static IReadOnlyList<OriginalDockingRecord> Load(string assetsRoot)
    {
        var lio = AssetIntegrity.ReadVerified(assetsRoot, OriginalSafeZones.LioRogue);
        return FromRecords(RawRecordReader.Parse(lio, OriginalSafeZones.LioRogue.RelativePath));
    }

    /// <summary>
    /// Selects the docking rows (f[26] = <see cref="SoundArchive"/> and f[27] = <see cref="SoundName"/>) from parsed
    /// records. A selected row is validated as type 7, version <see cref="SupportedVersion"/> and exactly
    /// <see cref="FieldCount"/> fields; a row with the docking member under a different archive, or a selected row
    /// with the wrong type, version or field count, throws <see cref="OriginalDataException"/>. An
    /// <see cref="SoundArchive"/> row too short to hold f[27] throws <see cref="OriginalDataFormatException"/> from
    /// <see cref="RawRecord.Value"/>. Type 7 <see cref="SoundArchive"/> rows with a different member are excluded,
    /// not errors. The selected row numbers must
    /// be exactly <see cref="ExpectedRows"/>, in file order; a missing, extra or duplicate row throws
    /// <see cref="OriginalDataException"/>.
    /// </summary>
    public static IReadOnlyList<OriginalDockingRecord> FromRecords(IReadOnlyList<RawRecord> lio)
    {
        ArgumentNullException.ThrowIfNull(lio);
        var list = new List<OriginalDockingRecord>();
        foreach (var r in lio)
        {
            if (r.FieldCount <= SoundArchiveField) continue; // too short to carry a sound archive
            var archive = r.Value(SoundArchiveField);
            if (archive != SoundArchive)
            {
                // A docking member under the wrong archive is a docking candidate with a bad archive; anything
                // else (including rows too short to hold f[27]) is not a docking row.
                if (r.FieldCount > SoundNameField && r.Value(SoundNameField) == SoundName)
                    throw new OriginalDataException($"LIO row {r.RowNumber}: docking sound archive is '{archive}', expected '{SoundArchive}'.");
                continue;
            }
            // Reading f[27] here is deliberate: an SFAmbient row too short to hold it throws
            // OriginalDataFormatException, as a docking candidate must.
            var member = r.Value(SoundNameField);
            if (member != SoundName) continue; // other SFAmbient sounds (rows 63/64) are excluded, not errors
            if (r.Value(0) != RecordType.ToString(System.Globalization.CultureInfo.InvariantCulture))
                throw new OriginalDataException($"LIO row {r.RowNumber}: docking record has type '{r.Value(0)}', expected {RecordType}.");
            if (r.Value(1) != SupportedVersion)
                throw new OriginalDataException($"LIO row {r.RowNumber}: docking record has version '{r.Value(1)}', expected '{SupportedVersion}'.");
            if (r.FieldCount != FieldCount)
                throw new OriginalDataException($"LIO row {r.RowNumber}: docking record has {r.FieldCount} fields, expected {FieldCount}.");
            list.Add(new OriginalDockingRecord(r.RowNumber, r.Int(2).Value, r.Value(3), r.Int(4).Value, r.Int(5).Value,
                r.Int(6).Value, r.Int(7).Value, archive, member, r));
        }
        if (!list.Select(d => d.Row).SequenceEqual(ExpectedRows))
            throw new OriginalDataException(
                $"LIO docking rows are [{string.Join(", ", list.Select(d => d.Row))}]; expected exactly [{string.Join(", ", ExpectedRows)}].");
        return list;
    }
}
