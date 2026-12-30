using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F178-F183 pin only: Bio Carapace 23, Enhanced Bio Carapace 24, Hyper Jump 25, HyperCore 2011, Portal 26,
/// Warp-Start 27, resolved through the existing unmodified <see cref="OriginalItemReferenceResolver"/>.
/// Values are raw from ITM/Rogue_mp.itm v57. No behaviour is implemented or interpreted.
/// Asset tests are Skipped, never passed, without the pinned assets.
/// </summary>
public sealed class OriginalBioHyperPortalTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Item(int id) => Resolver.Value.Resolve(id);
    private static int F(OriginalItemReferences m, int i) => m.Item.Record.Int(i).Value;
    private static int[] Range(OriginalItemReferences m, int from, int to) => Enumerable.Range(from, to - from + 1).Select(i => F(m, i)).ToArray();
    private static (int, string, string, string)[] Pairs(OriginalItemReferences m) =>
        m.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(x => x.Value)))).ToArray();

    private static void AssertCommon(int id, int row, int type, int fields, string name, string category, string logic, int mass, int buy, int sell, int f13, int f20, string description)
    {
        var m = Item(id);
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(row, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(type, m.RecordType);
        Assert.Equal(fields, m.FieldCount);
        Assert.Equal(fields, m.Fields.Count);
        Assert.Equal(id, m.Id);
        Assert.Equal(name, m.Name);
        Assert.Equal(category, m.Category);
        Assert.Equal(logic, m.LogicRaw);
        Assert.Equal(description, m.Description);
        Assert.Equal((7, mass), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, buy), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, sell), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.Equal(f13, F(m, 13));
        Assert.Equal(f13 < 0, m.Item.Record.Int(13).IsNegativeSentinel);
        Assert.Equal(f20, F(m, 20));
        Assert.Null(m.AmmoItemRaw); Assert.Null(m.ExplodeItemRaw); Assert.Null(m.Chain);
        Assert.Null(m.EventString); Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill); Assert.Null(m.ExchangeTargetHull);
        Assert.Empty(m.MultiItemEntries); Assert.Empty(m.VehicleReferences); Assert.Empty(m.OtherTextFields);
        Assert.Equal(m.FieldCount, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping" && u.FieldIndex == 20);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void BioCarapace23()
    {
        AssertCommon(23, 108, 13, 137, "Bio Carapace", "Hull Armor", "1|3|5|9|10|16|15", 0, 15000, 0, -1, 11,
            "Commercial quality Skithzar crafted organic armor plating. Strong protection versus Kinetic damage, Light protection versus Explosive damage, Medium protection versus Energy damage.");
        var m = Item(23);
        Assert.Equal([1, 3, 5, 9, 10, 16, 15], m.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Skithist", "Kragath", "Rak'Kir", "Zap'Pir", "Zag'Gir", "Ravager", "Excelsior"], m.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(m.PercentReferences);
        Assert.Equal((11, 1, -1, 2987), (m.HeldCategory!.Limit!.CategoryId, m.HeldCategory.Limit.Limit, m.HeldCategory.Limit.ExtendedLimit, m.HeldCategory.Limit.LimitLine));
        Assert.Equal((20, 11), (m.HeldCategory.CategoryConstant.FieldIndex, m.HeldCategory.CategoryConstant.Value));
        Assert.Equal([-100, -100, -25], Range(m, 42, 44));
        Assert.Equal([1000, 90, 0, 10, 0, 80], Range(m, 52, 57));
        Assert.Equal(Enumerable.Repeat(0, 6), Range(m, 58, 63));
        Assert.Equal([(23, "None", "None", "0, 0, 0, 0, 0, 0"), (48, "None", "None", "0, 0, 1000, 90, 0, 10")], Pairs(m));
        Assert.Single(m.Unresolved);
    }

    [RequiresOriginalAssetsFact]
    public void EnhancedBioCarapace24()
    {
        AssertCommon(24, 109, 13, 137, "Enhanced Bio Carapace", "Hull Armor", "1|3", 0, 20000, 0, -1, 11,
            "High quality Skithzar organic armor plating. Strong protection versus Kinetic damage, Light protection versus Explosive damage, Medium protection versus Energy damage.");
        var m = Item(24);
        Assert.Equal([1, 3], m.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Skithist", "Kragath"], m.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(m.PercentReferences);
        Assert.Equal((11, 1, -1, 2987), (m.HeldCategory!.Limit!.CategoryId, m.HeldCategory.Limit.Limit, m.HeldCategory.Limit.ExtendedLimit, m.HeldCategory.Limit.LimitLine));
        Assert.Equal([-100, -100, -25], Range(m, 42, 44));
        Assert.Equal([1000, 100, 0, 45, 0, 100], Range(m, 52, 57));
        Assert.Equal(Enumerable.Repeat(0, 6), Range(m, 58, 63));
        Assert.Equal([(23, "None", "None", "0, 0, 0, 0, 0, 0"), (48, "None", "None", "0, 0, 1000, 100, 0, 45")], Pairs(m));
        Assert.Single(m.Unresolved);
    }

    [RequiresOriginalAssetsFact]
    public void HyperJump25()
    {
        AssertCommon(25, 110, 17, 113, "Hyper Jump", "HyperDrive Systems", "", 0, 2500, 1000, -1, 18,
            "This system is used to Hyper Jump to a random deep space coordinate.");
        var m = Item(25);
        Assert.Empty(m.SkillReferences); Assert.Empty(m.PercentReferences);
        Assert.Equal((18, 1, -1, 3001), (m.HeldCategory!.Limit!.CategoryId, m.HeldCategory.Limit.Limit, m.HeldCategory.Limit.ExtendedLimit, m.HeldCategory.Limit.LimitLine));
        Assert.Equal((0, 0, 2011, 1), (F(m, 31), F(m, 32), F(m, 34), F(m, 35)));
        Assert.Equal(Enumerable.Repeat(-2, 16), Range(m, 36, 51));
        Assert.Equal((50, 1000, 0, 9, 250, 0), (F(m, 54), F(m, 57), F(m, 93), F(m, 94), F(m, 97), F(m, 98)));
        Assert.Equal([(23, "None", "None", "0, 0, 0, 0, 0, 0"), (71, "None", "None", "0, 0, 0, 0, 0, 0"), (79, "None", "None", "0, 0, 0, 0, 0, 1"), (101, "cruiart", "warpPorter", "0, 0, 0, 0, 0, 0"), (109, "crwav", "warpin", "0, 0")], Pairs(m));
        Assert.Equal(3, m.Unresolved.Count); // HeldCategoryMapping + 2 BloMember
        Assert.Equal(2, m.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    [RequiresOriginalAssetsFact]
    public void HyperCore2011()
    {
        AssertCommon(2011, 111, 4, 31, "HyperCore", "HyperDrive Systems", "", 0, 5000, 1500, -1, 0,
            "Hyper Drive Core module. It is necessary to have a HyperCore installed to use any HyperDrive system.");
        var m = Item(2011);
        Assert.Empty(m.SkillReferences); Assert.Empty(m.PercentReferences);
        Assert.Equal((20, 0), (m.HeldCategory!.CategoryConstant.FieldIndex, m.HeldCategory.CategoryConstant.Value));
        Assert.Null(m.HeldCategory.Limit);
        Assert.Equal([(23, "None", "None", "0, 0, 0, 0, 0, 0")], Pairs(m));
        Assert.Single(m.Unresolved);
    }

    [RequiresOriginalAssetsFact]
    public void Portal26()
    {
        AssertCommon(26, 112, 17, 113, "Portal", "BaseLimitedUse", "!%1", 0, 0, 0, -2, 0,
            "Firing it drops a beacon at your current location, hitting the detonate key causes you to Hyper Jump back to the beacon.");
        var m = Item(26);
        Assert.Empty(m.SkillReferences);
        Assert.Equal([1], m.PercentReferences);
        Assert.Null(m.HeldCategory!.Limit);
        Assert.Equal((5, 1, 0, 0), (F(m, 31), F(m, 32), F(m, 34), F(m, 35)));
        Assert.Equal([0, -1, -1, -1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], Range(m, 36, 51));
        Assert.Equal((50, 0, 5, 0, 0, 3000), (F(m, 54), F(m, 57), F(m, 93), F(m, 94), F(m, 97), F(m, 98)));
        Assert.Equal([(23, "UtilityEffects", "PrizeCrateA", "0, 0, 35, 0, 0, 300"), (71, "None", "None", "0, 0, 0, 0, 0, 0"), (79, "None", "None", "0, 0, 0, 0, 0, 1"), (101, "None", "None", "0, 0, 0, 0, 0, 0"), (109, "UtilitySounds", "portal", "2, 0")], Pairs(m));
        Assert.Equal(3, m.Unresolved.Count); Assert.Equal(2, m.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    [RequiresOriginalAssetsFact]
    public void WarpStart27()
    {
        AssertCommon(27, 113, 17, 113, "Warp-Start", "BaseWarp", "", 0, 0, 0, 0, 0,
            "Hyper Jumps you randomly somewhere in the level.  Requires full energy in order to use.");
        var m = Item(27);
        Assert.Empty(m.SkillReferences); Assert.Empty(m.PercentReferences);
        Assert.Null(m.HeldCategory!.Limit);
        Assert.Equal((0, 0, 0, 0), (F(m, 31), F(m, 32), F(m, 34), F(m, 35)));
        Assert.Equal(Enumerable.Repeat(-2, 16), Range(m, 36, 51));
        Assert.Equal((50, 0, 6, 0, 0, 0), (F(m, 54), F(m, 57), F(m, 93), F(m, 94), F(m, 97), F(m, 98)));
        Assert.Equal([(23, "None", "None", "0, 0, 0, 0, 0, 0"), (71, "None", "None", "0, 0, 0, 0, 0, 0"), (79, "None", "None", "0, 0, 0, 0, 0, 1"), (101, "None", "None", "0, 0, 0, 0, 0, 0"), (109, "UtilitySounds", "teleport", "0, 0")], Pairs(m));
        Assert.Equal(2, m.Unresolved.Count); Assert.Equal(1, m.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsAndResolverUnchanged()
    {
        var ex = Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(999999));
        Assert.Equal("No original item with id 999999.", ex.Message);
        Assert.Equal(108, Resolver.Value.Resolve(23).RowNumber);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolveIsIdempotent()
    {
        string Snap(OriginalItemReferences m) => string.Join("|", new[] { m.FieldCount.ToString(), m.LogicRaw,
            string.Join(",", m.Fields.Select(f => f.Value)), string.Join(",", m.AssetPairs.Select(a => $"{a.FirstFieldIndex}:{a.Archive}:{a.Member}:{string.Join(",", a.TrailingInts.Select(i => i.Value))}")),
            m.Unresolved.Count.ToString() });
        Assert.Equal(Snap(Resolver.Value.Resolve(25)), Snap(Resolver.Value.Resolve(25)));
        Assert.Equal(Snap(Resolver.Value.Resolve(27)), Snap(Resolver.Value.Resolve(27)));
    }
}
