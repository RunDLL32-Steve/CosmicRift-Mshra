using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind331Byf00998e8
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static int IntAt(OriginalItemReferences r, int index) =>
        int.Parse(r.Fields[index].Value, CultureInfo.InvariantCulture);

    private static void AssertInt(OriginalItemReferences r, int index, int expected) =>
        Assert.Equal(expected, IntAt(r, index));

    private static void AssertRange(OriginalItemReferences r, int first, int last, int expected)
    {
        for (var i = first; i <= last; i++)
            Assert.Equal(expected, IntAt(r, i));
    }

    private static void AssertIdentity(
        OriginalItemReferences r, int row, int type, int fieldCount, int id, string name,
        string category, string description, int buy, int sell)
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
        Assert.Equal((7, 0), (r.Mass.FieldIndex, r.Mass.Value));
        Assert.Equal((8, buy), (r.Buy.FieldIndex, r.Buy.Value));
        Assert.Equal((15, sell), (r.Sell.FieldIndex, r.Sell.Value));
        Assert.False(r.Sell.IsNegativeSentinel);
        Assert.Equal("", r.LogicRaw);
        Assert.Equal(fieldCount, r.NamedFields.Count + r.UnnamedFieldIndices.Count);
    }

    private static void AssertHeldCategoryUnproven(OriginalItemReferences r)
    {
        var u = Assert.Single(r.Unresolved, x => x.Kind == "HeldCategoryMapping");
        Assert.Equal(20, u.FieldIndex);
        Assert.Contains("not established", u.Reason);
    }

    [RequiresOriginalAssetsFact]
    public void HelCannon1040IdentityRow99()
    {
        AssertIdentity(Of(1040), 99, 6, 227, 1040, "HEL Cannon", "Beam Weapons",
            "High Energy Laser beam weapon.", 3000, 2000);
        AssertHeldCategoryUnproven(Of(1040));
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeam1043IdentityRow100()
    {
        AssertIdentity(Of(1043), 100, 6, 227, 1043, "Particle Beam", "Beam Weapons",
            "High output particle beam.", 5000, 3500);
        AssertHeldCategoryUnproven(Of(1043));
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011IdentityRow101()
    {
        AssertIdentity(Of(3011), 101, 8, 157, 3011, "Shards", "ChildProjectiles", "", 0, 0);
        AssertHeldCategoryUnproven(Of(3011));
    }

    [RequiresOriginalAssetsFact]
    public void AllThreeSharedInvariants()
    {
        foreach (var id in new[] { 1040, 1043, 3011 })
        {
            var r = Of(id);
            Assert.Null(r.ExchangeLogicCopy);
            Assert.Null(r.ExchangeTargetSkill);
            Assert.Null(r.ExchangeTargetHull);
            Assert.DoesNotContain(r.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
            Assert.Empty(r.SkillReferences);
            Assert.Empty(r.PercentReferences);
            Assert.IsType<SkillLogicEmpty>(r.Logic);
            AssertHeldCategoryUnproven(r);
            AssertInt(r, 10, 0);
            AssertInt(r, 17, 44800);
            AssertInt(r, 18, 1);
            AssertInt(r, 19, 0);
            AssertInt(r, 21, 0);
            AssertInt(r, 22, 0);
        }
    }

    [RequiresOriginalAssetsFact]
    public void HelCannon1040HeldCategoryCandidate5()
    {
        var r = Of(1040);
        Assert.NotNull(r.HeldCategory);
        var h = r.HeldCategory!;
        Assert.Equal((20, 5), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        Assert.NotNull(h.Limit);
        var limit = h.Limit!;
        Assert.Equal(5, limit.CategoryId);
        Assert.Equal(1, limit.Limit);
        Assert.Equal(-1, limit.ExtendedLimit);
        Assert.Equal(2975, limit.LimitLine);
        Assert.Equal(2976, limit.ExtendedLimitLine);
        AssertHeldCategoryUnproven(r);
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeam1043HeldCategoryCandidate5()
    {
        var r = Of(1043);
        Assert.NotNull(r.HeldCategory);
        var h = r.HeldCategory!;
        Assert.Equal((20, 5), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        Assert.NotNull(h.Limit);
        var limit = h.Limit!;
        Assert.Equal(5, limit.CategoryId);
        Assert.Equal(1, limit.Limit);
        Assert.Equal(-1, limit.ExtendedLimit);
        Assert.Equal(2975, limit.LimitLine);
        Assert.Equal(2976, limit.ExtendedLimitLine);
        AssertHeldCategoryUnproven(r);
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011HeldCategoryHasNoCfgRow()
    {
        var r = Of(3011);
        Assert.NotNull(r.HeldCategory);
        var h = r.HeldCategory!;
        Assert.Equal((20, 0), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        Assert.Null(h.Limit);
        var u = Assert.Single(r.Unresolved, x => x.Kind == "HeldCategoryMapping");
        Assert.Equal(20, u.FieldIndex);
        Assert.Contains("no CFG [HeldCategory] row", u.Reason);
        Assert.Contains("not established", u.Reason);
    }

    [RequiresOriginalAssetsFact]
    public void HelCannon1040RawFields()
    {
        var r = Of(1040);
        AssertInt(r, 11, 1); AssertInt(r, 12, 1); AssertInt(r, 13, -1); AssertInt(r, 14, 0);
        AssertInt(r, 31, 0); AssertInt(r, 32, 0); AssertInt(r, 33, 0);
        AssertRange(r, 36, 51, 75000);
        AssertInt(r, 54, 35); AssertInt(r, 55, 25); AssertInt(r, 58, 0); AssertInt(r, 59, 0);
        AssertInt(r, 86, 1); AssertInt(r, 87, 1); AssertInt(r, 93, 10000); AssertInt(r, 94, -550);
        AssertInt(r, 101, 4000); AssertInt(r, 102, 0); AssertInt(r, 103, 1000); AssertInt(r, 104, 2);
        AssertInt(r, 105, 1000); AssertInt(r, 106, 1000); AssertInt(r, 107, 0); AssertInt(r, 108, 4);
        AssertInt(r, 109, 0); AssertInt(r, 110, 550); AssertRange(r, 111, 115, 0);
        AssertInt(r, 116, 2); AssertInt(r, 117, 0); AssertInt(r, 118, 0); AssertInt(r, 119, 1);
        AssertRange(r, 120, 124, 0);
        AssertInt(r, 125, 50); AssertRange(r, 126, 146, 0);
        Assert.Equal("", r.Fields[147].Value);
        Assert.True(r.Fields[147].WasQuoted);
        AssertRange(r, 148, 158, 0);
        AssertInt(r, 159, 10); AssertInt(r, 160, 4000); AssertInt(r, 161, 4000);
        AssertRange(r, 162, 170, 0);
        AssertInt(r, 171, 10); AssertInt(r, 172, 266000); AssertInt(r, 173, 266000); AssertInt(r, 174, 2);
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeam1043RawFields()
    {
        var r = Of(1043);
        AssertInt(r, 11, 1); AssertInt(r, 12, 1); AssertInt(r, 13, -1); AssertInt(r, 14, 0);
        AssertInt(r, 31, 0); AssertInt(r, 32, 0); AssertInt(r, 33, 0);
        AssertRange(r, 36, 51, 95000);
        AssertInt(r, 54, 40); AssertInt(r, 55, 25); AssertInt(r, 58, 0); AssertInt(r, 59, 0);
        AssertInt(r, 86, 1); AssertInt(r, 87, 1); AssertInt(r, 93, 10000); AssertInt(r, 94, -550);
        AssertInt(r, 101, 4000); AssertInt(r, 102, 0); AssertInt(r, 103, 1000); AssertInt(r, 104, 2);
        AssertInt(r, 105, 1000); AssertInt(r, 106, 1000); AssertInt(r, 107, 0); AssertInt(r, 108, 8);
        AssertInt(r, 109, 0); AssertInt(r, 110, 550); AssertRange(r, 111, 115, 0);
        AssertInt(r, 116, 2); AssertInt(r, 117, 0); AssertInt(r, 118, 0); AssertInt(r, 119, 1);
        AssertRange(r, 120, 124, 0);
        AssertInt(r, 125, 50); AssertRange(r, 126, 146, 0);
        Assert.Equal("", r.Fields[147].Value);
        Assert.True(r.Fields[147].WasQuoted);
        AssertRange(r, 148, 158, 0);
        AssertInt(r, 159, 10); AssertInt(r, 160, 6000); AssertInt(r, 161, 6000);
        AssertRange(r, 162, 170, 0);
        AssertInt(r, 171, 10); AssertInt(r, 172, 300000); AssertInt(r, 173, 300000); AssertInt(r, 174, 2);
    }
}
