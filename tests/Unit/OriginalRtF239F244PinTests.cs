using System.Reflection;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Raw-row pins for RT-F239-RT-F244: ITM/Rogue_mp.itm rows 171-176 (GunSat 47, BeamSat 48,
/// Computer Laser Cannon 1078, Computer Particle Beam 1083, Fusion Torch 1085,
/// Bio Orbitor-child-LT 1086). Data/reference only, read through the unmodified
/// <see cref="OriginalItemReferenceResolver"/> and <see cref="OriginalItemCatalog"/>: every value is
/// raw and unscaled, no store, fitting, firing, deployment or damage behaviour is asserted.
/// Rows 171-174 and 176 sell 0 is pinned here; <c>OriginalProductionItemTests</c> does not assert it.
/// Tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalRtF239F244PinTests
{
    private sealed record Pin(
        string Feature, int Row, int Id, string Name, string Category, string Logic,
        int RecordType, int FieldCount, int Mass, int Buy, int Sell, int[] Skills, int[] Percents,
        int? F93);

    private static readonly Pin[] Pins =
    [
        new("RT-F239", 171, 47, "GunSat", "Equipment", "", 7, 94, 500000, 0, 0, [], [], 410),
        new("RT-F240", 172, 48, "BeamSat", "Equipment", "", 7, 94, 500000, 0, 0, [], [], 411),
        new("RT-F241", 173, 1078, "Computer Laser Cannon", "SpecialEffects", "", 6, 227, 0, 0, 0, [], [], 10000),
        new("RT-F242", 174, 1083, "Computer Particle Beam", "SpecialEffects", "", 6, 227, 0, 0, 0, [], [], 10000),
        new("RT-F243", 175, 1085, "Fusion Torch", "Cannon", "5|10|1|4|8|15", 6, 227, 0, 5500, 4000, [5, 10, 1, 4, 8, 15], [], 10000),
        new("RT-F244", 176, 1086, "Bio Orbitor-child-LT", "ChildProjectiles", "(1|3|4|11)!%1", 6, 227, 0, 0, 0, [1, 3, 4, 11], [1], 10000),
    ];

    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static readonly Lazy<OriginalItemCatalog> Catalog =
        new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static void Eq<T>(T expected, T actual, string why) =>
        Assert.True(EqualityComparer<T>.Default.Equals(expected, actual), $"{why}: expected {expected}, got {actual}");

    private static void SeqEq(int[] expected, IEnumerable<int> actual, string why) =>
        Assert.True(expected.SequenceEqual(actual), $"{why}: expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}]");

    private static void AssertPinMatches(Pin p, OriginalItemReferences r)
    {
        var why = $"{p.Feature} {p.Name}";
        var record = r.Item.Record;
        Eq("ITM/Rogue_mp.itm", r.SourceFile, why);
        Eq(p.Row, r.RowNumber, why);
        Eq("v57", r.VersionToken, why);
        Eq(p.RecordType, r.RecordType, why);
        Eq(p.FieldCount, r.FieldCount, why);
        Eq(p.FieldCount, r.Fields.Count, why);
        Eq(p.Id, r.Id, why);
        Eq(p.Name, r.Name, why);
        Eq(p.Category, r.Category, why);
        Eq(p.Logic, r.LogicRaw, why);
        Eq((7, p.Mass), (r.Mass.FieldIndex, r.Mass.Value), why);
        Eq((8, p.Buy), (r.Buy.FieldIndex, r.Buy.Value), why);
        Eq((15, p.Sell), (r.Sell.FieldIndex, r.Sell.Value), why);
        Eq(p.Row, record.RowNumber, why);
        Eq(p.FieldCount, record.FieldCount, why);
        Eq(p.RecordType, record.Int(0).Value, why);
        Eq(p.Id, record.Int(2).Value, why);
        Eq(p.Name, record.Value(3), why);
        Eq(p.Category, record.Value(4), why);
        Eq(p.Logic, record.Value(5), why);
        Eq(p.Mass, record.Int(7).Value, why);
        Eq(p.Buy, record.Int(8).Value, why);
        Eq(p.Sell, record.Int(15).Value, why);
        Assert.True(Enumerable.Range(0, p.FieldCount).SequenceEqual(r.Fields.Select(f => f.Index)), why);
        if (p.F93 is { } f93)
        {
            Eq(f93, record.Int(93).Value, why);
            Eq(f93.ToString(), r.Fields[93].Value, why);
        }
        if (p.Logic.Length == 0)
        {
            Assert.IsType<SkillLogicEmpty>(r.Logic);
        }
        else
        {
            Assert.IsNotType<SkillLogicEmpty>(r.Logic);
            Eq(p.Logic, r.Logic!.ToString(), why);
        }
        SeqEq(p.Skills, r.SkillReferences.Select(s => s.SkillId), $"{why} skills");
        SeqEq(p.Percents, r.PercentReferences, $"{why} percents");
        Assert.Empty(r.VehicleReferences);
    }

    private static void AssertSamePin(OriginalItemReferences a, OriginalItemReferences b)
    {
        Eq(a.SourceFile, b.SourceFile, "same pin source");
        Eq(a.RowNumber, b.RowNumber, "same pin row");
        Eq(a.VersionToken, b.VersionToken, "same pin version");
        Eq(a.RecordType, b.RecordType, "same pin record type");
        Eq(a.FieldCount, b.FieldCount, "same pin field count");
        Eq(a.Fields.Count, b.Fields.Count, "same pin fields count");
        Eq(a.Id, b.Id, "same pin id");
        Eq(a.Name, b.Name, "same pin name");
        Eq(a.Category, b.Category, "same pin category");
        Eq(a.LogicRaw, b.LogicRaw, "same pin logic");
        Eq((a.Mass.FieldIndex, a.Mass.Value), (b.Mass.FieldIndex, b.Mass.Value), "same pin mass");
        Eq((a.Buy.FieldIndex, a.Buy.Value), (b.Buy.FieldIndex, b.Buy.Value), "same pin buy");
        Eq((a.Sell.FieldIndex, a.Sell.Value), (b.Sell.FieldIndex, b.Sell.Value), "same pin sell");
        Eq(a.Logic?.GetType(), b.Logic?.GetType(), "same pin logic type");
        Eq(a.Logic?.ToString(), b.Logic?.ToString(), "same pin logic text");
        SeqEq(a.SkillReferences.Select(s => s.SkillId).ToArray(), b.SkillReferences.Select(s => s.SkillId), "same pin skills");
        SeqEq(a.PercentReferences.ToArray(), b.PercentReferences, "same pin percents");
        Assert.Empty(b.VehicleReferences);
        Assert.True(a.Fields.Select(f => f.Value).SequenceEqual(b.Fields.Select(f => f.Value)), "same pin raw field values");
        Assert.True(a.Fields.Select(f => f.Index).SequenceEqual(b.Fields.Select(f => f.Index)), "same pin raw field indexes");
        if (a.FieldCount > 93 && b.FieldCount > 93)
        {
            Eq(a.Item.Record.Int(93).FieldIndex, b.Item.Record.Int(93).FieldIndex, "same pin f[93] index");
            Eq(a.Item.Record.Int(93).Value, b.Item.Record.Int(93).Value, "same pin f[93]");
            Eq(a.Item.Record.Value(93), b.Item.Record.Value(93), "same pin f[93] raw");
        }
    }

    [RequiresOriginalAssetsFact]
    public void AllSixRowsPinIdentityCostsLogicAndRawFields()
    {
        foreach (var p in Pins)
        {
            var why = $"{p.Feature} {p.Name}";
            var r = Resolver.Value.Resolve(p.Id);
            var item = Catalog.Value.ById(p.Id);
            var record = item.Record;

            Eq("ITM/Rogue_mp.itm", r.SourceFile, why);
            Eq(p.Row, r.RowNumber, why);
            Eq("v57", r.VersionToken, why);
            Eq(p.RecordType, r.RecordType, why);
            Eq(p.FieldCount, r.FieldCount, why);
            Eq(p.FieldCount, r.Fields.Count, why);
            Eq(p.Id, r.Id, why);
            Eq(p.Name, r.Name, why);
            Eq(p.Category, r.Category, why);
            Eq(p.Logic, r.LogicRaw, why);
            Eq((7, p.Mass), (r.Mass.FieldIndex, r.Mass.Value), why);
            Eq((8, p.Buy), (r.Buy.FieldIndex, r.Buy.Value), why);
            Eq((15, p.Sell), (r.Sell.FieldIndex, r.Sell.Value), why);
            // Same raw row through the catalog API: f[0], f[2], f[3], f[4], f[5], f[7], f[8], f[15].
            Eq(p.Row, record.RowNumber, why);
            Eq(p.FieldCount, record.FieldCount, why);
            Eq(p.RecordType, record.Int(0).Value, why);
            Eq(p.Id, record.Int(2).Value, why);
            Eq(p.Name, record.Value(3), why);
            Eq(p.Category, record.Value(4), why);
            Eq(p.Logic, record.Value(5), why);
            Eq(p.Mass, record.Int(7).Value, why);
            Eq(p.Buy, record.Int(8).Value, why);
            Eq(p.Sell, record.Int(15).Value, why);
            Assert.True(Enumerable.Range(0, p.FieldCount).SequenceEqual(r.Fields.Select(f => f.Index)), why);
            if (p.F93 is { } f93)
            {
                Eq(f93, record.Int(93).Value, why);
                Eq(f93.ToString(), r.Fields[93].Value, why);
            }
            Assert.Empty(r.VehicleReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Type6RowsResolveSkillAndPercentReferencesExactly()
    {
        var fusion = Resolver.Value.Resolve(1085);
        Eq("5|10|1|4|8|15", fusion.LogicRaw, "Fusion Torch");
        SeqEq([5, 10, 1, 4, 8, 15], fusion.SkillReferences.Select(s => s.SkillId), "Fusion Torch skills");
        Assert.Empty(fusion.PercentReferences);

        var bio = Resolver.Value.Resolve(1086);
        // The '!' negation is preserved verbatim in LogicRaw and the %1 reference is kept as a percent.
        Eq("(1|3|4|11)!%1", bio.LogicRaw, "Bio Orbitor-child-LT");
        SeqEq([1, 3, 4, 11], bio.SkillReferences.Select(s => s.SkillId), "Bio Orbitor-child-LT skills");
        SeqEq([1], bio.PercentReferences, "Bio Orbitor-child-LT percents");
    }

    [RequiresOriginalAssetsFact]
    public void EmptyLogicRowsHaveEmptySkillAndPercentReferences()
    {
        foreach (var id in new[] { 47, 48, 1078, 1083 })
        {
            var r = Resolver.Value.Resolve(id);
            Eq("", r.LogicRaw, $"id {id}");
            Assert.IsType<SkillLogicEmpty>(r.Logic);
            Assert.Empty(r.SkillReferences);
            Assert.Empty(r.PercentReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void MixedValuesAcrossTheSixRowsAreNotConflated()
    {
        var resolved = Pins.Select(p => Resolver.Value.Resolve(p.Id)).ToArray();
        // Only Fusion Torch is priced; only the type-7 rows carry mass; only rows 175/176 carry logic.
        SeqEq([1085], resolved.Where(r => r.Buy.Value != 0 || r.Sell.Value != 0).Select(r => r.Id), "priced rows");
        SeqEq([47, 48], resolved.Where(r => r.Mass.Value != 0).Select(r => r.Id), "massive rows");
        SeqEq([1085, 1086], resolved.Where(r => r.LogicRaw.Length != 0).Select(r => r.Id), "logic rows");
        SeqEq([7, 7, 6, 6, 6, 6], resolved.Select(r => r.RecordType), "record types");
        SeqEq([94, 94, 227, 227, 227, 227], resolved.Select(r => r.FieldCount), "field counts");
        Eq(6, resolved.Select(r => r.Name).Distinct().Count(), "distinct names");
        Eq(4, resolved.Select(r => r.Category).Distinct().Count(), "distinct categories");
    }

    [RequiresOriginalAssetsFact]
    public void PinIdsAndRowsAreUniqueAndEachIdOccursOnceInTheCatalog()
    {
        Eq(6, Pins.Select(p => p.Id).Distinct().Count(), "distinct pin ids");
        Eq(6, Pins.Select(p => p.Row).Distinct().Count(), "distinct pin rows");
        foreach (var p in Pins)
            Assert.Single(Catalog.Value.Items, i => i.Id == p.Id);
    }

    [RequiresOriginalAssetsFact]
    public void UnknownAndNegativeIdsAreRejected()
    {
        var countBefore = Catalog.Value.Items.Count;
        var idsBefore = Catalog.Value.Items.Select(i => i.Id).ToArray();
        Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(999999));
        Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(0));
        Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(-1));
        Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(-999));
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(999999));
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(0));
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(-1));
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(-999));
        Eq(countBefore, Catalog.Value.Items.Count, "catalog count unchanged after rejected ids");
        SeqEq(idsBefore, Catalog.Value.Items.Select(i => i.Id), "catalog id sequence unchanged after rejected ids");
    }

    [RequiresOriginalAssetsFact]
    public void MixedValidThenInvalidThenValidResolveKeepsValidPin()
    {
        var pin = Pins.Single(p => p.Id == 1085);
        var first = Resolver.Value.Resolve(1085);
        AssertPinMatches(pin, first);
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(999999));
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(0));
        var third = Resolver.Value.Resolve(1085);
        AssertSamePin(first, third);
        AssertPinMatches(pin, third);
    }

    [RequiresOriginalAssetsFact]
    public void ReloadResolvesIdenticalPinsForAllSixRows()
    {
        var firstLoad = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        var secondLoad = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        foreach (var p in Pins)
        {
            var first = firstLoad.Resolve(p.Id);
            var second = secondLoad.Resolve(p.Id);
            AssertSamePin(first, second);
            AssertPinMatches(p, first);
            AssertPinMatches(p, second);
        }
    }

    [Fact]
    public void PinMethodsAreGatedSoMissingAssetsSkipNotPass()
    {
        var methods = typeof(OriginalRtF239F244PinTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.ReturnType == typeof(void) && m.GetParameters().Length == 0)
            .ToArray();
        Assert.NotEmpty(methods);
        var gate = Assert.Single(methods, m => m.Name == nameof(PinMethodsAreGatedSoMissingAssetsSkipNotPass));
        Assert.True(gate.GetCustomAttributes(typeof(FactAttribute), inherit: false).Any(), "gating self-check must be a plain [Fact]");
        Assert.False(gate.GetCustomAttributes(typeof(RequiresOriginalAssetsFactAttribute), inherit: false).Any(), "gating self-check must be ungated");
        var others = methods.Where(m => m != gate).ToArray();
        Assert.NotEmpty(others);
        foreach (var m in others)
        {
            Assert.True(m.GetCustomAttributes(typeof(RequiresOriginalAssetsFactAttribute), inherit: false).Any(),
                $"{m.Name} must carry [RequiresOriginalAssetsFact] so missing assets skip, never pass");
        }
    }

    [RequiresOriginalAssetsFact]
    public void FieldAccessPastTheEndOfAShortRowIsRejected()
    {
        // Boundary: row 171 has 94 fields (indexes 0-93); f[94] does not exist.
        var record = Catalog.Value.ById(47).Record;
        Eq(94, record.FieldCount, "GunSat field count");
        Assert.Throws<OriginalDataFormatException>(() => record.Field(94));
        Assert.Throws<OriginalDataFormatException>(() => record.Int(94));
        // f[93] itself is the last valid field.
        Eq(410, record.Int(93).Value, "GunSat f[93]");
    }

    [RequiresOriginalAssetsFact]
    public void FieldAccessPastTheEndOfALongRowIsRejected()
    {
        // Boundary: row 175 has 227 fields (indexes 0-226); f[227] does not exist.
        var record = Catalog.Value.ById(1085).Record;
        Eq(227, record.FieldCount, "Fusion Torch field count");
        Eq(226, record.Fields[^1].Index, "Fusion Torch last field index");
        Assert.Throws<OriginalDataFormatException>(() => record.Field(227));
        Assert.Throws<OriginalDataFormatException>(() => record.Int(227));
        Assert.Throws<OriginalDataFormatException>(() => record.Field(-1));
        // f[93] itself is a valid field on the long row.
        Eq(10000, record.Int(93).Value, "Fusion Torch f[93]");
    }

    [RequiresOriginalAssetsFact]
    public void ResolvingTheSameIdRepeatedlyReturnsTheSameValues()
    {
        var first = Resolver.Value.Resolve(1086);
        var second = Resolver.Value.Resolve(1086);
        Eq((1086, 176, "(1|3|4|11)!%1", 0, 0, 0),
            (first.Id, first.RowNumber, first.LogicRaw, first.Mass.Value, first.Buy.Value, first.Sell.Value), "first resolve");
        Eq((1086, 176, "(1|3|4|11)!%1", 0, 0, 0),
            (second.Id, second.RowNumber, second.LogicRaw, second.Mass.Value, second.Buy.Value, second.Sell.Value), "second resolve");
        SeqEq(first.SkillReferences.Select(s => s.SkillId).ToArray(), second.SkillReferences.Select(s => s.SkillId), "repeated skills");
        SeqEq(first.PercentReferences.ToArray(), second.PercentReferences, "repeated percents");
        Eq(first.FieldCount, second.FieldCount, "repeated field count");
    }
}
