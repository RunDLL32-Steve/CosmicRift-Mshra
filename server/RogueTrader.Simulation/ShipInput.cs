namespace RogueTrader.Simulation;

/// <param name="Thrust">Signed thrust in [-1, 1]; negative is reverse.</param>
/// <param name="Turn">Signed rotation in [-1, 1]; positive is clockwise in screen coordinates.</param>
/// <param name="Mine">Mining: extract from an asteroid in range (queue M3), not a space mine.</param>
/// <param name="Hyper">Shift held: thrust uses the hull's boost (<see cref="RogueTrader.GameData.ShipHyper"/>) and pays energy for it.</param>
/// <param name="LayMine">Drop a space mine from the hold (RT-F038), if the ship carries one and may lay another now.</param>
/// <param name="Bomb">Fire the bomb projector in the ship's bomb slot, if it carries one.</param>
/// <param name="Missile">Fire the launcher in the ship's missile slot, if it carries one.</param>
/// <param name="Defense">Fire the weapon in the ship's defensive slot, if it carries one.</param>
/// <param name="Strafe">Signed lateral thrust in [-1, 1]; negative is left, positive is right.</param>
public readonly record struct ShipInput(float Thrust, float Turn, bool Fire, bool Mine = false, bool Hyper = false, bool LayMine = false, bool Bomb = false, bool Missile = false, bool Defense = false, float Strafe = 0);

