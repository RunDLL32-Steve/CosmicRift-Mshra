using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Raw pins for RT-F245–RT-F250: ITM/Rogue_mp.itm rows 177–182 (Bio Orbitor 3019, its child 1087,
/// Micro Repair Dock 49, MoldSporeBeam 1088, Hornet 32 and Asp 50), resolved with the existing
/// <see cref="OriginalItemReferenceResolver"/> (not modified). Every value is raw and unscaled from the
/// pinned file; no store, fitting, firing, deployment, hull-exchange or damage behaviour is asserted
/// or implemented here. Pre-existing runtime coverage (3019/1086/1087, 1088, 32 and 50) is not
/// duplicated. Asset tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalRtF245F250PinTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static int F(OriginalItemReferences m, int index) =>
        int.Parse(m.Fields[index].Value, CultureInfo.InvariantCulture);

    private static void AssertRawHead(OriginalItemReferences m, int row, int type, int id, string name,
        string category, string logic, int mass, int buy, int sell)
    {
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(row, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(type, m.RecordType);
        Assert.Equal(type.ToString(CultureInfo.InvariantCulture), m.Fields[0].Value);
        Assert.Equal(0, m.Fields[0].Index);
        Assert.Equal(id, m.Id);
        Assert.Equal(id.ToString(CultureInfo.InvariantCulture), m.Fields[2].Value);
        Assert.Equal(2, m.Fields[2].Index);
        Assert.Equal(name, m.Name);
        Assert.Equal(name, m.Fields[3].Value);
        Assert.Equal(3, m.Fields[3].Index);
        Assert.Equal(category, m.Category);
        Assert.Equal(category, m.Fields[4].Value);
        Assert.Equal(4, m.Fields[4].Index);
        Assert.Equal(logic, m.LogicRaw);
        Assert.Equal(logic, m.Fields[5].Value);
        Assert.Equal(5, m.Fields[5].Index);
        Assert.Equal((7, mass), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal(mass.ToString(CultureInfo.InvariantCulture), m.Fields[7].Value);
        Assert.Equal((8, buy), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal(buy.ToString(CultureInfo.InvariantCulture), m.Fields[8].Value);
        Assert.Equal((15, sell), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.Equal(sell.ToString(CultureInfo.InvariantCulture), m.Fields[15].Value);
        Assert.False(m.Sell.IsNegativeSentinel);
    }

    [RequiresOriginalAssetsFact]
    public void AllSixRowsAreV57WithRawHeadFields()
    {
        (int Row, int Type, int Id, string Name, string Category, string Logic, int Mass, int Buy, int Sell)[] pinned =
        [
            (177, 8, 3019, "Bio Orbitor", "Defensive Weapons", "(1|4|3|11)&!%1", 0, 5000, 3500),
            (178, 6, 1087, "Bio Orbitor-child-RT", "ChildProjectiles", "(1|3|4|11)!%1", 0, 0, 0),
            (179, 7, 49, "Micro Repair Dock", "Equipment", "", 2000000, 0, 0),
            (180, 6, 1088, "MoldSporeBeam", "SpecialEffects", "", 0, 0, 0),
            (181, 16, 32, "Hornet", "Ship Hulls-Terran", "2|15|16", 0, 15000, 0),
            (182, 16, 50, "Asp", "Ship Hulls-Terran", "8|15|16", 0, 15000, 0),
        ];
        Assert.Equal(6, pinned.Length);
        foreach (var r in pinned)
        {
            var m = Of(r.Id);
            AssertRawHead(m, r.Row, r.Type, r.Id, r.Name, r.Category, r.Logic, r.Mass, r.Buy, r.Sell);
            Assert.Equal(r.Row, m.RowNumber);
        }
    }

    [RequiresOriginalAssetsFact]
    public void BioOrbitorRow177Has109FieldsAndNoProjectileChain()
    {
        var m = Of(3019);
        AssertRawHead(m, 177, 8, 3019, "Bio Orbitor", "Defensive Weapons", "(1|4|3|11)&!%1", 0, 5000, 3500);
        Assert.Equal(109, m.FieldCount);
        Assert.Equal(109, m.Fields.Count);
        Assert.Null(m.Chain);
        Assert.Null(m.AmmoItemRaw);
        Assert.Null(m.ExplodeItemRaw);
        Assert.Null(m.EventString);
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
        Assert.Empty(m.VehicleReferences);
        Assert.Equal(109, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
    }

    [RequiresOriginalAssetsFact]
    public void BioOrbitorMultiItemEntriesResolveBothChildrenAtStrideSix()
    {
        var m = Of(3019);
        int[][] expected =
        [
            [1086, -20, 0, 0, 0, 0],
            [1087, 20, 0, 0, 0, 0],
        ];
        Assert.Equal(2, m.MultiItemEntries.Count);
        Assert.Equal(expected.Select(e => e.ToArray()), m.MultiItemEntries.Select(e => e.RawFields.ToArray()));
        Assert.Equal([1086, 1087], m.MultiItemEntries.Select(e => e.ItemId));
        Assert.All(m.MultiItemEntries, e => Assert.NotNull(e.Item));
        Assert.Equal([1086, 1087], m.MultiItemEntries.Select(e => e.Item!.Id));
        Assert.Equal([-20, 20], m.MultiItemEntries.Select(e => e.DeltaX));
        Assert.All(m.MultiItemEntries, e =>
        {
            Assert.Equal(0, e.DeltaY);
            Assert.Equal(0, e.DeltaZ);
            Assert.Equal(0, e.DeltaAngle);
            Assert.Equal(0, e.MultiLinkMode);
            Assert.Equal(0, e.RawOffset);
        });
        for (var k = 0; k < expected.Length; k++)
            for (var t = 0; t < 6; t++)
                Assert.Equal(expected[k][t].ToString(CultureInfo.InvariantCulture), m.Fields[97 + 6 * k + t].Value);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind == "MultiItemEntry");
    }

    [RequiresOriginalAssetsFact]
    public void BioOrbitorRow177SkillReferencesAre1_4_3_11WithPercent1()
    {
        var m = Of(3019);
        Assert.Equal("(1|4|3|11)&!%1", m.LogicRaw);
        Assert.NotNull(m.Logic);
        Assert.Equal([1, 4, 3, 11], m.SkillReferences.Select(s => s.SkillId));
        Assert.All(m.SkillReferences, s => Assert.NotNull(s.Hull));
        Assert.Equal(["Skithist", "Mastakith", "Kragath", "Tarthist"],
            m.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Equal([1], m.PercentReferences);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void BioOrbitorChildRow178Has227Fields()
    {
        var m = Of(1087);
        AssertRawHead(m, 178, 6, 1087, "Bio Orbitor-child-RT", "ChildProjectiles", "(1|3|4|11)!%1", 0, 0, 0);
        Assert.Equal(227, m.FieldCount);
        Assert.Equal(227, m.Fields.Count);
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
        Assert.Empty(m.MultiItemEntries);
        Assert.Equal(227, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
    }

    [RequiresOriginalAssetsFact]
    public void BioOrbitorChildRow178SkillReferencesAre1_3_4_11WithPercent1()
    {
        var m = Of(1087);
        Assert.Equal("(1|3|4|11)!%1", m.LogicRaw);
        Assert.NotNull(m.Logic);
        Assert.Equal([1, 3, 4, 11], m.SkillReferences.Select(s => s.SkillId));
        Assert.All(m.SkillReferences, s => Assert.NotNull(s.Hull));
        Assert.Equal(["Skithist", "Kragath", "Mastakith", "Tarthist"],
            m.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Equal([1], m.PercentReferences);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void MicroRepairDockRow179Has94FieldsAndRawFields31And93()
    {
        var m = Of(49);
        AssertRawHead(m, 179, 7, 49, "Micro Repair Dock", "Equipment", "", 2000000, 0, 0);
        Assert.Equal(94, m.FieldCount);
        Assert.Equal(94, m.Fields.Count);
        Assert.Equal(31, m.Fields[31].Index);
        Assert.Equal(49, F(m, 31));
        Assert.Equal("49", m.Fields[31].Value);
        Assert.Equal(93, m.Fields[93].Index);
        Assert.Equal(408, F(m, 93));
        Assert.Equal("408", m.Fields[93].Value);
        // f[93]=408 is only a numeric value; the resolver names no VEH reference for this row.
        Assert.Empty(m.VehicleReferences);
        Assert.Empty(m.MultiItemEntries);
        Assert.Null(m.Chain);
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
        Assert.Equal(94, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
    }

    [RequiresOriginalAssetsFact]
    public void MicroRepairDockRow179HasNoSkillOrPercentReferences()
    {
        var m = Of(49);
        Assert.IsType<SkillLogicEmpty>(m.Logic);
        Assert.Equal("", m.LogicRaw);
        Assert.Empty(m.SkillReferences);
        Assert.Empty(m.PercentReferences);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void MoldSporeBeamRow180Has227Fields()
    {
        var m = Of(1088);
        AssertRawHead(m, 180, 6, 1088, "MoldSporeBeam", "SpecialEffects", "", 0, 0, 0);
        Assert.Equal(227, m.FieldCount);
        Assert.Equal(227, m.Fields.Count);
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
        Assert.Empty(m.MultiItemEntries);
        Assert.Equal(227, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
    }

    [RequiresOriginalAssetsFact]
    public void MoldSporeBeamRow180HasNoSkillOrPercentReferences()
    {
        var m = Of(1088);
        Assert.IsType<SkillLogicEmpty>(m.Logic);
        Assert.Equal("", m.LogicRaw);
        Assert.Empty(m.SkillReferences);
        Assert.Empty(m.PercentReferences);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void HornetRow181Has63FieldsAndHullExchangeTargetsItself()
    {
        var m = Of(32);
        AssertRawHead(m, 181, 16, 32, "Hornet", "Ship Hulls-Terran", "2|15|16", 0, 15000, 0);
        Assert.Equal(63, m.FieldCount);
        Assert.Equal(63, m.Fields.Count);
        Assert.Equal("2|15|16", m.Fields[31].Value);
        Assert.Equal("2|15|16", m.ExchangeLogicCopy);
        Assert.Equal((32, 8), (m.ExchangeTargetSkill!.Value.FieldIndex, m.ExchangeTargetSkill.Value.Value));
        Assert.Equal(8, F(m, 32));
        Assert.Equal("Hornet", m.ExchangeTargetHull!.Name);
        Assert.Equal(8, m.ExchangeTargetHull.SkillId);
        Assert.Equal(2000, m.ExchangeTargetHull.VehicleId);
        Assert.Equal(m.Name, m.ExchangeTargetHull.Name);
        Assert.Empty(m.MultiItemEntries);
        Assert.Equal(63, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind == "ExchangeTargetSkill");
    }

    [RequiresOriginalAssetsFact]
    public void AspRow182Has63FieldsAndHullExchangeTargetsItself()
    {
        var m = Of(50);
        AssertRawHead(m, 182, 16, 50, "Asp", "Ship Hulls-Terran", "8|15|16", 0, 15000, 0);
        Assert.Equal(63, m.FieldCount);
        Assert.Equal(63, m.Fields.Count);
        Assert.Equal("8|15|16", m.Fields[31].Value);
        Assert.Equal("8|15|16", m.ExchangeLogicCopy);
        Assert.Equal((32, 2), (m.ExchangeTargetSkill!.Value.FieldIndex, m.ExchangeTargetSkill.Value.Value));
        Assert.Equal(2, F(m, 32));
        Assert.Equal("Asp", m.ExchangeTargetHull!.Name);
        Assert.Equal(2, m.ExchangeTargetHull.SkillId);
        Assert.Equal(2002, m.ExchangeTargetHull.VehicleId);
        Assert.Equal(m.Name, m.ExchangeTargetHull.Name);
        Assert.Empty(m.MultiItemEntries);
        Assert.Equal(63, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind == "ExchangeTargetSkill");
    }

    [RequiresOriginalAssetsFact]
    public void ResolvingInMixedOrderReturnsEachRowsOwnValues()
    {
        // Deliberately not file order and not id order.
        var asp = Of(50);
        var orbitor = Of(3019);
        var spore = Of(1088);
        var dock = Of(49);
        var child = Of(1087);
        var hornet = Of(32);
        Assert.Equal((182, 50, "Asp"), (asp.RowNumber, asp.Id, asp.Name));
        Assert.Equal((177, 3019, "Bio Orbitor"), (orbitor.RowNumber, orbitor.Id, orbitor.Name));
        Assert.Equal((180, 1088, "MoldSporeBeam"), (spore.RowNumber, spore.Id, spore.Name));
        Assert.Equal((179, 49, "Micro Repair Dock"), (dock.RowNumber, dock.Id, dock.Name));
        Assert.Equal((178, 1087, "Bio Orbitor-child-RT"), (child.RowNumber, child.Id, child.Name));
        Assert.Equal((181, 32, "Hornet"), (hornet.RowNumber, hornet.Id, hornet.Name));
    }

    [RequiresOriginalAssetsFact]
    public void DuplicateResolutionsReturnEqualPinnedValues()
    {
        var first = Of(3019);
        var second = Of(3019);
        Assert.NotSame(first, second);
        Assert.Equal((177, 3019, "Bio Orbitor", 5000, 3500), (first.RowNumber, first.Id, first.Name, first.Buy.Value, first.Sell.Value));
        Assert.Equal((177, 3019, "Bio Orbitor", 5000, 3500), (second.RowNumber, second.Id, second.Name, second.Buy.Value, second.Sell.Value));
        Assert.Equal(first.MultiItemEntries.Select(e => e.RawFields.ToArray()), second.MultiItemEntries.Select(e => e.RawFields.ToArray()));
        Assert.Equal([1, 4, 3, 11], second.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Skithist", "Mastakith", "Kragath", "Tarthist"],
            second.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Equal([1], second.PercentReferences);

        var hornetFirst = Of(32);
        var hornetSecond = Of(32);
        Assert.Equal("Hornet", hornetFirst.ExchangeTargetHull!.Name);
        Assert.Equal("Hornet", hornetSecond.ExchangeTargetHull!.Name);
        Assert.Equal(2000, hornetFirst.ExchangeTargetHull.VehicleId);
        Assert.Equal(2000, hornetSecond.ExchangeTargetHull.VehicleId);
        Assert.Equal(8, hornetSecond.ExchangeTargetSkill!.Value.Value);
    }

    [RequiresOriginalAssetsFact]
    public void InvalidIdsThrowAndLeavePriorValidResultUnchanged()
    {
        var prior = Of(32);
        var snapshot = (prior.RowNumber, prior.Id, prior.Name, prior.Category, prior.LogicRaw,
            prior.Mass.Value, prior.Buy.Value, prior.Sell.Value, prior.ExchangeLogicCopy,
            prior.ExchangeTargetSkill!.Value.Value, prior.ExchangeTargetHull!.Name, prior.ExchangeTargetHull.SkillId,
            prior.ExchangeTargetHull.VehicleId);

        Assert.Throws<KeyNotFoundException>(() => Of(0));
        Assert.Throws<KeyNotFoundException>(() => Of(-1));
        Assert.Throws<KeyNotFoundException>(() => Of(999999));

        Assert.Equal(snapshot, (prior.RowNumber, prior.Id, prior.Name, prior.Category, prior.LogicRaw,
            prior.Mass.Value, prior.Buy.Value, prior.Sell.Value, prior.ExchangeLogicCopy,
            prior.ExchangeTargetSkill!.Value.Value, prior.ExchangeTargetHull!.Name, prior.ExchangeTargetHull.SkillId,
            prior.ExchangeTargetHull.VehicleId));
        Assert.Equal(63, prior.FieldCount);
        Assert.Equal("2|15|16", prior.Fields[31].Value);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolutionsAreStableWhenInterleavedWithOtherRows()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var hornet = Of(32);
            _ = Of(50);
            _ = Of(3019);
            var asp = Of(50);
            Assert.Equal((181, 32, "Hornet", "2|15|16", 8, "Hornet", 2000),
                (hornet.RowNumber, hornet.Id, hornet.Name, hornet.ExchangeLogicCopy,
                    hornet.ExchangeTargetSkill!.Value.Value, hornet.ExchangeTargetHull!.Name,
                    hornet.ExchangeTargetHull.VehicleId));
            Assert.Equal((182, 50, "Asp", "8|15|16", 2, "Asp", 2002),
                (asp.RowNumber, asp.Id, asp.Name, asp.ExchangeLogicCopy,
                    asp.ExchangeTargetSkill!.Value.Value, asp.ExchangeTargetHull!.Name,
                    asp.ExchangeTargetHull.VehicleId));
        }
    }
}
