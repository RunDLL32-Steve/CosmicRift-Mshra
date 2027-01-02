using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Blind independent pins for ITM rows 80-82 (ids 3003, 2001, 2002) through
/// <see cref="OriginalItemReferenceResolver"/>. Written from the H try expected
/// behavior only. Asset-gated; skipped without the pinned original assets.
/// </summary>
public sealed class Blind321By9756909a
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static int FieldInt(OriginalItemReferences r, int index) =>
        int.Parse(r.Fields[index].Value, CultureInfo.InvariantCulture);

    private static void AssertIdentity(
        OriginalItemReferences r, int row, int id, string name, string category,
        int recordType, int fieldCount, int mass, int buy, int sell, string description)
    {
        Assert.Equal(row, r.RowNumber);
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal("v57", r.VersionToken);
        Assert.Equal(recordType, r.RecordType);
        Assert.Equal(fieldCount, r.FieldCount);
        Assert.Equal(fieldCount, r.Fields.Count);
        Assert.Equal(id, r.Id);
        Assert.Equal(name, r.Name);
        Assert.Equal(category, r.Category);
        Assert.Equal((7, mass), (r.Mass.FieldIndex, r.Mass.Value));
        Assert.Equal((8, buy), (r.Buy.FieldIndex, r.Buy.Value));
        Assert.Equal((15, sell), (r.Sell.FieldIndex, r.Sell.Value));
        Assert.False(r.Sell.IsNegativeSentinel);
        Assert.Equal(description, r.Description);
        Assert.Equal("44800", r.Fields[17].Value);
        Assert.Equal("1", r.Fields[18].Value);
        Assert.Equal("", r.LogicRaw);
        Assert.IsType<SkillLogicEmpty>(r.Logic);
        Assert.Empty(r.SkillReferences);
        Assert.Empty(r.PercentReferences);
    }

    [RequiresOriginalAssetsFact]
    public void Row80_ClusterRocketLauncher_IdentityAndRawHeader()
    {
        var r = Resolve(3003);
        AssertIdentity(r, 80, 3003, "Cluster Rocket Launcher", "Rocket/Missile Systems",
            8, 121, 0, 4000, 1500,
            "Launch system designed to fire Cluster Rockets. These rockets are fired in small volleys.");
        Assert.Equal(-1, FieldInt(r, 13));
        Assert.Equal(9, FieldInt(r, 20));
    }

    [RequiresOriginalAssetsFact]
    public void Row81_ClusterRockets_IdentityAndRawHeader()
    {
        var r = Resolve(2001);
        AssertIdentity(r, 81, 2001, "Cluster Rockets", "Ammo-Rocket/Missile",
            4, 31, 0, 60, 40, "Rockets for the Cluster Rocket Launcher");
        Assert.Equal(-15, FieldInt(r, 13));
        Assert.Equal(0, FieldInt(r, 20));
    }

    [RequiresOriginalAssetsFact]
    public void Row82_MirvMissiles_IdentityAndRawHeader()
    {
        var r = Resolve(2002);
        AssertIdentity(r, 82, 2002, "MIRV Missiles", "Ammo-Rocket/Missile",
            4, 31, 0, 85, 85, "Missiles for the MIRV Missile Launcher.");
        Assert.Equal(-4, FieldInt(r, 13));
        Assert.Equal(0, FieldInt(r, 20));
    }

    [RequiresOriginalAssetsFact]
    public void Row80_RawFields13_17_18_20_31_32_33_36_54()
    {
        var r = Resolve(3003);
        Assert.Equal(-1, FieldInt(r, 13));
        Assert.Equal(44800, FieldInt(r, 17));
        Assert.Equal(1, FieldInt(r, 18));
        Assert.Equal(9, FieldInt(r, 20));
        Assert.Equal(2001, FieldInt(r, 31));
        Assert.Equal(1, FieldInt(r, 32));
        Assert.Equal(0, FieldInt(r, 33));
        Assert.Equal(0, FieldInt(r, 36));
        Assert.Equal(150, FieldInt(r, 54));
    }

    [RequiresOriginalAssetsFact]
    public void Row81_RawFields13_17_18_20()
    {
        var r = Resolve(2001);
        Assert.Equal(-15, FieldInt(r, 13));
        Assert.Equal(44800, FieldInt(r, 17));
        Assert.Equal(1, FieldInt(r, 18));
        Assert.Equal(0, FieldInt(r, 20));
    }

    [RequiresOriginalAssetsFact]
    public void Row82_RawFields13_17_18_20()
    {
        var r = Resolve(2002);
        Assert.Equal(-4, FieldInt(r, 13));
        Assert.Equal(44800, FieldInt(r, 17));
        Assert.Equal(1, FieldInt(r, 18));
        Assert.Equal(0, FieldInt(r, 20));
    }

    [RequiresOriginalAssetsFact]
    public void Row80_MultiItemEntriesAreExactlyTheFourRawStride6Entries()
    {
        var r = Resolve(3003);
        int[][] expectedRaw =
        [
            [1016, 20, 0, 0, 0, 0],
            [1021, 10, 0, 0, 0, 0],
            [1022, -20, 0, 0, 0, 0],
            [1023, -10, 0, 0, 0, 0],
        ];
        Assert.Equal(4, r.MultiItemEntries.Count);
        Assert.Equal([1016, 1021, 1022, 1023], r.MultiItemEntries.Select(e => e.ItemId).ToArray());
        Assert.Equal([20, 10, -20, -10], r.MultiItemEntries.Select(e => e.DeltaX).ToArray());
        for (var i = 0; i < expectedRaw.Length; i++)
        {
            var entry = r.MultiItemEntries[i];
            Assert.Equal(expectedRaw[i], entry.RawFields.ToArray());
            Assert.Equal(0, entry.DeltaY);
            Assert.Equal(0, entry.DeltaZ);
            Assert.Equal(0, entry.DeltaAngle);
            Assert.Equal(0, entry.MultiLinkMode);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Row80_HasNoProjectileChainAmmoExplodeEventOrExchangeView()
    {
        var r = Resolve(3003);
        Assert.Null(r.Chain);
        Assert.Null(r.AmmoItemRaw);
        Assert.Null(r.ExplodeItemRaw);
        Assert.Null(r.EventString);
        Assert.Null(r.ExchangeLogicCopy);
        Assert.Null(r.ExchangeTargetSkill);
        Assert.Null(r.ExchangeTargetHull);
        Assert.Empty(r.VehicleReferences);
    }

    [RequiresOriginalAssetsFact]
    public void Rows81And82_HaveNoEntriesChainAmmoExplodeEventOrExchangeView()
    {
        foreach (var id in new[] { 2001, 2002 })
        {
            var r = Resolve(id);
            Assert.Empty(r.MultiItemEntries);
            Assert.Null(r.Chain);
            Assert.Null(r.AmmoItemRaw);
            Assert.Null(r.ExplodeItemRaw);
            Assert.Null(r.EventString);
            Assert.Null(r.ExchangeLogicCopy);
            Assert.Null(r.ExchangeTargetSkill);
            Assert.Null(r.ExchangeTargetHull);
            Assert.Empty(r.VehicleReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Row80_HeldCategoryCandidateIsCategoryConstant9WithLimit9()
    {
        var r = Resolve(3003);
        Assert.NotNull(r.HeldCategory);
        Assert.Equal(20, r.HeldCategory!.CategoryConstant.FieldIndex);
        Assert.Equal(9, r.HeldCategory.CategoryConstant.Value);
        Assert.NotNull(r.HeldCategory.Limit);
        Assert.Equal(9, r.HeldCategory.Limit!.CategoryId);
        Assert.Equal(2983, r.HeldCategory.Limit.LimitLine);
        Assert.Equal(1, r.HeldCategory.Limit.Limit);
        Assert.Equal(2984, r.HeldCategory.Limit.ExtendedLimitLine);
        Assert.Equal(-1, r.HeldCategory.Limit.ExtendedLimit);
    }
}
