using System.Buffers.Binary;
using RogueTrader.Protocol;

namespace RogueTrader.UnitTests;

public class ProtocolFramingTests
{
    private static Message[] AllSix() => new Message[]
    {
        new PlayerInput(1, 2, 3, 0.5f, -0.5f, InputFlags.Fire),
        new WorldSnapshot(9, 4, new[] { new EntityState(1, EntityKind.Ship, 0, 0, 0, 0, 0, 100, 0, 0) }),
        new TransactionRequest(5, TransactionKind.Buy, "item", 2),
        new TransactionResponse(5, TransactionStatus.Accepted, 0, 100),
        new Hello(ProtocolLimits.Version, "player-1"),
        new HelloAccepted(ProtocolLimits.Version),
    };

    [Fact] public void VersionIsThree() => Assert.Equal(3, ProtocolLimits.Version);
    [Fact] public void MaxProfileIdBytesIs64() => Assert.Equal(64, ProtocolLimits.MaxProfileIdBytes);

    [Fact]
    public void AllSixRoundTrip()
    {
        foreach (var m in AllSix())
        {
            var bytes = MessageCodec.Encode(m);
            Assert.True(MessageCodec.TryDecode(bytes, out var back, out var e));
            Assert.Equal(ProtocolError.None, e);
            Assert.Equal(m, back);
            var d = new FrameStreamDecoder();
            Assert.True(d.Feed(bytes, out var msgs, out var fe));
            Assert.Single(msgs); Assert.Equal(m, msgs[0]);
        }
    }

    [Fact]
    public void SplitFrameAcrossFeeds()
    {
        var bytes = MessageCodec.Encode(new Hello(3, "abc"));
        var d = new FrameStreamDecoder();
        for (var i = 0; i < bytes.Length - 1; i++)
        {
            Assert.True(d.Feed(bytes.AsSpan(i, 1), out var m, out var e));
            Assert.Empty(m); Assert.Equal(ProtocolError.None, e);
        }
        Assert.True(d.Feed(bytes.AsSpan(bytes.Length - 1), out var last, out _));
        Assert.Single(last); Assert.Equal(new Hello(3, "abc"), last[0]);
    }

    [Fact]
    public void CoalescedFramesAndEmptyFeed()
    {
        var bytes = MessageCodec.Encode(new PlayerInput(1, 1, 0, 0, 0, InputFlags.None))
            .Concat(MessageCodec.Encode(new HelloAccepted(3))).ToArray();
        var d = new FrameStreamDecoder();
        Assert.True(d.Feed(ReadOnlySpan<byte>.Empty, out var empty, out _)); Assert.Empty(empty);
        Assert.True(d.Feed(bytes, out var msgs, out _));
        Assert.Equal(2, msgs.Count);
    }

    [Fact]
    public void PartialHeaderBuffers()
    {
        var bytes = MessageCodec.Encode(new HelloAccepted(3));
        var d = new FrameStreamDecoder();
        Assert.True(d.Feed(bytes.AsSpan(0, 3), out var m, out _)); Assert.Empty(m);
    }

    [Fact]
    public void OversizeHeaderRejectedBeforePayload()
    {
        var header = new byte[ProtocolLimits.HeaderBytes];
        header[0] = 3; header[1] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(2), ProtocolLimits.MaxPayloadBytes + 1);
        var d = new FrameStreamDecoder();
        Assert.False(d.Feed(header, out var m, out var e));
        Assert.Equal(ProtocolError.PayloadTooLarge, e); Assert.Empty(m);
        // Recoverable
        Assert.True(d.Feed(MessageCodec.Encode(new HelloAccepted(3)), out var ok, out _));
        Assert.Single(ok);
    }

    [Fact]
    public void GarbageBytesNeverThrowAndErrorDiscardsBuffer()
    {
        var d = new FrameStreamDecoder();
        var garbage = new byte[] { 99, 99, 1, 0, 0, 0, 42, 43 }; // bad version frame
        Assert.False(d.Feed(garbage, out var m, out var e));
        Assert.Equal(ProtocolError.UnsupportedVersion, e); Assert.Empty(m);
        Assert.True(d.Feed(MessageCodec.Encode(new HelloAccepted(3)), out var ok, out _));
        Assert.Single(ok);
    }

    [Fact]
    public void GoodFrameBeforeBadFrameReturnedWithError()
    {
        var good = MessageCodec.Encode(new HelloAccepted(3));
        var bad = (byte[])good.Clone(); bad[0] = 2;
        var d = new FrameStreamDecoder();
        Assert.False(d.Feed(good.Concat(bad).ToArray(), out var m, out var e));
        Assert.Single(m); Assert.Equal(ProtocolError.UnsupportedVersion, e);
    }

    [Fact]
    public void HelloRejectsEmptyAndTooLongProfile()
    {
        Assert.False(MessageCodec.TryEncode(new Hello(3, ""), new byte[128], out _, out var e1));
        Assert.Equal(ProtocolError.InvalidString, e1);
        Assert.False(MessageCodec.TryEncode(new Hello(3, new string('a', 65)), new byte[128], out _, out var e2));
        Assert.Equal(ProtocolError.StringTooLong, e2);
    }

    [Fact]
    public void VersionTwoFrameRejected()
    {
        var bytes = MessageCodec.Encode(new HelloAccepted(3)); bytes[0] = 2;
        Assert.False(MessageCodec.TryDecode(bytes, out _, out var e));
        Assert.Equal(ProtocolError.UnsupportedVersion, e);
    }

    private static PlayerInput Input() => new(1, 1, 0, 0, 0, InputFlags.None);

    [Fact]
    public void HandshakeAcceptsHelloThenPlayerInput()
    {
        var h = new ConnectionHandshake();
        Assert.False(h.IsHandshaken); Assert.Null(h.ClaimedProfileId);
        Assert.True(h.TryAcceptHello(new Hello(3, "p1"), out var e)); Assert.Equal(ProtocolError.None, e);
        Assert.True(h.IsHandshaken); Assert.Equal("p1", h.ClaimedProfileId);
        Assert.True(h.TryAcceptPlayerInput(Input(), out _));
    }

    [Fact]
    public void HandshakeRejectsVersionMismatchAndNonHelloAndNull()
    {
        var h = new ConnectionHandshake();
        Assert.False(h.TryAcceptHello(new Hello(2, "p"), out var e1)); Assert.Equal(ProtocolError.UnsupportedVersion, e1);
        Assert.False(h.TryAcceptHello(Input(), out var e2)); Assert.Equal(ProtocolError.InvalidArgument, e2);
        Assert.False(h.TryAcceptHello(null, out var e3)); Assert.Equal(ProtocolError.InvalidArgument, e3);
        Assert.False(h.IsHandshaken); Assert.Null(h.ClaimedProfileId);
    }

    [Fact]
    public void SecondHelloRejectedStateUnchanged()
    {
        var h = new ConnectionHandshake();
        Assert.True(h.TryAcceptHello(new Hello(3, "first"), out _));
        Assert.False(h.TryAcceptHello(new Hello(3, "second"), out var e));
        Assert.Equal(ProtocolError.InvalidArgument, e);
        Assert.True(h.IsHandshaken); Assert.Equal("first", h.ClaimedProfileId);
    }

    [Fact]
    public void PlayerInputBeforeHandshakeRejectedAndOtherMessagesRejectedAfter()
    {
        var h = new ConnectionHandshake();
        Assert.False(h.TryAcceptPlayerInput(Input(), out var e1)); Assert.Equal(ProtocolError.InvalidArgument, e1);
        Assert.True(h.TryAcceptHello(new Hello(3, "p"), out _));
        Assert.False(h.TryAcceptPlayerInput(new HelloAccepted(3), out var e2)); Assert.Equal(ProtocolError.InvalidArgument, e2);
        Assert.False(h.TryAcceptPlayerInput(null, out var e3)); Assert.Equal(ProtocolError.InvalidArgument, e3);
    }
}
