namespace RogueTrader.Protocol;

/// <summary>Server-side version handshake: a Hello at the current version must precede any PlayerInput.</summary>
public sealed class ConnectionHandshake
{
    public bool IsHandshaken { get; private set; }
    public string? ClaimedProfileId { get; private set; }

    public bool TryAcceptHello(Message? message, out ProtocolError error)
    {
        if (IsHandshaken) { error = ProtocolError.InvalidArgument; return false; }
        if (message is not Hello hello) { error = ProtocolError.InvalidArgument; return false; }
        if (hello.ProtocolVersion != ProtocolLimits.Version) { error = ProtocolError.UnsupportedVersion; return false; }
        IsHandshaken = true;
        ClaimedProfileId = hello.ProfileId;
        error = ProtocolError.None;
        return true;
    }

    public bool TryAcceptPlayerInput(Message? message, out ProtocolError error)
    {
        if (!IsHandshaken || message is not PlayerInput) { error = ProtocolError.InvalidArgument; return false; }
        error = ProtocolError.None;
        return true;
    }
}
