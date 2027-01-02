using RogueTrader.OriginalData;
using Xunit;

namespace RogueTrader.UnitTests;

public sealed class Blind318By507f75ee2
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static void AssertInt(OriginalInt actual, int index, int value)
    {
        Assert.Equal(index, actual.FieldIndex);
        Assert.Equal(value, actual.Value);
        Assert.Equal(value < 0, actual.IsNegativeSentinel);
    }

    private static void AssertField(OriginalItemReferences r, int index, string expected)
    {
        Assert.Equal(index, r.Fields[index].Index);
        Assert.Equal(expected, r.Fields[index].Value);
    }

    private static void AssertCommonIdentity(OriginalItemReferences r, int row, int type, int fieldCount, int id, string name, string category, string description, int mass, int buy, int sell, bool sellIsNegativeSentinel)
    {
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(row, r.RowNumber);
        Assert.Equal("v57", r.VersionToken);
        Assert.Equal(type, r.RecordType);
        Assert.Equal(fieldCount, r.FieldCount);
        Assert.Equal(fieldCount, r.Fields.Count);
        Assert.Equal(id, r.Id);
        Assert.Equal(name, r.Name);
        Assert.Equal(category, r.Category);
        Assert.Equal(description, r.Description);
        AssertInt(r.Mass, 7, mass);
        AssertInt(r.Buy, 8, buy);
        AssertInt(r.Sell, 15, sell);
        Assert.Equal(sellIsNegativeSentinel, r.Sell.IsNegativeSentinel);
        Assert.Null(r.ExchangeLogicCopy);
        Assert.Null(r.ExchangeTargetSkill);
        Assert.Null(r.ExchangeTargetHull);
        Assert.DoesNotContain(r.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Equal(fieldCount, r.NamedFields.Count + r.UnnamedFieldIndices.Count);
    }

    private static void AssertAssetPairs(OriginalItemReferences r, params (int First, string Archive, string Member, int[] Trailing)[] expected)
    {
        Assert.Equal(expected.Length, r.AssetPairs.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            var pair = r.AssetPairs[i];
            Assert.Equal(expected[i].First, pair.FirstFieldIndex);
            Assert.Equal(expected[i].Archive, pair.Archive);
            Assert.Equal(expected[i].Member, pair.Member);
            Assert.Equal(expected[i].Trailing.Length, pair.TrailingInts.Count);
            for (var k = 0; k < expected[i].Trailing.Length; k++)
            {
                Assert.Equal(expected[i].First + 2 + k, pair.TrailingInts[k].FieldIndex);
                Assert.Equal(expected[i].Trailing[k], pair.TrailingInts[k].Value);
            }
        }
    }

    private static void AssertBloUnresolved(OriginalItemReferences r, (int FieldIndex, string Raw)[] expected, int totalUnresolved)
    {
        var blo = r.Unresolved.Where(u => u.Kind == "BloMember").ToList();
        Assert.Equal(expected.Length, blo.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].FieldIndex, blo[i].FieldIndex);
            Assert.Equal(expected[i].Raw, blo[i].Raw);
        }
        Assert.Equal(totalUnresolved, r.Unresolved.Count);
    }

    [RequiresOriginalAssetsFact]
    public void MeteorAssetPairs()
    {
        var r = Resolve(1007);
        AssertAssetPairs(r,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
            (183, "creffects", "Meteor", new[] { 0, 0, 0, 0, 0, 85 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "creffects", "MeteorTrail", new[] { 0, 0, 0, -5, -5, 50 }),
            (207, "ExplosionEffects", "bombhit3_", new[] { 0, 0, 0, -5, -5, 80 }),
            (215, "None", "None", new[] { 4, 0 }),
            (219, "WeaponSounds", "Explode1", new[] { 3, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        AssertBloUnresolved(r, new[]
        {
            (184, "creffects,Meteor"),
            (200, "creffects,MeteorTrail"),
            (208, "ExplosionEffects,bombhit3_"),
            (220, "WeaponSounds,Explode1"),
        }, 5);
    }

    [RequiresOriginalAssetsFact]
    public void BaseStationCannonRow73CommonIdentity()
    {
        var r = Resolve(3002);
        AssertCommonIdentity(r, 73, 8, 109, 3002, "BaseStationCannon", "SpecialEffects", "", 0, 0, -1, true);
        AssertField(r, 13, "0");
        AssertField(r, 17, "44800");
        AssertField(r, 18, "1");
        AssertField(r, 20, "0");
        Assert.NotNull(r.HeldCategory);
        AssertInt(r.HeldCategory!.CategoryConstant, 20, 0);
        Assert.Null(r.HeldCategory.Limit);
        var held = r.Unresolved.Where(u => u.Kind == "HeldCategoryMapping").ToList();
        Assert.Single(held);
        Assert.Equal(20, held[0].FieldIndex);
        Assert.Contains("no CFG [HeldCategory] row has id 0", held[0].Reason);
    }

    [RequiresOriginalAssetsFact]
    public void BaseStationCannonLogicAndMultiItemEntries()
    {
        var r = Resolve(3002);
        Assert.Equal("", r.LogicRaw);
        Assert.Empty(r.SkillReferences);
        Assert.Empty(r.PercentReferences);
        Assert.Equal(2, r.MultiItemEntries.Count);
        var first = r.MultiItemEntries[0];
        Assert.Equal(new[] { 1038, 10, 15, 0, 0, 0 }, first.RawFields);
        Assert.Equal(1038, first.ItemId);
        Assert.NotNull(first.Item);
        Assert.Equal(1038, first.Item!.Id);
        Assert.Equal(10, first.DeltaX);
        Assert.Equal(15, first.DeltaY);
        Assert.Equal(0, first.DeltaZ);
        Assert.Equal(0, first.DeltaAngle);
        Assert.Equal(0, first.MultiLinkMode);
        var second = r.MultiItemEntries[1];
        Assert.Equal(new[] { 1038, -10, 15, 0, 0, 0 }, second.RawFields);
        Assert.Equal(1038, second.ItemId);
        Assert.NotNull(second.Item);
        Assert.Equal(1038, second.Item!.Id);
        Assert.Equal(-10, second.DeltaX);
        Assert.Equal(15, second.DeltaY);
        Assert.Null(r.AmmoItemRaw);
        Assert.Null(r.ExplodeItemRaw);
        Assert.Null(r.EventString);
        Assert.Null(r.Chain);
    }

    [RequiresOriginalAssetsFact]
    public void BaseStationCannonAssetPairsAndFieldBounds()
    {
        var r = Resolve(3002);
        Assert.Equal(109, r.Fields.Count);
        AssertAssetPairs(r,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (93, "None", "None", new[] { 0, 0, 1038, 10, 15, 0 }));
        Assert.Equal(100, r.AssetPairs[^1].LastFieldIndex);
        Assert.DoesNotContain(r.Unresolved, u => u.Kind == "BloMember");
        Assert.Single(r.Unresolved);
        AssertField(r, 93, "None");
        AssertField(r, 94, "None");
        AssertField(r, 95, "0");
        AssertField(r, 96, "0");
        var tail = new[] { 1038, 10, 15, 0, 0, 0, 1038, -10, 15, 0, 0, 0 };
        for (var k = 0; k < tail.Length; k++)
            AssertField(r, 97 + k, tail[k].ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [RequiresOriginalAssetsFact]
    public void AllThreeHaveNoReverseReferences()
    {
        foreach (var id in new[] { 1006, 1007, 3002 })
        {
            var r = Resolve(id);
            Assert.Empty(r.ReverseReferences);
            Assert.Empty(r.VehicleReferences);
            Assert.DoesNotContain(r.ReverseReferences, x => x.Kind is "ItmAmmoItem" or "ItmExplodeItem" or "ItmMultiItemEntry" or "VehDropItem" or "EventItemName");
        }
    }

    [RequiresOriginalAssetsFact]
    public void AmmoOfReferenceAppearsOnAmmoRow2007()
    {
        var r = Resolve(2007);
        Assert.Equal(83, r.RowNumber);
        Assert.Equal(4, r.RecordType);
        Assert.Equal(31, r.FieldCount);
        Assert.Equal(2007, r.Id);
        Assert.Equal("Tachyon Rockets", r.Name);
        Assert.Single(r.ReverseReferences);
        var entry = r.ReverseReferences[0];
        Assert.Equal("ItmAmmoItem", entry.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", entry.SourceFile);
        Assert.Equal(67, entry.Row);
        Assert.Equal(31, entry.FieldIndex);
        Assert.Equal(1006, entry.RecordId);
        Assert.Equal("Tachyon Rocket Launcher", entry.RecordName);
    }

    [RequiresOriginalAssetsFact]
    public void ResolveUnknownIdThrows()
    {
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(999999));
    }
}
