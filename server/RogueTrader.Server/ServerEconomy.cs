using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.Server;

/// <summary>
/// Server-side economy entry point: the eight station operations of <see cref="TradingService"/>, bound to the authoritative
/// session. The docking check always uses the controlled ship's position from <see cref="WorldSimulation.Player"/> read at call
/// time, so no caller can claim a position, price, balance or inventory; identity, idempotency, wallet, inventory and cargo
/// capacity stay with the transaction processor, and the request is passed through unchanged.
/// </summary>
public sealed class ServerEconomy
{
    private readonly TradingService _trading;
    private readonly AuthoritativeSession _session;

    public ServerEconomy(ITransactionProcessor processor, StationDirectory stations, AuthoritativeSession session)
    {
        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(stations);
        ArgumentNullException.ThrowIfNull(session);
        _trading = new TradingService(processor, stations);
        _session = session;
    }

    public Task<TransactionResult> BuyAsync(string authenticatedProfileId, BuyRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(authenticatedProfileId);
        ArgumentNullException.ThrowIfNull(request);
        var position = _session.World.Player.Position;
        return _trading.BuyAsync(authenticatedProfileId, position.X, position.Y, request, ct);
    }

    public Task<TransactionResult> SellAsync(string authenticatedProfileId, SellRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(authenticatedProfileId);
        ArgumentNullException.ThrowIfNull(request);
        var position = _session.World.Player.Position;
        return _trading.SellAsync(authenticatedProfileId, position.X, position.Y, request, ct);
    }

    public Task<TransactionResult> RepairAsync(string authenticatedProfileId, RepairRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(authenticatedProfileId);
        ArgumentNullException.ThrowIfNull(request);
        var position = _session.World.Player.Position;
        return _trading.RepairAsync(authenticatedProfileId, position.X, position.Y, request, ct);
    }

    public Task<TransactionResult> RefineAsync(string authenticatedProfileId, RefineRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(authenticatedProfileId);
        ArgumentNullException.ThrowIfNull(request);
        var position = _session.World.Player.Position;
        return _trading.RefineAsync(authenticatedProfileId, position.X, position.Y, request, ct);
    }

    public Task<TransactionResult> ProduceAsync(string authenticatedProfileId, ProduceRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(authenticatedProfileId);
        ArgumentNullException.ThrowIfNull(request);
        var position = _session.World.Player.Position;
        return _trading.ProduceAsync(authenticatedProfileId, position.X, position.Y, request, ct);
    }

    public Task<TransactionResult> BuyUpgradeAsync(string authenticatedProfileId, BuyUpgradeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(authenticatedProfileId);
        ArgumentNullException.ThrowIfNull(request);
        var position = _session.World.Player.Position;
        return _trading.BuyUpgradeAsync(authenticatedProfileId, position.X, position.Y, request, ct);
    }

    public Task<TransactionResult> SellUpgradeAsync(string authenticatedProfileId, SellUpgradeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(authenticatedProfileId);
        ArgumentNullException.ThrowIfNull(request);
        var position = _session.World.Player.Position;
        return _trading.SellUpgradeAsync(authenticatedProfileId, position.X, position.Y, request, ct);
    }

    public Task<TransactionResult> BuyShipAsync(string authenticatedProfileId, BuyShipRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(authenticatedProfileId);
        ArgumentNullException.ThrowIfNull(request);
        var position = _session.World.Player.Position;
        return _trading.BuyShipAsync(authenticatedProfileId, position.X, position.Y, request, ct);
    }
}
