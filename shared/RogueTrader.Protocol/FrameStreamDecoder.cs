using System.Buffers.Binary;

namespace RogueTrader.Protocol;

/// <summary>Incrementally decodes length-prefixed frames from arbitrary byte chunks. Never throws on garbage.</summary>
public sealed class FrameStreamDecoder
{
    private readonly List<byte> _buffer = new();

    public bool Feed(ReadOnlySpan<byte> chunk, out IReadOnlyList<Message> messages, out ProtocolError error)
    {
        messages = Array.Empty<Message>();
        error = ProtocolError.None;
        _buffer.AddRange(chunk.ToArray());
        var decoded = new List<Message>();
        while (_buffer.Count >= ProtocolLimits.HeaderBytes)
        {
            var declared = BinaryPrimitives.ReadUInt32LittleEndian(_buffer.ToArray()[2..]);
            if (declared > ProtocolLimits.MaxPayloadBytes)
            {
                _buffer.Clear();
                messages = decoded;
                error = ProtocolError.PayloadTooLarge;
                return false;
            }
            var frameLength = ProtocolLimits.HeaderBytes + (int)declared;
            if (_buffer.Count < frameLength) break;
            var frame = _buffer.GetRange(0, frameLength).ToArray();
            _buffer.RemoveRange(0, frameLength);
            if (!MessageCodec.TryDecode(frame, out var message, out var decodeError))
            {
                _buffer.Clear();
                messages = decoded;
                error = decodeError;
                return false;
            }
            decoded.Add(message!);
        }
        messages = decoded;
        return error == ProtocolError.None;
    }
}
