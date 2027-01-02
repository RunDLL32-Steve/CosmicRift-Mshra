using RogueTrader.OriginalData;
using Xunit;

namespace RogueTrader.UnitTests;

public sealed class Blind318By507f75ee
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

    private static void AssertSkills(OriginalItemReferences r, params (int SkillId, string HullName)[] expected)
    {
        Assert.Equal(expected.Length, r.SkillReferences.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].SkillId, r.SkillReferences[i].SkillId);
            Assert.NotNull(r.SkillReferences[i].Hull);
            Assert.Equal(expected[i].SkillId, r.SkillReferences[i].Hull!.SkillId);
            Assert.Equal(expected[i].HullName, r.SkillReferences[i].Hull!.Name);
        }
    }

    private static void AssertHeldWithLimit(OriginalItemReferences r, int constant, int categoryId, int limit, int extendedLimit, int limitLine)
    {
        Assert.NotNull(r.HeldCategory);
        AssertInt(r.HeldCategory!.CategoryConstant, 20, constant);
        Assert.NotNull(r.HeldCategory.Limit);
        Assert.Equal(categoryId, r.HeldCategory.Limit!.CategoryId);
        Assert.Equal(limit, r.HeldCategory.Limit.Limit);
        Assert.Equal(extendedLimit, r.HeldCategory.Limit.ExtendedLimit);
        Assert.Equal(limitLine, r.HeldCategory.Limit.LimitLine);
        var held = r.Unresolved.Where(u => u.Kind == "HeldCategoryMapping").ToList();
        Assert.Single(held);
        Assert.Equal(20, held[0].FieldIndex);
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
    public void TachyonRow67CommonIdentity()
    {
        var r = Resolve(1006);
        AssertCommonIdentity(r, 67, 6, 227, 1006, "Tachyon Rocket Launcher", "Rocket/Missile Systems",
            "Launch System firing a heavy rocket loaded with a Tachyon Warhead.", 0, 7000, 3000, false);
        AssertField(r, 13, "-1");
        AssertField(r, 17, "44800");
        AssertField(r, 18, "1");
        AssertField(r, 20, "9");
    }

    [RequiresOriginalAssetsFact]
    public void TachyonLogicAndHeldCategory()
    {
        var r = Resolve(1006);
        Assert.Equal("10|3|15|16", r.LogicRaw);
        AssertSkills(r, (10, "Zag'Gir"), (3, "Kragath"), (15, "Excelsior"), (16, "Ravager"));
        Assert.Empty(r.PercentReferences);
        AssertHeldWithLimit(r, 9, 9, 1, -1, 2983);
    }

    [RequiresOriginalAssetsFact]
    public void TachyonRawFieldsAndChain()
    {
        var r = Resolve(1006);
        Assert.NotNull(r.AmmoItemRaw);
        AssertInt(r.AmmoItemRaw!.Value, 31, 2007);
        Assert.NotNull(r.ExplodeItemRaw);
        AssertInt(r.ExplodeItemRaw!.Value, 142, 0);
        AssertField(r, 94, "-550");
        AssertField(r, 101, "3500");
        AssertField(r, 110, "-2000");
        AssertField(r, 147, "");
        Assert.NotNull(r.EventString);
        Assert.True(r.EventString!.IsEmpty);
        Assert.Empty(r.EventString.Tokens);
        Assert.NotNull(r.Chain);
        Assert.Equal(1006, r.Chain!.Launcher.Id);
        Assert.NotNull(r.Chain.Ammo);
        Assert.Equal(2007, r.Chain.Ammo!.Id);
        Assert.False(r.Chain.AmmoIsSelf);
        Assert.Empty(r.Chain.Children);
        Assert.Empty(r.Chain.ChildEntries);
        Assert.Empty(r.MultiItemEntries);
    }

    [RequiresOriginalAssetsFact]
    public void TachyonAssetPairs()
    {
        var r = Resolve(1006);
        AssertAssetPairs(r,
            (23, "None", "None", new[] { 0, 0, 85, 0, 0, 300 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
            (183, "terranweapons", "TerranMissileA", new[] { 0, 0, 25, 0, 0, 33 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "ExplosionEffects", "thrust2", new[] { 0, 0, 25, -5, -5, 75 }),
            (207, "ExplosionEffects", "bombHit1_", new[] { 0, 0, 25, 0, 0, 80 }),
            (215, "WeaponSounds", "missile2", new[] { 4, 0 }),
            (219, "WeaponSounds", "Explode1", new[] { 3, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        AssertBloUnresolved(r, new[]
        {
            (184, "terranweapons,TerranMissileA"),
            (200, "ExplosionEffects,thrust2"),
            (208, "ExplosionEffects,bombHit1_"),
            (216, "WeaponSounds,missile2"),
            (220, "WeaponSounds,Explode1"),
        }, 6);
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow72CommonIdentity()
    {
        var r = Resolve(1007);
        AssertCommonIdentity(r, 72, 6, 227, 1007, "Meteor", "Child Effects", "", 1000, 0, -1, true);
        AssertField(r, 13, "-1");
        AssertField(r, 17, "44800");
        AssertField(r, 18, "1");
        AssertField(r, 20, "6");
    }

    [RequiresOriginalAssetsFact]
    public void MeteorLogicAndHeldCategory()
    {
        var r = Resolve(1007);
        Assert.Equal("!%1", r.LogicRaw);
        Assert.Empty(r.SkillReferences);
        Assert.Equal(new[] { 1 }, r.PercentReferences);
        AssertHeldWithLimit(r, 6, 6, 1, -1, 2977);
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRawFieldsAndChain()
    {
        var r = Resolve(1007);
        Assert.NotNull(r.AmmoItemRaw);
        AssertInt(r.AmmoItemRaw!.Value, 31, 0);
        Assert.NotNull(r.ExplodeItemRaw);
        AssertInt(r.ExplodeItemRaw!.Value, 142, 0);
        AssertField(r, 94, "0");
        AssertField(r, 101, "4250");
        AssertField(r, 110, "2000");
        AssertField(r, 147, "");
        Assert.NotNull(r.EventString);
        Assert.True(r.EventString!.IsEmpty);
        Assert.NotNull(r.Chain);
        Assert.Equal(1007, r.Chain!.Launcher.Id);
        Assert.Null(r.Chain.Ammo);
        Assert.False(r.Chain.AmmoIsSelf);
        Assert.Empty(r.Chain.Children);
        Assert.Empty(r.Chain.ChildEntries);
        Assert.Empty(r.MultiItemEntries);
    }
}
