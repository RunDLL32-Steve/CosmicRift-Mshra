using RogueTrader.GameData;
using RogueTrader.Protocol;
using RogueTrader.Simulation;

namespace RogueTrader.Prediction;

/// <summary>
/// NEW/provisional client-side driver over <see cref="ShipPredictor"/>. Decouples local
/// input issue from snapshot intake: no clock, cadence gate, socket or rendering state.
/// All motion and reconciliation rules live in the predictor; this type only forwards.
/// </summary>
public sealed class PredictionDriver
{
    private readonly ShipPredictor _predictor;

    public PredictionDriver(GameCatalog catalog, uint controlledEntityId, WorldSnapshot initialSnapshot, int maxPending,
        SectorMap? map = null) => _predictor = new ShipPredictor(catalog, controlledEntityId, initialSnapshot, maxPending, map);

    public EntityState Ship => _predictor.Ship;
    public uint PredictedTick => _predictor.PredictedTick;
    public uint LastAcceptedServerTick => _predictor.LastAcceptedServerTick;
    public uint LastAcknowledgedSequence => _predictor.LastAcknowledgedSequence;
    public uint LastIssuedSequence => _predictor.LastIssuedSequence;
    public int PendingCount => _predictor.PendingCount;
    public uint ControlledEntityId => _predictor.ControlledEntityId;
    public int MaxPending => _predictor.MaxPending;

    public bool TryIssueLocalTick(float thrust, float turn, InputFlags flags, out PlayerInput? input) =>
        _predictor.TryPredict(thrust, turn, flags, out input);

    public ReconciliationVerdict OnSnapshot(WorldSnapshot snapshot) => _predictor.Reconcile(snapshot);
}
