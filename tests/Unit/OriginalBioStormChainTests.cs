using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F197-F200 raw-record pin only: BioStorm-Blast 3012 (row 127), BioStorm Missiles 2013 (row 128),
/// BioCloud-Child-LT2 1064 (row 129) and BioCloud-Child-RT2 1066 (row 130) in ITM/Rogue_mp.itm v57,
/// through the existing unmodified <see cref="OriginalItemCatalog"/>. Values are raw and unscaled;
/// no field meaning, burst, firing, shop or persistence behaviour is asserted.
/// Asset tests are Skipped, never passed, without the pinned assets.
/// </summary>
public sealed class OriginalBioStormChainTests
{
    private static readonly Lazy<OriginalItemCatalog> Catalog = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static OriginalItem Item(int id) => Catalog.Value.ById(id);
    private static int F(OriginalItem item, int index) => item.Record.Int(index).Value;
    private static string V(OriginalItem item, int index) => item.Record.Value(index);

    private static void AssertCommon(int id, int row, int type, int fields, string name, string category, string logic,
        string description, int mass, int buy, int f13, int sell)
    {
        var item = Item(id);
        Assert.Equal("ITM/Rogue_mp.itm", item.Record.SourceFile);
        Assert.Equal(row, item.RowNumber);
        Assert.Equal("v57", item.Record.VersionToken);
        Assert.Equal(type, item.RecordType);
        Assert.Equal(id, item.Id);
        Assert.Equal(fields, item.Record.FieldCount);
        Assert.Equal(name, item.Name);
        Assert.Equal(category, item.Category);
        Assert.Equal(logic, V(item, 5));
        Assert.Equal(description, V(item, 6));
        Assert.Equal(mass, item.Mass.Value);
        Assert.Equal(buy, item.Buy.Value);
        Assert.Equal(f13, F(item, 13));
        Assert.Equal(sell, item.Sell.Value);
        Assert.Equal(sell < 0, item.Sell.IsNegativeSentinel);
        Assert.Equal(44800, F(item, 17));
        Assert.Equal(1, F(item, 18));
        Assert.Equal(0, F(item, 20));
    }

    [RequiresOriginalAssetsFact]
    public void Row127_BioStormBlast3012()
    {
        AssertCommon(3012, 127, 8, 133, "BioStorm-Blast", "Child Effects", "", "BioStorm Missile.", 1000, 0, 0, 0);
        var item = Item(3012);
        Assert.Equal(3008, F(item, 31));
        Assert.Equal((150, 150, -1), (F(item, 54), F(item, 55), F(item, 56)));
        Assert.Equal(150, F(item, 66));
        Assert.Equal((1, 1), (F(item, 86), F(item, 87)));
        Assert.Equal("WeaponSounds", V(item, 93));
        Assert.Equal("missile1", V(item, 94));
        // Burst table f[97..132]: six (id, 0, 0, 0, angle, 0) entries at stride 6.
        (int Id, int Angle)[] burst = [(1059, -5), (1062, -10), (1066, -15), (1058, 5), (1061, 10), (1064, 15)];
        foreach (var (index, entry) in burst.Select((entry, i) => (97 + 6 * i, entry)))
        {
            Assert.Equal(entry.Id, F(item, index));
            Assert.Equal([0, 0, 0], Enumerable.Range(index + 1, 3).Select(i => F(item, i)).ToArray());
            Assert.Equal(entry.Angle, F(item, index + 4));
            Assert.Equal(0, F(item, index + 5));
        }
    }

    [RequiresOriginalAssetsFact]
    public void Row128_BioStormMissiles2013()
    {
        AssertCommon(2013, 128, 4, 31, "BioStorm Missiles", "Ammo-Rocket/Missile", "", "Missiles for the Bio Missile Storm...", 0, 90, -4, 65);
        // 31 fields: no f[31] or beyond; the only non-zero numeric fields in f[0..30] are exactly these.
        var nonZero = new Dictionary<int, int>();
        for (var i = 0; i < 31; i++)
            if (int.TryParse(V(Item(2013), i), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) && value != 0)
                nonZero[i] = value;
        Assert.Equal(new Dictionary<int, int> { [0] = 4, [2] = 2013, [8] = 90, [13] = -4, [15] = 65, [17] = 44800, [18] = 1 }, nonZero);
    }

    private static void AssertBioCloudShared(OriginalItem item)
    {
        Assert.Equal((2, 1), (F(item, 11), F(item, 12)));
        Assert.Equal((150, 150, -1), (F(item, 54), F(item, 55), F(item, 56)));
        Assert.Equal(400, F(item, 66));
        Assert.Equal((1, 1), (F(item, 86), F(item, 87)));
        Assert.Equal((10000, 1200), (F(item, 93), F(item, 94)));
        Assert.Equal((-5, 5, 2000), (F(item, 99), F(item, 100), F(item, 101)));
        Assert.Equal((1000, 1000, 1000), (F(item, 103), F(item, 105), F(item, 106)));
        Assert.Equal((40, -550, 50, 240), (F(item, 108), F(item, 110), F(item, 111), F(item, 112)));
        Assert.Equal(15, F(item, 115));
        Assert.Equal((8, 72, 300), (F(item, 119), F(item, 120), F(item, 121)));
        Assert.Equal((20, 50), (F(item, 123), F(item, 125)));
        Assert.Equal(50, F(item, 129));
        Assert.Equal(-1, F(item, 141));
        Assert.Equal((56, 1), (F(item, 146), F(item, 148)));
        Assert.Equal((56, 10000, 3000), (F(item, 155), F(item, 156), F(item, 157)));
        Assert.Equal((56, 350000, 2), (F(item, 171), F(item, 172), F(item, 174)));
        Assert.Equal((24, 1), (F(item, 177), F(item, 178)));
        Assert.Equal("WeaponEffects", V(item, 183));
        Assert.Equal("BioMissileSmall", V(item, 184));
        Assert.Equal((30, -5), (F(item, 187), F(item, 189)));
        Assert.Equal("ExplosionEffects", V(item, 199));
        Assert.Equal("contrail3", V(item, 200));
        Assert.Equal((90, -5, -5, 50), (F(item, 203), F(item, 204), F(item, 205), F(item, 206)));
        Assert.Equal("ExplosionEffects", V(item, 207));
        Assert.Equal("bombhit2b", V(item, 208));
        Assert.Equal((100, -1, 30), (F(item, 209), F(item, 210), F(item, 211)));
        Assert.Equal(80, F(item, 214));
        Assert.Equal("WeaponSounds", V(item, 215));
        Assert.Equal("missile1", V(item, 216));
        Assert.Equal(4, F(item, 217));
        Assert.Equal("WeaponSounds", V(item, 219));
        Assert.Equal("Explode1", V(item, 220));
        Assert.Equal(3, F(item, 221));
    }

    [RequiresOriginalAssetsFact]
    public void Row129_BioCloudChildLT21064()
    {
        AssertCommon(1064, 129, 6, 227, "BioCloud-Child-LT2", "ChildProjectiles", "", "", 1000, 0, -1, -1);
        AssertBioCloudShared(Item(1064));
        Assert.Equal((0, -100, 15), (F(Item(1064), 30), F(Item(1064), 113), F(Item(1064), 114)));
    }

    [RequiresOriginalAssetsFact]
    public void Row130_BioCloudChildRT21066()
    {
        AssertCommon(1066, 130, 6, 227, "BioCloud-Child-RT2", "ChildProjectiles", "", "", 1000, 0, -1, -1);
        AssertBioCloudShared(Item(1066));
        Assert.Equal((50, 100, -15), (F(Item(1066), 30), F(Item(1066), 113), F(Item(1066), 114)));
    }
}
