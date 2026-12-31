using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind331By6dde48e8
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static int F(OriginalItemReferences m, int index)
    {
        Assert.Equal(index, m.Fields[index].Index);
        return int.Parse(m.Fields[index].Value, CultureInfo.InvariantCulture);
    }

    private static void AssertRange(OriginalItemReferences m, int start, int count, int expected)
    {
        for (var i = start; i < start + count; i++)
            Assert.Equal(expected, F(m, i));
    }

    private static void AssertHeldCategoryCandidate5(OriginalItemReferences m)
    {
        var held = Assert.IsType<OriginalItemHeldCategoryCandidate>(m.HeldCategory);
        Assert.Equal((20, 5), (held.CategoryConstant.FieldIndex, held.CategoryConstant.Value));
        var limit = Assert.IsType<OriginalHeldCategoryLimit>(held.Limit);
        Assert.Equal(5, limit.CategoryId);
        Assert.Equal(1, limit.Limit);
        Assert.Equal(-1, limit.ExtendedLimit);
        Assert.Equal(2975, limit.LimitLine);
        Assert.Equal(2976, limit.ExtendedLimitLine);
        var unresolved = Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Equal(20, unresolved.FieldIndex);
        Assert.Contains("not established", unresolved.Reason);
    }

    [RequiresOriginalAssetsFact]
    public void HelCannon1040IdentityRow99()
    {
        var m = Of(1040);
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(99, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(6, m.RecordType);
        Assert.Equal(227, m.FieldCount);
        Assert.Equal(227, m.Fields.Count);
        Assert.Equal(1040, m.Id);
        Assert.Equal("HEL Cannon", m.Name);
        Assert.Equal("Beam Weapons", m.Category);
        Assert.Equal("High Energy Laser beam weapon.", m.Description);
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, 3000), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, 2000), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.False(m.Sell.IsNegativeSentinel);
        Assert.Equal("", m.LogicRaw);
        Assert.Equal(227, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeam1043IdentityRow100()
    {
        var m = Of(1043);
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(100, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(6, m.RecordType);
        Assert.Equal(227, m.FieldCount);
        Assert.Equal(227, m.Fields.Count);
        Assert.Equal(1043, m.Id);
        Assert.Equal("Particle Beam", m.Name);
        Assert.Equal("Beam Weapons", m.Category);
        Assert.Equal("High output particle beam.", m.Description);
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, 5000), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, 3500), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.False(m.Sell.IsNegativeSentinel);
        Assert.Equal("", m.LogicRaw);
        Assert.Equal(227, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011IdentityRow101()
    {
        var m = Of(3011);
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(101, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(8, m.RecordType);
        Assert.Equal(157, m.FieldCount);
        Assert.Equal(157, m.Fields.Count);
        Assert.Equal(3011, m.Id);
        Assert.Equal("Shards", m.Name);
        Assert.Equal("ChildProjectiles", m.Category);
        Assert.Equal("", m.Description);
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, 0), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, 0), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.False(m.Sell.IsNegativeSentinel);
        Assert.Equal("", m.LogicRaw);
        Assert.Equal(157, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
    }

    [RequiresOriginalAssetsFact]
    public void AllThreeSharedInvariants()
    {
        foreach (var id in new[] { 1040, 1043, 3011 })
        {
            var m = Of(id);
            Assert.Null(m.ExchangeLogicCopy);
            Assert.Null(m.ExchangeTargetSkill);
            Assert.Null(m.ExchangeTargetHull);
            Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
            Assert.Empty(m.SkillReferences);
            Assert.Empty(m.PercentReferences);
            Assert.IsType<SkillLogicEmpty>(m.Logic);
            var held = Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping");
            Assert.Equal(20, held.FieldIndex);
            Assert.Contains("not established", held.Reason);
            Assert.Equal(0, F(m, 10));
            Assert.Equal(44800, F(m, 17));
            Assert.Equal(1, F(m, 18));
            Assert.Equal(0, F(m, 19));
            Assert.Equal(0, F(m, 21));
            Assert.Equal(0, F(m, 22));
        }
    }

    [RequiresOriginalAssetsFact]
    public void HelCannon1040HeldCategoryCandidate5()
    {
        AssertHeldCategoryCandidate5(Of(1040));
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeam1043HeldCategoryCandidate5()
    {
        AssertHeldCategoryCandidate5(Of(1043));
    }

    [RequiresOriginalAssetsFact]
    public void Shards3011HeldCategoryHasNoCfgRow()
    {
        var m = Of(3011);
        var held = Assert.IsType<OriginalItemHeldCategoryCandidate>(m.HeldCategory);
        Assert.Equal((20, 0), (held.CategoryConstant.FieldIndex, held.CategoryConstant.Value));
        Assert.Null(held.Limit);
        var unresolved = Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Equal(20, unresolved.FieldIndex);
        Assert.Contains("no CFG [HeldCategory] row", unresolved.Reason);
        Assert.Contains("not established", unresolved.Reason);
    }

    [RequiresOriginalAssetsFact]
    public void HelCannon1040RawFields()
    {
        var m = Of(1040);
        Assert.Equal(1, F(m, 11));
        Assert.Equal(1, F(m, 12));
        Assert.Equal(-1, F(m, 13));
        Assert.Equal(0, F(m, 14));
        Assert.Equal(0, F(m, 31));
        Assert.Equal(0, F(m, 32));
        Assert.Equal(0, F(m, 33));
        AssertRange(m, 36, 16, 75000);
        Assert.Equal(35, F(m, 54));
        Assert.Equal(25, F(m, 55));
        Assert.Equal(0, F(m, 58));
        Assert.Equal(0, F(m, 59));
        Assert.Equal(1, F(m, 86));
        Assert.Equal(1, F(m, 87));
        Assert.Equal(10000, F(m, 93));
        Assert.Equal(-550, F(m, 94));
        Assert.Equal(4000, F(m, 101));
        Assert.Equal(0, F(m, 102));
        Assert.Equal(1000, F(m, 103));
        Assert.Equal(2, F(m, 104));
        Assert.Equal(1000, F(m, 105));
        Assert.Equal(1000, F(m, 106));
        Assert.Equal(0, F(m, 107));
        Assert.Equal(4, F(m, 108));
        Assert.Equal(0, F(m, 109));
        Assert.Equal(550, F(m, 110));
        AssertRange(m, 111, 5, 0);
        Assert.Equal(2, F(m, 116));
        Assert.Equal(0, F(m, 117));
        Assert.Equal(0, F(m, 118));
        Assert.Equal(1, F(m, 119));
        AssertRange(m, 120, 5, 0);
        Assert.Equal(50, F(m, 125));
        AssertRange(m, 126, 21, 0);
        Assert.Equal("", m.Fields[147].Value);
        Assert.True(m.Fields[147].WasQuoted);
        AssertRange(m, 148, 11, 0);
        Assert.Equal(10, F(m, 159));
        Assert.Equal(4000, F(m, 160));
        Assert.Equal(4000, F(m, 161));
        AssertRange(m, 162, 9, 0);
        Assert.Equal(10, F(m, 171));
        Assert.Equal(266000, F(m, 172));
        Assert.Equal(266000, F(m, 173));
        Assert.Equal(2, F(m, 174));
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeam1043RawFields()
    {
        var m = Of(1043);
        Assert.Equal(1, F(m, 11));
        Assert.Equal(1, F(m, 12));
        Assert.Equal(-1, F(m, 13));
        Assert.Equal(0, F(m, 14));
        Assert.Equal(0, F(m, 31));
        Assert.Equal(0, F(m, 32));
        Assert.Equal(0, F(m, 33));
        AssertRange(m, 36, 16, 95000);
        Assert.Equal(40, F(m, 54));
        Assert.Equal(25, F(m, 55));
        Assert.Equal(0, F(m, 58));
        Assert.Equal(0, F(m, 59));
        Assert.Equal(1, F(m, 86));
        Assert.Equal(1, F(m, 87));
        Assert.Equal(10000, F(m, 93));
        Assert.Equal(-550, F(m, 94));
        Assert.Equal(4000, F(m, 101));
        Assert.Equal(0, F(m, 102));
        Assert.Equal(1000, F(m, 103));
        Assert.Equal(2, F(m, 104));
        Assert.Equal(1000, F(m, 105));
        Assert.Equal(1000, F(m, 106));
        Assert.Equal(0, F(m, 107));
        Assert.Equal(8, F(m, 108));
        Assert.Equal(0, F(m, 109));
        Assert.Equal(550, F(m, 110));
        AssertRange(m, 111, 5, 0);
        Assert.Equal(2, F(m, 116));
        Assert.Equal(0, F(m, 117));
        Assert.Equal(0, F(m, 118));
        Assert.Equal(1, F(m, 119));
        AssertRange(m, 120, 5, 0);
        Assert.Equal(50, F(m, 125));
        AssertRange(m, 126, 21, 0);
        Assert.Equal("", m.Fields[147].Value);
        Assert.True(m.Fields[147].WasQuoted);
        AssertRange(m, 148, 11, 0);
        Assert.Equal(10, F(m, 159));
        Assert.Equal(6000, F(m, 160));
        Assert.Equal(6000, F(m, 161));
        AssertRange(m, 162, 9, 0);
        Assert.Equal(10, F(m, 171));
        Assert.Equal(300000, F(m, 172));
        Assert.Equal(300000, F(m, 173));
        Assert.Equal(2, F(m, 174));
    }
}
