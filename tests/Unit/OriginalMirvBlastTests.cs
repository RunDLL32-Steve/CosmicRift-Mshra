using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracle for RT-F091 "MIRV Missile-Blast" (ITM/Rogue_mp.itm row 16, id 3008, type 8 multi-item child effect), resolved with the
/// reusable RT-F076 <see cref="OriginalItemReferenceResolver"/> (not modified). Values come from an independent read of the pinned
/// file (docs/original-research/G5_WEAPON_VALUE_AUDIT.md; entry values cross-checked by the RT-F081 launcher chain). Data/reference
/// clause only: no meaning is assigned to the entry field 4 (upstream deltaAngle, unit undecided) and nothing here fires, spawns
/// or damages. Field names that come from the InfantryOnline emulator parser are upstream-parser names, not original-executable
/// evidence. Asset tests are Skipped without assets.
/// </summary>
public sealed class OriginalMirvBlastTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Blast => Resolver.Value.Resolve(3008);

    [RequiresOriginalAssetsFact]
    public void FullVersionedRecordAndRawPricing()
    {
        var b = Blast;
        Assert.Equal("ITM/Rogue_mp.itm", b.SourceFile);
        Assert.Equal(16, b.RowNumber);
        Assert.Equal("v57", b.VersionToken);
        Assert.Equal(8, b.RecordType);
        Assert.Equal(133, b.FieldCount);
        Assert.Equal(133, b.Fields.Count);
        Assert.Equal(3008, b.Id);
        Assert.Equal("MIRV Missile-Blast", b.Name);
        Assert.Equal("Child Effects", b.Category);
        Assert.Equal((7, 1000), (b.Mass.FieldIndex, b.Mass.Value));
        Assert.Equal((8, 0), (b.Buy.FieldIndex, b.Buy.Value));
        Assert.Equal((15, 0), (b.Sell.FieldIndex, b.Sell.Value));
        Assert.False(b.Sell.IsNegativeSentinel);
    }

    [RequiresOriginalAssetsFact]
    public void LogicIsEmptyAndNoProjectileChainIsDeclared()
    {
        var b = Blast;
        Assert.Equal("", b.LogicRaw);
        Assert.IsType<SkillLogicEmpty>(b.Logic);
        Assert.Empty(b.SkillReferences);
        Assert.Empty(b.PercentReferences);
        Assert.Null(b.ExchangeLogicCopy);
        Assert.Null(b.ExchangeTargetSkill);
        Assert.Null(b.ExchangeTargetHull);
        // a type-8 row has no projectile layout: no ammo/explode chain is declared
        Assert.Null(b.AmmoItemRaw);
        Assert.Null(b.ExplodeItemRaw);
        Assert.Null(b.Chain);
        Assert.Null(b.EventString);
        Assert.DoesNotContain(b.Unresolved, u => u.Kind is "AmmoOrChild" or "MultiItemEntry");
    }

    [RequiresOriginalAssetsFact]
    public void MultiItemEntriesAreSixResolvedRawEntriesAtStrideSix()
    {
        var b = Blast;
        int[][] expected =
        [
            [1045, 0, 0, 0, -5, 0],
            [1048, 0, 0, 0, -10, 0],
            [1045, 0, 0, 0, -15, 0],
            [1046, 0, 0, 0, 5, 0],
            [1049, 0, 0, 0, 10, 0],
            [1046, 0, 0, 0, 15, 0],
        ];
        Assert.Equal(6, b.MultiItemEntries.Count);
        Assert.All(b.MultiItemEntries, e => Assert.NotNull(e.Item));
        Assert.Equal(expected.Select(e => e.ToArray()), b.MultiItemEntries.Select(e => e.RawFields.ToArray()));
        Assert.Equal(expected.Select(e => e[0]), b.MultiItemEntries.Select(e => e.ItemId));
        // entry fields 1, 2, 3 and 5 are all zero; only field 4 varies (unit undecided, raw only)
        Assert.All(b.MultiItemEntries, e => Assert.Equal(0, e.DeltaX));
        Assert.All(b.MultiItemEntries, e => Assert.Equal(0, e.DeltaY));
        Assert.All(b.MultiItemEntries, e => Assert.Equal(0, e.DeltaZ));
        Assert.All(b.MultiItemEntries, e => Assert.Equal(0, e.MultiLinkMode));
        Assert.Equal([-5, -10, -15, 5, 10, 15], b.MultiItemEntries.Select(e => e.DeltaAngle));
        Assert.Equal([-5, -10, -15, 5, 10, 15], b.MultiItemEntries.Select(e => e.RawOffset));
        // entry k sits at f[97 + 6k] in the raw row
        for (var k = 0; k < expected.Length; k++)
            for (var t = 0; t < 6; t++)
                Assert.Equal(expected[k][t].ToString(), b.Fields[97 + 6 * k + t].Value);
    }

    [RequiresOriginalAssetsFact]
    public void OnlyTheMirvLauncherReferencesTheBlast()
    {
        var b = Blast;
        var r = Assert.Single(b.ReverseReferences);
        Assert.Equal(OriginalItemReverseKinds.ExplodeChildOf, r.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(6, r.Row);
        Assert.Equal(142, r.FieldIndex);
        Assert.Equal(1047, r.RecordId);
        Assert.Equal("MIRV Missile Launcher", r.RecordName);
        Assert.Equal("f[142]=3008", r.Detail);
        Assert.Empty(b.VehicleReferences);
        Assert.Equal(133, b.NamedFields.Count + b.UnnamedFieldIndices.Count);
    }
}
