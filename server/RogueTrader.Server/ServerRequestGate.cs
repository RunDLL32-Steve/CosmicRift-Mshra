using System.Globalization;
using RogueTrader.Persistence;
using RogueTrader.Protocol;
using RogueTrader.Trading;

namespace RogueTrader.Server;

public enum GateRejection
{
    None = 0,
    Protocol,
    UnsupportedMessage,
    InvalidQuantity,
    UnsupportedKind,
    NotDocked,
}

public sealed record GateOutcome(
    bool Accepted,
    GateRejection Rejection,
    ProtocolError ProtocolError,
    InputVerdict? InputVerdict,
    TransactionResult? Transaction)
{
    public bool IsRejected => !Accepted;
}

public sealed class ServerRequestGate
{
    private readonly AuthoritativeSession _session;
    private readonly ServerEconomy _economy;
    private readonly StationDirectory _stations;

    public ServerRequestGate(AuthoritativeSession session, ServerEconomy economy, StationDirectory stations)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(economy);
        ArgumentNullException.ThrowIfNull(stations);
        _session = session;
        _economy = economy;
        _stations = stations;
    }

    public async Task<GateOutcome> HandleAsync(byte[] frame, string authenticatedProfileId, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(authenticatedProfileId);
        if (!MessageCodec.TryDecode(frame, out var message, out var error))
            return new GateOutcome(false, GateRejection.Protocol, error, null, null);

        switch (message)
        {
            case PlayerInput input:
                {
                    var verdict = _session.Submit(input);
                    return new GateOutcome(true, GateRejection.None, ProtocolError.None, verdict, null);
                }
            case TransactionRequest request:
                return await HandleTransactionAsync(request, authenticatedProfileId, ct).ConfigureAwait(false);
            default:
                return new GateOutcome(false, GateRejection.UnsupportedMessage, ProtocolError.None, null, null);
        }
    }

    private async Task<GateOutcome> HandleTransactionAsync(TransactionRequest request, string authenticatedProfileId, CancellationToken ct)
    {
        if (request.Kind is not (Protocol.TransactionKind.Buy or Protocol.TransactionKind.Sell))
            return new GateOutcome(false, GateRejection.UnsupportedKind, ProtocolError.None, null, null);
        if (request.Quantity == 0 || request.Quantity > int.MaxValue)
            return new GateOutcome(false, GateRejection.InvalidQuantity, ProtocolError.None, null, null);

        var position = _session.World.Player.Position;
        var docked = _stations.Stations
            .Where(s => Docking.IsDocked(s, position.X, position.Y))
            .ToArray();
        if (docked.Length != 1)
            return new GateOutcome(false, GateRejection.NotDocked, ProtocolError.None, null, null);

        var transactionId = request.RequestId.ToString(CultureInfo.InvariantCulture);
        var result = request.Kind == Protocol.TransactionKind.Buy
            ? await _economy.BuyAsync(authenticatedProfileId,
                new BuyRequest(transactionId, authenticatedProfileId, docked[0].StationId, request.ItemId, (int)request.Quantity), ct).ConfigureAwait(false)
            : await _economy.SellAsync(authenticatedProfileId,
                new SellRequest(transactionId, authenticatedProfileId, docked[0].StationId, request.ItemId, (int)request.Quantity), ct).ConfigureAwait(false);
        return new GateOutcome(true, GateRejection.None, ProtocolError.None, null, result);
    }
}
