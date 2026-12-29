using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracles for RT-F105 "ChunkA" (ITM/Rogue_mp.itm row 30, id 1002) and RT-F106 "ChunkB" (row 31, id 1003),
/// resolved with the reusable RT-F076 <see cref="OriginalItemReferenceResolver"/> (not modified), viewed with
/// <see cref="OriginalProjectile.Of"/> and built with <see cref="OriginalWeaponBuilder.Weapon(OriginalItem, bool)"/>.
/// Values come from an independent read of the pinned file. Data/reference clause only: nothing here spawns,
/// fires or damages, and the RT-F105/F106 boxes stay open. Field names that come from the InfantryOnline
/// emulator parser are upstream-parser names, not original-executable evidence. Asset tests are Skipped without assets.
/// </summary>
public sealed class OriginalChunkTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));
    private static readonly Lazy<OriginalItemCatalog> Catalog = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Chunk(int id) => Resolver.Value.Resolve(id);

    private static void AssertReferenceRecord(OriginalItemReferences m, int row, int id, string name)
    {
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(row, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(6, m.RecordType);
        Assert.Equal(227, m.FieldCount);
        Assert.Equal(227, m.Fields.Count);
        Assert.Equal(id, m.Id);
        Assert.Equal(name, m.Name);
        Assert.Equal("Effects", m.Category);
        Assert.Equal("", m.Description);
        Assert.Equal("", m.LogicRaw);
        Assert.IsType<SkillLogicEmpty>(m.Logic);
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, 0), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, 0), (m.Sell.FieldIndex, m.Sell.Value));
    }

    [RequiresOriginalAssetsFact]
    public void ChunkAReferenceRecord()
    {
        AssertReferenceRecord(Chunk(1002), 30, 1002, "ChunkA");
    }

    [RequiresOriginalAssetsFact]
    public void ChunkBReferenceRecord()
    {
        AssertReferenceRecord(Chunk(1003), 31, 1003, "ChunkB");
    }

    private static void AssertProjectileRaw(OriginalItemReferences m, int inheritedSpeed, int muzzleVelocity)
    {
        var p = OriginalProjectile.Of(m.Item);
        Assert.Equal((54, 50), (p.FireDelay.FieldIndex, p.FireDelay.Value));
        Assert.Equal((94, inheritedSpeed), (p.InheritedSpeed.FieldIndex, p.InheritedSpeed.Value));
        Assert.Equal((101, muzzleVelocity), (p.MuzzleVelocity.FieldIndex, p.MuzzleVelocity.Value));
        Assert.Equal((104, 4), (p.BounceCount.FieldIndex, p.BounceCount.Value));
        Assert.Equal((108, 0), (p.ProximityRadius.FieldIndex, p.ProximityRadius.Value));
        Assert.Equal((110, -300), (p.AliveTime.FieldIndex, p.AliveTime.Value));
        Assert.True(p.AliveTime.IsNegativeSentinel);
        Assert.Equal((115, 10), (p.InactiveTime.FieldIndex, p.InactiveTime.Value));
        Assert.Equal((116, 0), (p.DamageMode.FieldIndex, p.DamageMode.Value));
        Assert.Equal((131, 0), (p.MaxLivePerPlayer.FieldIndex, p.MaxLivePerPlayer.Value));
        Assert.Equal((142, 0), (p.ExplodeItem.FieldIndex, p.ExplodeItem.Value));
    }

    [RequiresOriginalAssetsFact]
    public void ChunkAProjectileRawFields()
    {
        AssertProjectileRaw(Chunk(1002), 1250, 900);
    }

    [RequiresOriginalAssetsFact]
    public void ChunkBProjectileRawFields()
    {
        AssertProjectileRaw(Chunk(1003), 1500, 1200);
    }

    private static void AssertDamageRaws(OriginalItemReferences m)
    {
        var r = m.Item.Record;
        Assert.Equal(16, r.Int(151).Value);
        Assert.Equal(5000, r.Int(152).Value);
        Assert.Equal(3000, r.Int(153).Value);
        Assert.Equal(56, r.Int(171).Value);
        Assert.Equal(250000, r.Int(172).Value);
        // f[173] (energy-drain outer) is 0 in the pinned rows; the card's stated DrainOuter 250.0 was wrong.
        Assert.Equal(0, r.Int(173).Value);
    }

    [RequiresOriginalAssetsFact]
    public void ChunkADamageRawFields()
    {
        AssertDamageRaws(Chunk(1002));
    }

    [RequiresOriginalAssetsFact]
    public void ChunkBDamageRawFields()
    {
        AssertDamageRaws(Chunk(1003));
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(1002, "ChunkA")]
    [InlineData(1003, "ChunkB")]
    public void BlastWeaponMatchesRawDamageFields(int id, string name)
    {
        var weapon = OriginalWeaponBuilder.Weapon(Chunk(id).Item, blast: true);
        Assert.Equal(id.ToString(), weapon.Id);
        Assert.Equal(name, weapon.Name);
        Assert.Equal(5.0f, weapon.Damage);
        Assert.Equal(250.0f, weapon.ShieldDrain!.Value);
        var blast = weapon.Blast;
        Assert.NotNull(blast);
        Assert.Equal(16, blast.HullRadius);
        Assert.Equal(3.0f, blast.HullOuter);
        Assert.Equal(56, blast.DrainRadius);
        // DrainOuter derives from raw f[173], which is 0 in both pinned rows (see AssertDamageRaws).
        Assert.Equal(0.0f, blast.DrainOuter);
        Assert.True(blast.HurtsOwner);
    }

    // Incorporated from the blind test for PR 188 (valid checks only; its DrainOuter 250.0
    // expectation duplicated the card's error against raw f[173]=0 and was not incorporated).
    [RequiresOriginalAssetsFact]
    public void ChunkBListedFieldsEqualChunkAExceptIdentityAndSpeeds()
    {
        var a = Chunk(1002);
        var b = Chunk(1003);
        Assert.Equal(a.Fields.Count, b.Fields.Count);
        foreach (var i in new[] { 0, 1, 4, 5, 6, 7, 8, 15, 54, 104, 108, 110, 115, 116, 131, 142, 151, 152, 153, 171, 172, 173 })
            Assert.Equal(a.Fields[i].Value, b.Fields[i].Value);
        Assert.Equal("1002", a.Fields[2].Value);
        Assert.Equal("1003", b.Fields[2].Value);
        Assert.Equal("ChunkA", a.Fields[3].Value);
        Assert.Equal("ChunkB", b.Fields[3].Value);
        Assert.Equal("1250", a.Fields[94].Value);
        Assert.Equal("1500", b.Fields[94].Value);
        Assert.Equal("900", a.Fields[101].Value);
        Assert.Equal("1200", b.Fields[101].Value);
        // Flight values apart, the built weapons are identical, including the blast.
        var wa = OriginalWeaponBuilder.Weapon(a.Item, blast: true);
        var wb = OriginalWeaponBuilder.Weapon(b.Item, blast: true);
        Assert.Equal(wa.Damage, wb.Damage);
        Assert.Equal(wa.ShieldDrain, wb.ShieldDrain);
        Assert.Equal(wa.Blast, wb.Blast);
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(1002)]
    [InlineData(1003)]
    public void BlastFalseHasNoBlast(int id)
    {
        var weapon = OriginalWeaponBuilder.Weapon(Chunk(id).Item, blast: false);
        Assert.Null(weapon.Blast);
        Assert.Equal(5.0f, weapon.Damage);
        Assert.Equal(250.0f, weapon.ShieldDrain!.Value);
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrows()
    {
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(999999));
        Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(999999));
    }

    [Fact]
    public void WeaponNullThrows() =>
        Assert.Throws<ArgumentNullException>(() => OriginalWeaponBuilder.Weapon(null!));

    [Fact]
    public void ProjectileViewRejectsNonProjectileLayout()
    {
        var fields = Enumerable.Repeat("0", 31).ToArray();
        fields[0] = "6"; fields[1] = "v57"; fields[2] = "1"; fields[3] = "\"n\""; fields[4] = "\"c\"";
        var catalog = OriginalItemCatalog.FromRecords(RawRecordReader.Parse(string.Join(",", fields), "t.itm"));
        Assert.Throws<OriginalItemException>(() => OriginalProjectile.Of(catalog.Items[0]));
        Assert.False(OriginalProjectile.TryOf(catalog.Items[0], out var view));
        Assert.Null(view);
        Assert.Throws<OriginalItemException>(() => OriginalWeaponBuilder.Weapon(catalog.Items[0], blast: true));
    }
}
