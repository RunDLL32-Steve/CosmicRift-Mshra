using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class ResourcesRawBuySellTests
{
    private static StationDefinition Build() =>
        OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);

    [RequiresOriginalAssetsFact]
    public void FirstSixGoods_PreserveRawBuySellAndRemainUnpriced()
    {
        var goods = Build().Goods.Take(6).ToArray();
        // (Id, Name, UnitWeight/mass f[7], RawBuy f[8], RawSell f[15])
        var expected = new[]
        {
            ("2003", "Tellerium", 50000L, 0L, 0L),
            ("2004", "Refined Tellerium", 25000L, 0L, -1L),
            ("2005", "Krandazite", 100000L, 0L, 0L),
            ("2006", "Refined Krandazite", 50000L, 0L, -1L),
            ("2008", "Wreckage", 200000L, 0L, 0L),
            ("2019", "Iron Ore", 100000L, 0L, 0L),
        };
        Assert.Equal(expected, goods.Select(g => (g.Id, g.Name, g.UnitWeight, g.RawBuy, g.RawSell)));
        Assert.All(goods, g => Assert.Null(g.Buy));
        Assert.All(goods, g => Assert.Null(g.Sell));
    }

    [RequiresOriginalAssetsFact]
    public void RefinedRawSellMinusOne_DistinctFromRawSellZero()
    {
        var goods = Build().Goods.ToDictionary(g => g.Id);
        Assert.Equal(-1L, goods["2004"].RawSell);
        Assert.Equal(-1L, goods["2006"].RawSell);
        Assert.Equal(0L, goods["2003"].RawSell);
        Assert.Equal(0L, goods["2005"].RawSell);
        Assert.Equal(0L, goods["2008"].RawSell);
        Assert.Equal(0L, goods["2019"].RawSell);
        Assert.Null(goods["2004"].Sell);
        Assert.Null(goods["2006"].Sell);
    }

    [RequiresOriginalAssetsFact]
    public void Goods_FileOrder_SixFirstAlloySeventh()
    {
        var goods = Build().Goods;
        Assert.Equal(7, goods.Count);
        Assert.Equal(new[] { "2003", "2004", "2005", "2006", "2008", "2019", "2020" }, goods.Select(g => g.Id));
        Assert.Equal("Alloy", goods[6].Name);
        Assert.Equal(75000L, goods[6].UnitWeight);
        Assert.Equal((0L, 0L), (goods[6].RawBuy, goods[6].RawSell));
        Assert.Null(goods[6].Buy);
        Assert.Null(goods[6].Sell);
    }
}
