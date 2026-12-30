using System.Text;

namespace RogueTrader.Simulation.Replay;

/// <summary>A state digest taken after the given tick completed.</summary>
public readonly record struct StateCheckpoint(long Tick, ulong Hash);

/// <summary>
/// Everything needed to reproduce a run on the same catalog: the player input for every tick (tick N is
/// <c>Inputs[N-1]</c>) plus periodic state digests and the final digest. The catalog itself is not embedded;
/// the caller must replay against the same game data.
/// </summary>
public sealed class SimulationRecording
{
    /// <summary>
    /// Version 8 adds the full-precision strafe axis after the turn axis, so an input takes 14 bytes instead of 10. Version 7 added firing the defensive weapon as bit 5 of the input flag byte; version 6 added firing a missile as bit 4, version 5 firing a bomb as bit 3, version 4 laying a space mine as bit 2 and version 3 the
    /// Shift boost as bit 1. Version 2 (mine flag 0 or 1) to version 7 recordings still read, with no strafe.
    /// </summary>
    public const int FormatVersion = 8;
    private const int DefenseFormatVersion = 7;
    private const int MissileFormatVersion = 6;
    private const int BombFormatVersion = 5;
    private const int MineFormatVersion = 4;
    private const int BoostFormatVersion = 3;
    private const int PreviousFormatVersion = 2;
    // NEW/provisional: default digest cadence of once per simulated second; no original value exists.
    public const int DefaultCheckpointInterval = WorldSimulation.TickRate;
    private static readonly byte[] Magic = "RTRP"u8.ToArray();
    private const int InputBytes = 14;
    private const int InputBytesBeforeStrafe = 10;
    private const int CheckpointBytes = 16;

    public int CheckpointInterval { get; }
    public IReadOnlyList<ShipInput> Inputs { get; }
    public IReadOnlyList<StateCheckpoint> Checkpoints { get; }
    public ulong FinalHash { get; }
    public long TickCount => Inputs.Count;

    public SimulationRecording(int checkpointInterval, IEnumerable<ShipInput> inputs,
        IEnumerable<StateCheckpoint> checkpoints, ulong finalHash)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(checkpoints);
        if (checkpointInterval < 1)
            throw new ArgumentOutOfRangeException(nameof(checkpointInterval));
        CheckpointInterval = checkpointInterval;
        Inputs = Array.AsReadOnly(inputs.ToArray());
        Checkpoints = Array.AsReadOnly(checkpoints.ToArray());
        FinalHash = finalHash;
    }

    public byte[] ToBytes()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(Magic);
            writer.Write((ushort)FormatVersion);
            writer.Write((ushort)WorldSimulation.TickRate);
            writer.Write(CheckpointInterval);
            writer.Write(Inputs.Count);
            foreach (var input in Inputs)
            {
                writer.Write(input.Thrust);
                writer.Write(input.Turn);
                writer.Write(input.Strafe);
                writer.Write(input.Fire ? (byte)1 : (byte)0);
                // Flag byte: bit 0 mining, bit 1 Shift boost (version 3), bit 2 lay a space mine (version 4), bit 3 bomb (version 5), bit 4 missile (version 6), bit 5 defensive weapon (version 7).
                writer.Write((byte)((input.Mine ? 1 : 0) | (input.Hyper ? 2 : 0) | (input.LayMine ? 4 : 0) | (input.Bomb ? 8 : 0) | (input.Missile ? 16 : 0) | (input.Defense ? 32 : 0)));
            }
            writer.Write(Checkpoints.Count);
            foreach (var checkpoint in Checkpoints)
            {
                writer.Write(checkpoint.Tick);
                writer.Write(checkpoint.Hash);
            }
            writer.Write(FinalHash);
        }
        return stream.ToArray();
    }

    /// <exception cref="InvalidDataException">The bytes are truncated, oversized or not a version-2 to version-8 recording.</exception>
    public static SimulationRecording FromBytes(ReadOnlySpan<byte> bytes)
    {
        using var stream = new MemoryStream(bytes.ToArray(), writable: false);
        try
        {
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            if (!reader.ReadBytes(Magic.Length).AsSpan().SequenceEqual(Magic))
                throw new InvalidDataException("Not a simulation recording.");
            var version = reader.ReadUInt16();
            if (version is not (FormatVersion or DefenseFormatVersion or MissileFormatVersion or BombFormatVersion or MineFormatVersion or BoostFormatVersion or PreviousFormatVersion))
                throw new InvalidDataException("Unsupported recording version.");
            var knownFlags = version switch { FormatVersion or DefenseFormatVersion => 63, MissileFormatVersion => 31, BombFormatVersion => 15, MineFormatVersion => 7, BoostFormatVersion => 3, _ => 1 };
            if (reader.ReadUInt16() != WorldSimulation.TickRate)
                throw new InvalidDataException("Recording tick rate differs from the simulation tick rate.");
            var interval = reader.ReadInt32();
            if (interval < 1)
                throw new InvalidDataException("Invalid checkpoint interval.");
            var inputCount = reader.ReadInt32();
            RequireRemaining(stream, inputCount, version == FormatVersion ? InputBytes : InputBytesBeforeStrafe);
            var inputs = new ShipInput[inputCount];
            for (var index = 0; index < inputCount; index++)
            {
                var thrust = reader.ReadSingle();
                var turn = reader.ReadSingle();
                var strafe = version == FormatVersion ? reader.ReadSingle() : 0;
                var fire = reader.ReadByte();
                if (fire > 1)
                    throw new InvalidDataException("Invalid fire flag.");
                var mine = reader.ReadByte();
                if ((mine & ~knownFlags) != 0) throw new InvalidDataException("Invalid mine flag.");
                inputs[index] = new ShipInput(thrust, turn, fire == 1, (mine & 1) != 0, (mine & 2) != 0, (mine & 4) != 0, (mine & 8) != 0, (mine & 16) != 0, (mine & 32) != 0, strafe);
            }
            var checkpointCount = reader.ReadInt32();
            RequireRemaining(stream, checkpointCount, CheckpointBytes);
            var checkpoints = new StateCheckpoint[checkpointCount];
            for (var index = 0; index < checkpointCount; index++)
                checkpoints[index] = new StateCheckpoint(reader.ReadInt64(), reader.ReadUInt64());
            var finalHash = reader.ReadUInt64();
            if (stream.Position != stream.Length)
                throw new InvalidDataException("Trailing bytes after recording.");
            return new SimulationRecording(interval, inputs, checkpoints, finalHash);
        }
        catch (EndOfStreamException exception)
        {
            throw new InvalidDataException("Truncated recording.", exception);
        }
    }

    private static void RequireRemaining(MemoryStream stream, int count, int bytesEach)
    {
        if (count < 0 || (stream.Length - stream.Position) / bytesEach < count)
            throw new InvalidDataException("Recording count exceeds the available data.");
    }
}

