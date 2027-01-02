using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind320By7b9ac4a12
{
    [RequiresOriginalAssetsFact]
    public void FieldIndicesAreContiguousFor1021()
    {
        var c = OriginalItemReferenceResolver.Load(OriginalAssets.Root!).Resolve(1021);
        Assert.Equal(Enumerable.Range(0, 227), c.Fields.Select(f => f.Index));
        Assert.Equal(Enumerable.Range(0, 227).Select(i => c.Fields[i].Index).ToList(), c.Fields.Select(f => f.Index).ToList());
    }

    [RequiresOriginalAssetsFact]
    public void NegativeIdThrowsKeyNotFound()
    {
        var resolver = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        var ex = Assert.Throws<KeyNotFoundException>(() => resolver.Resolve(-1));
        Assert.Equal("No original item with id -1.", ex.Message);
    }

    [RequiresOriginalAssetsFact]
    public void FreshLoadResolves1023Independently()
    {
        var c = OriginalItemReferenceResolver.Load(OriginalAssets.Root!).Resolve(1023);
        Assert.Equal((79, 1023, "ClusterRocketRightB"), (c.RowNumber, c.Id, c.Name));
        Assert.Equal("-1", c.Fields[13].Value);
        Assert.Equal("-1", c.Fields[15].Value);
    }
}
