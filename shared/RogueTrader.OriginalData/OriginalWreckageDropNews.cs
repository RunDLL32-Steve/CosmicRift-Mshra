using System.Text.RegularExpressions;

namespace RogueTrader.OriginalData;

/// <summary>One hull's raw VEH f[68]/f[69] drop beside the ITM row f[68] names.</summary>
public sealed record OriginalWreckageHullDrop(OriginalHull Hull, OriginalInt DropItemId, OriginalInt DropQuantity, OriginalItem DropItem);

/// <summary>
/// Data-pinning view of RT-F043 "wreckage drop conflict" (evidence only, no rule). It pins, from the hash-verified
/// canonical package, NWS/Rogue.nws lines 41, 301, 338, 339, 340 and 359 verbatim, each with the nearest
/// <c>*</c>-heading above it and that heading's date when dated, beside the VEH f[68]/f[69] drop of every
/// selectable hull and of the pirate and Null rows NWS 340 names (VEH 403, 401 and 405). The dated rows do not agree with each other or with the raw drop: line 359 (5/7/02) says
/// 25% of unrefined minerals and wreckage, lines 338/340 (2/19/03) say more than 1 wreckage / a large amount
/// plus part of any ammo, and line 301 (2/24/03, the latest of these rows, not of the file) says 100% of the wrecks carried.
/// Every hull, and each of those three rows, still carries f[68]=2008 / f[69]=1 (ITM row 87, Wreckage). No quantity, fraction, ammo-spill
/// or spec/team-change behaviour is implemented or chosen here; RT-F043 stays open.
/// </summary>
public sealed class OriginalWreckageDropNews
{
    public const int NwsOverviewWreckage = 41;
    public const int NwsDrop100Percent = 301;
    public const int NwsMoreThanOneWreckage = 338;
    public const int NwsAmmoWeight = 339;
    public const int NwsNullPirateLargeAmount = 340;
    public const int NwsDrop25Percent = 359;

    /// <summary>The pinned NWS lines, in file order.</summary>
    public static readonly int[] NwsLines = [NwsOverviewWreckage, NwsDrop100Percent, NwsMoreThanOneWreckage, NwsAmmoWeight, NwsNullPirateLargeAmount, NwsDrop25Percent];

    /// <summary>VEH f[68] value carried by every hull in the pinned file (ITM row 87, Wreckage).</summary>
    public const int WreckageItemId = 2008;
    public const int WreckageItemRowNumber = 87;

    private static readonly Regex DatedHeading = new(@"^\*+\s*(\d{1,2}/\d{1,2}/\d{2})\s*$", RegexOptions.CultureInvariant);

    private OriginalWreckageDropNews(IReadOnlyList<OriginalNwsEvidenceLine> lines, IReadOnlyList<OriginalWreckageHullDrop> hullDrops, IReadOnlyList<OriginalPirateStationDropRow> npcDrops, OriginalItem wreckageItem, IReadOnlyList<string> visibleMismatches)
    {
        Lines = lines;
        HullDrops = hullDrops;
        NpcDrops = npcDrops;
        WreckageItem = wreckageItem;
        VisibleMismatches = visibleMismatches;
    }

    /// <summary>The pinned lines, each with its nearest heading above it and that heading's date (null when undated).</summary>
    public IReadOnlyList<OriginalNwsEvidenceLine> Lines { get; }
    /// <summary>Every hull's raw f[68]/f[69] drop, in RPG file order.</summary>
    public IReadOnlyList<OriginalWreckageHullDrop> HullDrops { get; }
    /// <summary>Raw f[68]/f[69] drops of the rows NWS 340 may refer to: VEH 403 PirateStation, then 401 and 405 (the "Null" structures), as read by <see cref="OriginalPirateStation"/>.</summary>
    public IReadOnlyList<OriginalPirateStationDropRow> NpcDrops { get; }
    /// <summary>ITM id 2008, row 87, named Wreckage.</summary>
    public OriginalItem WreckageItem { get; }
    /// <summary>Where the pinned texts do not line up with each other or with the raw drop. Informational; no value is changed.</summary>
    public IReadOnlyList<string> VisibleMismatches { get; }

    /// <summary>The pinned entry for one of <see cref="NwsLines"/>.</summary>
    public OriginalNwsEvidenceLine Line(int lineNumber) => Lines.SingleOrDefault(l => l.Line.LineNumber == lineNumber)
        ?? throw new OriginalDataException($"NWS line {lineNumber} is not one of the pinned wreckage-drop lines.");

    /// <summary>Reads and hash-verifies RPG/Rogue.rpg, VEH/Rogue.veh, ITM/Rogue_mp.itm and NWS/Rogue.nws (never writes them) and builds the view.</summary>
    public static OriginalWreckageDropNews Load(string assetsRoot) =>
        Resolve(OriginalVehicleCatalog.Load(assetsRoot), OriginalHullCatalog.Load(assetsRoot), OriginalItemCatalog.Load(assetsRoot), OriginalNws.LoadRogue(assetsRoot));

    public static OriginalWreckageDropNews Resolve(OriginalVehicleCatalog vehicles, OriginalHullCatalog hulls, OriginalItemCatalog items, OriginalNws nws)
    {
        var lines = NwsLines.Select(n => WithHeading(nws, nws.Range(n, n)[0])).ToList();
        Require(lines, NwsOverviewWreckage, "small piece of wreckage");
        Require(lines, NwsDrop100Percent, "100% of wrecks they are carrying");
        Require(lines, NwsMoreThanOneWreckage, "more than 1 wreckage");
        Require(lines, NwsNullPirateLargeAmount, "a large amount of wreckage");
        Require(lines, NwsDrop25Percent, "25% of your unrefined minerals and wreckage");

        var wreckage = items.Items.SingleOrDefault(i => i.Id == WreckageItemId)
            ?? throw new OriginalDataException($"No ITM row with id {WreckageItemId}.");
        if (wreckage.RowNumber != WreckageItemRowNumber || wreckage.Name != "Wreckage")
            throw new OriginalDataException($"ITM id {WreckageItemId} is row {wreckage.RowNumber} '{wreckage.Name}', expected row {WreckageItemRowNumber} 'Wreckage'.");

        var drops = hulls.Hulls.Select(h =>
        {
            var drop = items.Items.FirstOrDefault(i => i.Id == h.DropItemId.Value)
                ?? throw new OriginalDataException($"Hull '{h.Name}' VEH f[{VehFields.DropItemId}]={h.DropItemId.Value} names no ITM row.");
            return new OriginalWreckageHullDrop(h, h.DropItemId, h.DropQuantity, drop);
        }).ToList();
        if (drops.Count == 0) throw new OriginalDataException("No hulls were loaded.");

        var pirate = OriginalPirateStation.Resolve(vehicles, items, hulls, nws);
        var r = pirate.Record;
        List<OriginalPirateStationDropRow> npcDrops =
            [new(r.Id, r.Name, r.Hitpoints.Value, r.DropItemId.Value, r.DropItemQuantity.Value, r.ExplodeItemId.Value), .. pirate.NullDropComparison];

        return new OriginalWreckageDropNews(lines, drops, npcDrops, wreckage, DescribeMismatches(lines, drops, npcDrops));
    }

    private static void Require(IReadOnlyList<OriginalNwsEvidenceLine> lines, int lineNumber, string needle)
    {
        var line = lines.Single(l => l.Line.LineNumber == lineNumber).Line;
        if (!line.Text.Contains(needle, StringComparison.Ordinal))
            throw new OriginalDataException($"NWS line {lineNumber} does not contain '{needle}': '{line.Text}'.");
    }

    private static OriginalNwsEvidenceLine WithHeading(OriginalNws nws, OriginalNwsLine line)
    {
        for (var n = line.LineNumber - 1; n >= 1; n--)
        {
            var h = nws.Lines[n - 1];
            if (h.Text.StartsWith('*'))
            {
                var m = DatedHeading.Match(h.Text);
                return new OriginalNwsEvidenceLine(line, h, m.Success ? m.Groups[1].Value : null);
            }
        }
        // A missing heading is a loud failure, not a silent omission: the caller cannot mistake a
        // heading-less line for one pinned under a heading.
        throw new OriginalDataException($"NWS line {line.LineNumber} has no heading above it.");
    }

    private static IReadOnlyList<string> DescribeMismatches(IReadOnlyList<OriginalNwsEvidenceLine> lines, IReadOnlyList<OriginalWreckageHullDrop> drops, IReadOnlyList<OriginalPirateStationDropRow> npcDrops)
    {
        var notes = new List<string>();
        var allSingleWreckage = drops.All(d => d.DropItemId.Value == WreckageItemId && d.DropQuantity.Value == 1);
        if (allSingleWreckage)
        {
            notes.Add($"All {drops.Count} hulls carry VEH f[{VehFields.DropItemId}]={WreckageItemId} / f[{VehFields.DropQuantity}]=1 (ITM row {WreckageItemRowNumber} '{drops[0].DropItem.Name}'), "
                + $"while NWS {NwsMoreThanOneWreckage} (under '{lines.Single(l => l.Line.LineNumber == NwsMoreThanOneWreckage).Heading.Text}') says a destroyed player drops 'more than 1 wreckage' and NWS {NwsNullPirateLargeAmount} says Null/Pirates drop 'a large amount of wreckage'.");
            notes.Add($"No field in the pinned VEH/ITM hull drop backs a larger quantity, a 25% amount, or an ammo fraction: the only drop fields pinned are VEH f[{VehFields.DropItemId}] and f[{VehFields.DropQuantity}], both 2008 x1 on every hull, and NWS {NwsMoreThanOneWreckage} also promises 'part of any ammo' with no fraction stated anywhere in these rows.");
        }
        else
        {
            notes.Add($"Hull drops are not uniform (f[{VehFields.DropItemId}]/f[{VehFields.DropQuantity}] differ across the {drops.Count} hulls); the NWS {NwsMoreThanOneWreckage}/{NwsNullPirateLargeAmount} quantity text is not reconciled with them here.");
        }
        notes.Add($"NWS {NwsNullPirateLargeAmount} says Null/Pirates drop 'a large amount of wreckage', while the pirate and Null rows carry (raw f[{VehFields.DropItemId}] x f[{VehFields.DropQuantity}]): "
            + string.Join(", ", npcDrops.Select(d => $"VEH {d.VehicleId} {d.Name} {d.DropItemId} x{d.DropItemQuantity}")) + ".");
        var oldest = lines.Single(l => l.Line.LineNumber == NwsDrop25Percent);
        var latest = lines.Single(l => l.Line.LineNumber == NwsDrop100Percent);
        notes.Add($"Revision order: NWS {oldest.Line.LineNumber} (under '{oldest.Heading.Text}', date {oldest.HeadingDate ?? "undated"}) says 25% of unrefined minerals and wreckage, NWS {NwsMoreThanOneWreckage}/{NwsNullPirateLargeAmount} (under '{lines.Single(l => l.Line.LineNumber == NwsMoreThanOneWreckage).Heading.Text}') say more than 1 / a large amount, and NWS {latest.Line.LineNumber} (under '{latest.Heading.Text}', date {latest.HeadingDate ?? "undated"}) says 100% of wrecks carried; the scopes differ too (minerals and wreckage vs wrecks carried), so no one row is taken as the winning rule and the undated NWS {NwsOverviewWreckage} 'small piece of wreckage' is not dated against them.");
        notes.Add($"NWS {NwsAmmoWeight} (under '{lines.Single(l => l.Line.LineNumber == NwsAmmoWeight).Heading.Text}') is about ammo weight, not a drop fraction; it does not state how much ammo or wreckage is dropped.");
        return notes;
    }
}
