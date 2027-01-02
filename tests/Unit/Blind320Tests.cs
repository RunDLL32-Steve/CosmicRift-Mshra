using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind320By7b9ac4a1
{
    private static OriginalItemReferenceResolver Fresh() =>
        OriginalItemReferenceResolver.Load(OriginalAssets.Root!);

    private static void AssertIdentityEconomyAndHeader(
        OriginalItemReferences c, int id, int row, string name)
    {
        Assert.Equal("ITM/Rogue_mp.itm", c.SourceFile);
        Assert.Equal(row, c.RowNumber);
        Assert.Equal("v57", c.VersionToken);
        Assert.Equal(6, c.RecordType);
        Assert.Equal(227, c.FieldCount);
        Assert.Equal(227, c.Fields.Count);
        Assert.Equal(id, c.Id);
        Assert.Equal(name, c.Name);
        Assert.Equal("ChildProjectiles", c.Category);
        Assert.Equal("", c.Description);
        Assert.Equal("", c.LogicRaw);
        Assert.Equal((7, 1000), (c.Mass.FieldIndex, c.Mass.Value));
        Assert.Equal((8, 0), (c.Buy.FieldIndex, c.Buy.Value));
        Assert.Equal((15, -1), (c.Sell.FieldIndex, c.Sell.Value));
        Assert.True(c.Sell.IsNegativeSentinel);
        Assert.Equal("-1", c.Fields[13].Value);
        Assert.Equal("0", c.Fields[20].Value);
        Assert.Equal("44800", c.Fields[17].Value);
        Assert.Equal("1", c.Fields[18].Value);
        Assert.Equal("0", c.Fields[32].Value);
        Assert.Equal("0", c.Fields[33].Value);
        Assert.Null(c.ExchangeLogicCopy);
        Assert.Null(c.ExchangeTargetSkill);
        Assert.Null(c.ExchangeTargetHull);
    }

    [RequiresOriginalAssetsFact]
    public void IdentityEconomyAndHeader1021()
    {
        AssertIdentityEconomyAndHeader(Fresh().Resolve(1021), 1021, 77, "ClusterRocketLeftB");
    }

    [RequiresOriginalAssetsFact]
    public void IdentityEconomyAndHeader1022()
    {
        AssertIdentityEconomyAndHeader(Fresh().Resolve(1022), 1022, 78, "ClusterRocketRightA");
    }

    [RequiresOriginalAssetsFact]
    public void IdentityEconomyAndHeader1023()
    {
        AssertIdentityEconomyAndHeader(Fresh().Resolve(1023), 1023, 79, "ClusterRocketRightB");
    }

    [RequiresOriginalAssetsFact]
    public void CommonProjectileScalarFields()
    {
        var resolver = Fresh();
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var c = resolver.Resolve(id);
            Assert.Equal("150", c.Fields[54].Value);
            Assert.Equal("150", c.Fields[55].Value);
            Assert.Equal("1", c.Fields[86].Value);
            Assert.Equal("1", c.Fields[87].Value);
            Assert.Equal("10000", c.Fields[93].Value);
            Assert.Equal("1000", c.Fields[103].Value);
            Assert.Equal("0", c.Fields[104].Value);
            Assert.Equal("1000", c.Fields[105].Value);
            Assert.Equal("2000", c.Fields[110].Value);
            Assert.Equal("2", c.Fields[174].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void SharedRawBlockAndTailFields()
    {
        var resolver = Fresh();
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var c = resolver.Resolve(id);
            for (var i = 36; i <= 51; i++)
                Assert.Equal("350000", c.Fields[i].Value);
            Assert.Equal("-550", c.Fields[94].Value);
            Assert.Equal("0", c.Fields[97].Value);
            Assert.Equal("10", c.Fields[108].Value);
            Assert.Equal("20", c.Fields[115].Value);
            Assert.Equal("0", c.Fields[116].Value);
            Assert.Equal("56", c.Fields[155].Value);
            Assert.Equal("4000", c.Fields[156].Value);
            Assert.Equal("3000", c.Fields[157].Value);
            Assert.Equal("0", c.Fields[159].Value);
            Assert.Equal("0", c.Fields[160].Value);
            Assert.Equal("0", c.Fields[161].Value);
            Assert.Equal("56", c.Fields[171].Value);
            Assert.Equal("300000", c.Fields[172].Value);
            Assert.Equal("0", c.Fields[173].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void DistinguishingFields98And101()
    {
        var resolver = Fresh();
        var expected = new Dictionary<int, (string Field98, string Field101)>
        {
            [1021] = ("-2", "3350"),
            [1022] = ("3", "3200"),
            [1023] = ("2", "3350"),
        };
        foreach (var (id, want) in expected)
        {
            var c = resolver.Resolve(id);
            Assert.Equal(want.Field98, c.Fields[98].Value);
            Assert.Equal(want.Field101, c.Fields[101].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void EmptyLogicHasNoSkillOrPercentReferences()
    {
        var resolver = Fresh();
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var c = resolver.Resolve(id);
            Assert.Equal("", c.LogicRaw);
            Assert.IsType<SkillLogicEmpty>(c.Logic);
            Assert.Empty(c.SkillReferences);
            Assert.Empty(c.PercentReferences);
            Assert.DoesNotContain(c.Unresolved, u => u.Kind == "SkillLogic");
            Assert.DoesNotContain(c.Unresolved, u => u.Kind == "SkillId");
        }
    }

    [RequiresOriginalAssetsFact]
    public void EventStringAmmoAndExplodeAreEmptyOrZero()
    {
        var resolver = Fresh();
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var c = resolver.Resolve(id);
            Assert.NotNull(c.EventString);
            Assert.True(c.EventString!.IsEmpty);
            Assert.Equal("", c.EventString.Raw);
            Assert.Equal("", c.Fields[147].Value);
            Assert.NotNull(c.AmmoItemRaw);
            Assert.Equal(31, c.AmmoItemRaw!.Value.FieldIndex);
            Assert.Equal(0, c.AmmoItemRaw.Value.Value);
            Assert.NotNull(c.ExplodeItemRaw);
            Assert.Equal(142, c.ExplodeItemRaw!.Value.FieldIndex);
            Assert.Equal(0, c.ExplodeItemRaw.Value.Value);
            Assert.Empty(c.MultiItemEntries);
            Assert.Empty(c.VehicleReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void ChainIsEmptyWithNoAmmo()
    {
        var resolver = Fresh();
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var c = resolver.Resolve(id);
            Assert.NotNull(c.Chain);
            Assert.Null(c.Chain!.Ammo);
            Assert.False(c.Chain.AmmoIsSelf);
            Assert.Empty(c.Chain.Children);
            Assert.Empty(c.Chain.ChildEntries);
        }
    }

    [RequiresOriginalAssetsFact]
    public void HeldCategoryZeroAndUnresolvedExactlySix()
    {
        var resolver = Fresh();
        (string Kind, int? FieldIndex, string Raw)[] expected =
        [
            ("HeldCategoryMapping", 20, "0"),
            ("BloMember", 184, "TerranWeapons,MissileB"),
            ("BloMember", 200, "ExplosionEffects,contrail3"),
            ("BloMember", 208, "ExplosionEffects,canonXplosionSm"),
            ("BloMember", 216, "WeaponSounds,missile1"),
            ("BloMember", 220, "WeaponSounds,Explode1"),
        ];
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var c = resolver.Resolve(id);
            Assert.NotNull(c.HeldCategory);
            Assert.Equal((20, 0), (c.HeldCategory!.CategoryConstant.FieldIndex, c.HeldCategory.CategoryConstant.Value));
            Assert.Null(c.HeldCategory.Limit);
            Assert.Equal(6, c.Unresolved.Count);
            Assert.Equal(expected, c.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));
        }
    }

    [RequiresOriginalAssetsFact]
    public void AssetPairsIdenticalForAllThree()
    {
        var resolver = Fresh();
        (int First, string Archive, string Member, string Trailing)[] expected =
        [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "TerranWeapons", "MissileB", "0, 0, 20, 5, 0, 0"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "contrail3", "0, 0, 20, -5, -5, 50"),
            (207, "ExplosionEffects", "canonXplosionSm", "0, 0, 20, 0, 0, 80"),
            (215, "WeaponSounds", "missile1", "4, 0"),
            (219, "WeaponSounds", "Explode1", "3, 0"),
            (223, "None", "None", "0, 0"),
        ];
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var c = resolver.Resolve(id);
            Assert.Equal(11, c.AssetPairs.Count);
            Assert.Equal(
                expected,
                c.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                    string.Join(", ", a.TrailingInts.Select(t => t.Value)))));
            Assert.All(c.AssetPairs, a =>
                Assert.Equal(a.Archive == "None" && a.Member == "None", a.IsNone));
            Assert.Equal(5, c.AssetPairs.Count(a => !a.IsNone));
        }
    }

    [RequiresOriginalAssetsFact]
    public void NamedAndUnnamedCountsSumTo227()
    {
        var resolver = Fresh();
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var c = resolver.Resolve(id);
            Assert.Equal(106, c.NamedFields.Count);
            Assert.Equal(121, c.UnnamedFieldIndices.Count);
            Assert.Equal(227, c.NamedFields.Count + c.UnnamedFieldIndices.Count);
            Assert.Equal(c.FieldCount, c.NamedFields.Count + c.UnnamedFieldIndices.Count);
        }
    }

    [RequiresOriginalAssetsFact]
    public void SingleMultiItemReverseReferenceFromRow80()
    {
        var resolver = Fresh();
        var expected = new Dictionary<int, (int FieldIndex, string Detail)>
        {
            [1021] = (103, "f[103]=1021"),
            [1022] = (109, "f[109]=1022"),
            [1023] = (115, "f[115]=1023"),
        };
        foreach (var (id, want) in expected)
        {
            var r = Assert.Single(resolver.Resolve(id).ReverseReferences);
            Assert.Equal("ItmMultiItemEntry", r.Kind);
            Assert.Equal(OriginalItemReverseKinds.MultiItemEntryOf, r.Kind);
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Assert.Equal(80, r.Row);
            Assert.Equal(3003, r.RecordId!.Value);
            Assert.Equal("Cluster Rocket Launcher", r.RecordName);
            Assert.Equal(want.FieldIndex, r.FieldIndex!.Value);
            Assert.Equal(want.Detail, r.Detail);
        }
    }

    [RequiresOriginalAssetsFact]
    public void ReResolveAndFreshLoadAreIdempotent()
    {
        var firstResolver = Fresh();
        var first = firstResolver.Resolve(1021);
        var fresh = Fresh().Resolve(1021);
        var again = firstResolver.Resolve(1021);
        foreach (var other in new[] { fresh, again })
        {
            Assert.Equal(
                (first.SourceFile, first.RowNumber, first.VersionToken, first.RecordType,
                    first.FieldCount, first.Id, first.Name, first.Category, first.Description, first.LogicRaw),
                (other.SourceFile, other.RowNumber, other.VersionToken, other.RecordType,
                    other.FieldCount, other.Id, other.Name, other.Category, other.Description, other.LogicRaw));
            Assert.Equal(first.Fields.Select(f => f.Value), other.Fields.Select(f => f.Value));
            Assert.Equal(
                first.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                    a.TrailingInts.Select(t => t.Value).ToArray())),
                other.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                    a.TrailingInts.Select(t => t.Value).ToArray())));
            Assert.Equal(
                first.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)),
                other.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));
            Assert.Equal(
                first.ReverseReferences.Select(r => (r.Kind, r.SourceFile, r.Row, r.FieldIndex,
                    r.RecordId, r.RecordName, r.Detail)),
                other.ReverseReferences.Select(r => (r.Kind, r.SourceFile, r.Row, r.FieldIndex,
                    r.RecordId, r.RecordName, r.Detail)));
            Assert.Equal(first.NamedFields.Count, other.NamedFields.Count);
            Assert.Equal(first.UnnamedFieldIndices.Count, other.UnnamedFieldIndices.Count);
        }
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsAndPriorAndLaterResolvesUnchanged()
    {
        var resolver = Fresh();
        var first = resolver.Resolve(1021);
        var capturedFields = first.Fields.Select(f => f.Value).ToList();
        var capturedPairs = first.AssetPairs
            .Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                a.TrailingInts.Select(t => t.Value).ToArray())).ToList();
        var capturedUnresolved = first.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)).ToList();

        var ex = Assert.Throws<KeyNotFoundException>(() => resolver.Resolve(9999));
        Assert.Equal("No original item with id 9999.", ex.Message);

        Assert.Equal(capturedFields, first.Fields.Select(f => f.Value));
        Assert.Equal(capturedPairs, first.AssetPairs
            .Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                a.TrailingInts.Select(t => t.Value).ToArray())));
        Assert.Equal(capturedUnresolved, first.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));

        var next = resolver.Resolve(1022);
        Assert.Equal(1022, next.Id);
        Assert.Equal(78, next.RowNumber);
        Assert.Equal("ClusterRocketRightA", next.Name);
    }

    [RequiresOriginalAssetsFact]
    public void LaterResolvesDoNotMutateEarlierResult()
    {
        var resolver = Fresh();
        var first = resolver.Resolve(1021);
        var capturedFields = first.Fields.Select(f => f.Value).ToList();
        var capturedPairs = first.AssetPairs
            .Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                a.TrailingInts.Select(t => t.Value).ToArray())).ToList();
        var capturedUnresolved = first.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)).ToList();
        var capturedReverse = first.ReverseReferences
            .Select(r => (r.Kind, r.SourceFile, r.Row, r.FieldIndex, r.RecordId, r.RecordName, r.Detail)).ToList();

        Assert.Equal(78, resolver.Resolve(1022).RowNumber);
        Assert.Equal(79, resolver.Resolve(1023).RowNumber);

        Assert.Equal(capturedFields, first.Fields.Select(f => f.Value));
        Assert.Equal(capturedPairs, first.AssetPairs
            .Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                a.TrailingInts.Select(t => t.Value).ToArray())));
        Assert.Equal(capturedUnresolved, first.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));
        Assert.Equal(capturedReverse, first.ReverseReferences
            .Select(r => (r.Kind, r.SourceFile, r.Row, r.FieldIndex, r.RecordId, r.RecordName, r.Detail)));
    }
}
