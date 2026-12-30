using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracle for RT-F100 "Super Maneuver Thrusters" (ITM/Rogue_mp.itm row 25, id 8, type 13, category Thruster Mods), resolved with the reusable
/// RT-F076 <see cref="OriginalItemReferenceResolver"/> (not modified). Values are pinned from the card's checked catalog row
/// (docs/original-research/FEATURE_CATALOG.md RT-F100). Data/reference clause only: nothing here applies the rotation effect,
/// shop or native behaviour. Field names from the InfantryOnline emulator parser are upstream-parser names, not original-executable
/// evidence. The BLO archives are not read. Asset tests are Skipped without assets.
/// </summary>
public sealed class OriginalSuperManeuverThrustersTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static readonly Lazy<OriginalItemCatalog> Items = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Item => Resolver.Value.Resolve(8);

    [RequiresOriginalAssetsFact]
    public void FullVersionedRecordAndRawPricing()
    {
        var m = Item;
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(25, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(13, m.RecordType);
        Assert.Equal(137, m.FieldCount);
        Assert.Equal(137, m.Fields.Count);
        Assert.Equal(8, m.Id);
        Assert.Equal("Super Maneuver Thrusters", m.Name);
        Assert.Equal("Thruster Mods", m.Category);
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, 10000), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, 7500), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.False(m.Sell.IsNegativeSentinel);
    }

    [RequiresOriginalAssetsFact]
    public void SkillLogicResolvesToSixHullsAndNoPercentReference()
    {
        var m = Item;
        Assert.Equal("2|8|5|6|4|11", m.LogicRaw);
        Assert.Equal([2, 8, 5, 6, 4, 11], m.SkillReferences.Select(r => r.SkillId));
        Assert.Equal(["Asp", "Hornet", "Rak'Kir", "Rip'Pir", "Mastakith", "Tarthist"], m.SkillReferences.Select(r => r.Hull!.Name));
        Assert.Empty(m.PercentReferences);
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void HeldCategory13IsAnUnprovenCandidateWithCfgRow13()
    {
        var m = Item;
        var h = m.HeldCategory!;
        Assert.Equal((20, 13), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        Assert.Equal((13, 1, -1), (h.Limit!.CategoryId, h.Limit.Limit, h.Limit.ExtendedLimit));
        Assert.Equal(2991, h.Limit.LimitLine);
        var u = Assert.Single(m.Unresolved, x => x.Kind == "HeldCategoryMapping");
        Assert.Equal(20, u.FieldIndex);
        Assert.Contains("not established", u.Reason);
    }

    [RequiresOriginalAssetsFact]
    public void BothAssetPairsAreNoneAndNoBloMemberIsNamed()
    {
        var m = Item;
        (int first, string archive, string member, string ints)[] expected =
        [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (48, "None", "None", "0, 0, 0, 0, 0, 0"),
        ];
        Assert.Equal(expected, m.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))));
        Assert.All(m.AssetPairs, a => Assert.True(a.IsNone));
        Assert.Empty(m.OtherTextFields);
        Assert.DoesNotContain(m.Unresolved, x => x.Kind == "BloMember");
    }

    [RequiresOriginalAssetsFact]
    public void VehicleRotateField45Is100PerMille()
    {
        var utility = OriginalUtilityItem.All(Items.Value).Single(u => u.Item.Name == "Super Maneuver Thrusters");
        Assert.Equal((45, 100), (utility.VehicleRotate.FieldIndex, utility.VehicleRotate.Value));
    }

    [RequiresOriginalAssetsFact]
    public void FieldCoverageIsHonest()
    {
        var m = Item;
        Assert.Empty(m.VehicleReferences);
        Assert.Equal(137, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
    }
}
