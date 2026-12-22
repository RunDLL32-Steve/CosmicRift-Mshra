using System.Numerics;

namespace RogueTrader.Simulation;

public sealed partial class WorldSimulation
{
    /// <summary>The first tick on which another warp item may be used (the item's fire delay after the last warp, RT-F054).</summary>
    public long NextWarpTick { get; private set; }

    /// <summary>Warps the player has made in this world.</summary>
    public int Warps { get; private set; }

    /// <summary>
    /// Moves the player's ship to <paramref name="position"/> as a warp item does and charges <paramref name="energyCost"/>. The emulator's
    /// item warp uses <c>ResetFlags.ResetNone</c> (<c>handlePlayerWarp</c> -> <c>Logic_Lio.Warp</c>, bb97579), so velocity, heading, hull and
    /// shield are untouched; energy is charged by the item's own cost. Refused (false, nothing changed) for a destroyed or spectating ship, a
    /// non-finite position, or on a map a blocked or outside position. Callers decide who may warp (<c>HyperDrive</c>); the
    /// destination is the server's choice, never the client's.
    /// </summary>
    public bool WarpPlayer(Vector2 position, float energyCost, int cooldownTicks)
    {
        if (PlayerOutOfGame || !float.IsFinite(position.X) || !float.IsFinite(position.Y)) return false;
        if (!float.IsFinite(energyCost) || energyCost < 0 || cooldownTicks < 0) return false;
        if (Map is not null && Map.IsBlocked(position)) return false;
        Player.Position = position;
        RestartStillClock(); // the emulator counts a warp as movement (the 60-second dock clock)
        Player.Energy = Math.Clamp(Player.Energy - energyCost, 0, Player.Definition.Reactor.MaximumEnergy);
        NextWarpTick = TickNumber + cooldownTicks;
        Warps++;
        return true;
    }
}
