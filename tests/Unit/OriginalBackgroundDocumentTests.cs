using System.Text.Json;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F066 fix: the staged <c>background.json</c> document is validated by the pure
/// <see cref="OriginalBackgroundDocument"/> parser, so a five-object staged document can be verified
/// without running the Python staging script or loading Godot textures. Fixture values mirror the
/// stage script's output shape (camelCase keys, BLO member name with .cfs, atlas png path) and the
/// pinned LIO x/y, f[10] and raw f[19]; cell/grid sizes are synthetic (the real CFS sizes are only
/// known after staging and stay unverified here).
/// </summary>
public sealed class OriginalBackgroundDocumentTests
{
    // (row, id, name, x, y, f10, group, member, f19, archive, png)
    private static readonly (int Row, int Id, string Name, int X, int Y, int F10, string Group, string Member, int F19, string Archive, string Png)[] Pinned =
    [
        (1, 2, "Planets - Jupiter", 7824, 5504, 35, "Planets", "jupiter.cfs", 0, "BLO/Planets.blo", "Planets/jupiter.png"),
        (2, 31, "Planets - Mars", 7408, 10848, 35, "Planets", "mars.cfs", -5, "BLO/Planets.blo", "Planets/mars.png"),
        (3, 32, "LNebula2", 12077, 8726, 30, "BackgroundSprites", "Lnebula2.cfs", -20, "BLO/BackgroundSprites.blo", "BackgroundSprites/Lnebula2.png"),
        (4, 33, "Planets - Moon1", 15376, 5056, 35, "Planets", "moon1.cfs", -2, "BLO/Planets.blo", "Planets/moon1.png"),
        (5, 34, "Planets - Moon0", 8688, 7168, 40, "Planets", "moon0.cfs", -7, "BLO/Planets.blo", "Planets/moon0.png"),
    ];

    private static string ObjectJson((int Row, int Id, string Name, int X, int Y, int F10, string Group, string Member, int F19, string Archive, string Png) e,
        int width = 32, int height = 24, int rowCount = 1, int columnCount = 1, int frameCount = 1) =>
        $$"""{"row":{{e.Row}},"id":{{e.Id}},"name":{{JsonSerializer.Serialize(e.Name)}},"x":{{e.X}},"y":{{e.Y}},"width":{{width}},"height":{{height}},"f10":{{e.F10}},"group":{{JsonSerializer.Serialize(e.Group)}},"member":{{JsonSerializer.Serialize(e.Member)}},"f19":{{e.F19}},"archive":{{JsonSerializer.Serialize(e.Archive)}},"png":{{JsonSerializer.Serialize(e.Png)}},"pngSha256":"{{new string('a', 64)}}","rowCount":{{rowCount}},"columnCount":{{columnCount}},"frameCount":{{frameCount}},"animationTime":0}""";

    private static string DocumentJson(IEnumerable<string> objects, int schemaVersion = OriginalBackgroundDocument.SchemaVersion,
        string canonicalCommit = OriginalBackgroundDocument.CanonicalCommit) =>
        $$"""{"schemaVersion":{{schemaVersion}},"canonicalCommit":{{JsonSerializer.Serialize(canonicalCommit)}},"objects":[{{string.Join(",", objects)}}]}""";

    private static string FiveObjectDocument() => DocumentJson(Pinned.Select(e => ObjectJson(e)));

    [Fact]
    public void FiveObjectStagedDocumentParsesInRowOrderWithPinnedRawValues()
    {
        var document = OriginalBackgroundDocument.Parse(FiveObjectDocument());
        Assert.Equal(5, document.Count);
        Assert.Equal(OriginalBackgroundDocument.SchemaVersion, document.SchemaVersionValue);
        Assert.Equal(OriginalBackgroundDocument.CanonicalCommit, document.CanonicalCommitValue);
        for (var i = 0; i < Pinned.Length; i++)
        {
            var expected = Pinned[i];
            var actual = document.Objects[i];
            Assert.Equal((expected.Row, expected.Id, expected.Name, expected.X, expected.Y, expected.F10, expected.Group,
                expected.Member, expected.F19, expected.Archive, expected.Png),
                (actual.Row, actual.Id, actual.Name, actual.X, actual.Y, actual.F10, actual.Group, actual.Member,
                    actual.F19, actual.Archive, actual.Png));
            Assert.Equal(64, actual.PngSha256.Length);
        }
    }

    [Fact]
    public void WrongSchemaOrCommitIsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson(Pinned.Select(e => ObjectJson(e)), schemaVersion: 2)));
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson(Pinned.Select(e => ObjectJson(e)), canonicalCommit: "0000000000000000000000000000000000000000")));
    }

    [Fact]
    public void EmptyObjectsAreAcceptedButMissingObjectsAreRejected()
    {
        Assert.Empty(OriginalBackgroundDocument.Parse(DocumentJson([])).Objects);
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse($$"""{"schemaVersion":1,"canonicalCommit":"{{OriginalBackgroundDocument.CanonicalCommit}}"}"""));
    }

    [Fact]
    public void OutOfOrderRowsAreRejected()
    {
        var swapped = new List<string> { ObjectJson(Pinned[1]), ObjectJson(Pinned[0]) };
        swapped.AddRange(Pinned.Skip(2).Select(e => ObjectJson(e)));
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson(swapped)));
    }

    [Fact]
    public void FrameCountAboveGridAndNonPositiveDimensionsAreRejected()
    {
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson([ObjectJson(Pinned[0], frameCount: 2)])));
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson([ObjectJson(Pinned[0], width: 0)])));
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson([ObjectJson(Pinned[0], rowCount: 0)])));
    }

    [Theory]
    [InlineData("../Planets/jupiter.png")]
    [InlineData("/Planets/jupiter.png")]
    [InlineData("Planets\\jupiter.png")]
    [InlineData("C:/Planets/jupiter.png")]
    [InlineData("")]
    public void UnsafePngPathsAreRejected(string png)
    {
        var json = ObjectJson(Pinned[0]).Replace("\"Planets/jupiter.png\"", JsonSerializer.Serialize(png));
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson([json])));
    }

    [Fact]
    public void MalformedJsonThrowsJsonException()
    {
        Assert.Throws<JsonException>(() => OriginalBackgroundDocument.Parse("{not json"));
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse("null"));
    }

    [Fact]
    public void AtlasSizeIsCellTimesGridAndHasAtlasSizeChecksIt()
    {
        var sprite = new OriginalBackgroundDocument.BackgroundObject { Width = 32, Height = 24, RowCount = 3, ColumnCount = 2, FrameCount = 6 };
        Assert.Equal((64L, 72L), sprite.AtlasSize);
        Assert.True(OriginalBackgroundDocument.HasAtlasSize(sprite, 64, 72));
        Assert.False(OriginalBackgroundDocument.HasAtlasSize(sprite, 32, 24));
        Assert.False(OriginalBackgroundDocument.HasAtlasSize(sprite, 64, 73));
    }

    [Theory]
    [InlineData("Planets/jupiter.png", true)]
    [InlineData("../jupiter.png", false)]
    [InlineData("Planets/./jupiter.png", false)]
    [InlineData("Planets//jupiter.png", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsSafeRelativePath(string? path, bool expected) =>
        Assert.Equal(expected, OriginalBackgroundDocument.IsSafeRelativePath(path));

    [Fact]
    public void DrawRectsUseRawPositionAndFirstAtlasCell()
    {
        var document = OriginalBackgroundDocument.Parse(DocumentJson([ObjectJson(Pinned[0], width: 32, height: 24)]));

        Assert.Equal((7824, 5504, 32, 24), document.Objects[0].Destination);
        Assert.Equal((0, 0, 32, 24), document.Objects[0].FirstFrameSource);
    }

    [Fact]
    public void VisibleIndicesReturnsOverlappingObjectsInRowOrder()
    {
        var document = OriginalBackgroundDocument.Parse(FiveObjectDocument());

        // All five default cells (32x24) at their pinned positions.
        Assert.Equal([0, 1, 2, 3, 4], OriginalBackgroundDocument.VisibleIndices(document.Objects, 7000, 5000, 20000, 7000));
        // Only Jupiter's cell.
        Assert.Equal([0], OriginalBackgroundDocument.VisibleIndices(document.Objects, 7824, 5504, 32, 24));
        // One pixel of overlap with Jupiter counts; an empty view counts nothing.
        Assert.Equal([0], OriginalBackgroundDocument.VisibleIndices(document.Objects, 7855, 5504, 10, 24));
        Assert.Empty(OriginalBackgroundDocument.VisibleIndices(document.Objects, 0, 0, 0, 0));
    }

    [Fact]
    public void VisibleIndicesExcludesViewsTouchingOnlyAnEdge()
    {
        var document = OriginalBackgroundDocument.Parse(DocumentJson([ObjectJson(Pinned[0], width: 32, height: 24)]));

        // Jupiter spans x 7824..7856, y 5504..5528; touching either edge is not overlap.
        Assert.Empty(OriginalBackgroundDocument.VisibleIndices(document.Objects, 7856, 5504, 10, 24));
        Assert.Empty(OriginalBackgroundDocument.VisibleIndices(document.Objects, 7824, 5528, 32, 10));
        Assert.Empty(OriginalBackgroundDocument.VisibleIndices(document.Objects, 7792, 5504, 32, 24));
    }
}
