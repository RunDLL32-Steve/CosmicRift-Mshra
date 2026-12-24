using RogueTrader.GameData;

namespace RogueTrader.Simulation;

public sealed partial class WorldSimulation
{
    /// <summary>Pile id of the record that fired ammunition leaves in <see cref="Pickups"/>.</summary>
    public const string AmmoUsePileId = "ammo";

    /// <summary>NEW: rounds fired within one second are recorded together, so sustained fire saves once a second and not once a shot.</summary>
    private const int AmmoRecordIntervalTicks = TickRate;

    private readonly SortedDictionary<string, int> _ammoUsed = new(StringComparer.Ordinal);
    private long _ammoRecordTick;

    /// <summary>Rounds that have left the hold but are not in <see cref="Pickups"/> yet, by item.</summary>
    public IReadOnlyDictionary<string, int> UnrecordedAmmo => _ammoUsed;

    /// <summary>
    /// Takes one shot's ammunition out of the hold. Returns false, changing nothing, when the hold has too little: the gun then
    /// does not fire (the emulator's <c>handlePlayerUpdate</c> refuses a shot whose <c>-ammoUsedPerShot</c> the inventory cannot pay).
    /// </summary>
    private bool TryUseAmmo(WeaponAmmo ammo)
    {
        if (!Cargo.TryRemove(ammo.ItemId, ammo.PerShot)) return false;
        if (_ammoUsed.Count == 0) _ammoRecordTick = TickNumber + AmmoRecordIntervalTicks;
        _ammoUsed[ammo.ItemId] = _ammoUsed.GetValueOrDefault(ammo.ItemId) + ammo.PerShot;
        return true;
    }

    /// <summary>
    /// Records the rounds fired since the last record as one negative pickup per item, so the profile is charged through the same
    /// saved queue as a laid mine. The world does this once a second while rounds are being fired. A host must also call it before
    /// it saves the sector or rebuilds the hold from the profile, or the rounds fired since would come back.
    /// </summary>
    public void RecordAmmoUse()
    {
        foreach (var (item, quantity) in _ammoUsed)
            _pickups.Add(new CargoPickup(_pickups.Count, AmmoUsePileId, item, -quantity, TickNumber));
        _ammoUsed.Clear();
    }
}
