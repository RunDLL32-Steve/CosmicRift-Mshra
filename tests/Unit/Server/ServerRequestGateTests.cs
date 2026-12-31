using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using System.Text;
using RogueTrader.Persistence;
using RogueTrader.Protocol;
using RogueTrader.Server;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;
using TransactionStatus = RogueTrader.Persistence.TransactionStatus;
using TransactionKind = RogueTrader.Protocol.TransactionKind;

namespace RogueTrader.UnitTests.Server;

public sealed class ServerRequestGateTests
{
    private const float DockRadius = 30f;
    private const long Wallet = 1000;

    private sealed class Rig
    {
        public required TransactionProcessor Proc { get; init; }
        public required AuthoritativeSession Session { get; init; }
        public required ServerRequestGate Gate { get; init; }
        public PlayerProfile Snapshot => Proc.GetSnapshot(Fx.ProfileId)!;

        public static async Task<Rig> CreateAsync(bool openProfile = true, IEnumerable<(string Item, int Qty)>? held = null, bool twoStations = false)
        {
            var options = new PersistenceOptions();
            var repo = new InMemoryProfileRepository(options);
            var initial = PlayerProfile.CreateNew(Fx.ProfileId, Wallet, Fx.Hull);
            if (held is not null)
                initial = initial with { Inventory = ImmutableSortedDictionary.CreateRange(StringComparer.Ordinal, held.Select(i => new KeyValuePair<string, int>(i.Item, i.Qty))) };
            Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(initial)).Status);
            var proc = new TransactionProcessor(repo, new FixturePriceSource(), new FixtureCargoPolicy(), options,
                new FixedTimeProvider(new DateTimeOffset(2030, 1, 2, 3, 4, 5, TimeSpan.Zero)));
            if (openProfile) Assert.True((await proc.OpenProfileAsync(Fx.ProfileId)).Succeeded);
            var session = new AuthoritativeSession(new WorldSimulation(TestWorld.ExternalCatalog()));
            var stations = twoStations
                ? new StationDirectory([new StationSite(Fx.Station, 0f, 0f, DockRadius), new StationSite(Fx.OtherStation, 0f, 0f, DockRadius)])
                : new StationDirectory([new StationSite(Fx.Station, 0f, 0f, DockRadius)]);
            var economy = new ServerEconomy(proc, stations, session);
            return new Rig { Proc = proc, Session = session, Gate = new ServerRequestGate(session, economy, stations) };
        }
    }

    private static byte[] Enc(Message m) => MessageCodec.Encode(m);
    private static byte[] Tx(ulong id, TransactionKind kind, string item, uint qty) => Enc(new TransactionRequest(id, kind, item, qty));

    [Fact]
    public async Task TruncatedFrame_RejectedWithCodecErrorAndNoStateChange()
    {
        var rig = await Rig.CreateAsync();
        var frame = Enc(new PlayerInput(1, 1, 0, 0f, 0f, InputFlags.None));
        var outcome = await rig.Gate.HandleAsync(frame[..^1], Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Equal(ProtocolError.Truncated, outcome.ProtocolError);
        Assert.Equal(0, rig.Session.QueuedInputCount);
        Assert.Equal(Wallet, rig.Snapshot.Wallet);
    }

    [Fact]
    public async Task TrailingByte_RejectedAndCannotSmuggleField()
    {
        var rig = await Rig.CreateAsync();
        var frame = Enc(new TransactionRequest(1, TransactionKind.Buy, Fx.OreA, 1)).Concat<byte>([0xFF]).ToArray();
        var outcome = await rig.Gate.HandleAsync(frame, Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Equal(ProtocolError.TrailingBytes, outcome.ProtocolError);
        Assert.Equal(Wallet, rig.Snapshot.Wallet);
        Assert.Empty(rig.Snapshot.Inventory);
    }

    [Fact]
    public async Task UnknownTypeAndUnsupportedVersion_Rejected()
    {
        var rig = await Rig.CreateAsync();
        var good = Enc(new HelloAccepted(1));
        var unknown = good.ToArray(); unknown[1] = 99;
        Assert.Equal(ProtocolError.UnknownMessageType, (await rig.Gate.HandleAsync(unknown, Fx.ProfileId)).ProtocolError);
        var badVersion = good.ToArray(); badVersion[0] = 99;
        Assert.Equal(ProtocolError.UnsupportedVersion, (await rig.Gate.HandleAsync(badVersion, Fx.ProfileId)).ProtocolError);
    }

    [Theory]
    [InlineData(2)] // WorldSnapshot
    [InlineData(4)] // TransactionResponse
    [InlineData(5)] // Hello
    [InlineData(6)] // HelloAccepted
    public async Task ServerToClientAndHandshakeTypes_Rejected(byte typeByte)
    {
        var rig = await Rig.CreateAsync();
        var frame = typeByte switch
        {
            2 => Enc(new WorldSnapshot(0, 0, [])),
            4 => Enc(new TransactionResponse(1, Protocol.TransactionStatus.Accepted, 0, 1000)),
            5 => Enc(new Hello(1, Fx.ProfileId)),
            _ => Enc(new HelloAccepted(1)),
        };
        var outcome = await rig.Gate.HandleAsync(frame, Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Equal(Wallet, rig.Snapshot.Wallet);
        Assert.Equal(0, rig.Session.QueuedInputCount);
    }

    [Fact]
    public async Task ValidPlayerInput_RoutedWithVerdictPreserved()
    {
        var rig = await Rig.CreateAsync();
        var outcome = await rig.Gate.HandleAsync(Enc(new PlayerInput(1, 7, 0, 0.5f, 0f, InputFlags.None)), Fx.ProfileId);
        Assert.True(outcome.Accepted);
        Assert.Equal(InputVerdict.Accepted, outcome.InputVerdict);
        Assert.Equal(1, rig.Session.QueuedInputCount);
        var rejected = await rig.Gate.HandleAsync(Enc(new PlayerInput(1, 8, 0, 2f, 0f, InputFlags.None)), Fx.ProfileId);
        Assert.Equal(InputVerdict.OutOfRange, rejected.InputVerdict);
        Assert.Equal(1, rig.Session.QueuedInputCount);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(uint.MaxValue)]
    public async Task Buy_InvalidQuantity_RejectedWithoutEconomyCall(uint qty)
    {
        var rig = await Rig.CreateAsync();
        var outcome = await rig.Gate.HandleAsync(Tx(1, TransactionKind.Buy, Fx.OreA, qty), Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Equal(Wallet, rig.Snapshot.Wallet);
        Assert.Empty(rig.Snapshot.Inventory);
    }

    [Theory]
    [InlineData(TransactionKind.Install)]
    [InlineData(TransactionKind.Uninstall)]
    public async Task InstallAndUninstall_RejectedWithoutEconomyCall(TransactionKind kind)
    {
        var rig = await Rig.CreateAsync();
        var outcome = await rig.Gate.HandleAsync(Tx(1, kind, Fx.OreA, 1), Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Equal(Wallet, rig.Snapshot.Wallet);
    }

    [Fact]
    public async Task ValidBuyDocked_AppliesAndReplayDoesNotDoubleCharge()
    {
        var rig = await Rig.CreateAsync();
        var first = await rig.Gate.HandleAsync(Tx(42, TransactionKind.Buy, Fx.OreA, 3), Fx.ProfileId);
        Assert.True(first.Accepted);
        Assert.Equal(TransactionStatus.Applied, first.Transaction!.Status);
        Assert.Equal("42", first.Transaction.TransactionId);
        Assert.Equal(Wallet - 30, rig.Snapshot.Wallet);
        var replay = await rig.Gate.HandleAsync(Tx(42, TransactionKind.Buy, Fx.OreA, 3), Fx.ProfileId);
        Assert.True(replay.Transaction!.IsReplay);
        Assert.Equal(Wallet - 30, rig.Snapshot.Wallet);
        Assert.Equal(3, rig.Snapshot.Inventory[Fx.OreA]);
    }

    [Fact]
    public async Task ValidSellDocked_Applies()
    {
        var rig = await Rig.CreateAsync(held: [(Fx.OreA, 4)]);
        var outcome = await rig.Gate.HandleAsync(Tx(9, TransactionKind.Sell, Fx.OreA, 4), Fx.ProfileId);
        Assert.True(outcome.Accepted);
        Assert.Equal(28, outcome.Transaction!.CurrencyDelta);
        Assert.Equal(Wallet + 28, rig.Snapshot.Wallet);
    }

    [Fact]
    public async Task UndockedTransaction_RejectedByGateBeforeEconomy()
    {
        var rig = await Rig.CreateAsync();
        Assert.True(rig.Session.RestorePlayer(new Vector2(0f, 900f), rig.Session.World.Player.Heading, rig.Session.World.Player.Hull));
        var before = rig.Snapshot;
        var outcome = await rig.Gate.HandleAsync(Tx(1, TransactionKind.Buy, Fx.OreA, 1), Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Same(before, rig.Snapshot);
    }

    [Fact]
    public async Task Buy_BeforeProfileOpened_ReturnsProcessorRejectionUnchanged()
    {
        var rig = await Rig.CreateAsync(openProfile: false);
        var outcome = await rig.Gate.HandleAsync(Tx(1, TransactionKind.Buy, Fx.OreA, 1), Fx.ProfileId);
        Assert.True(outcome.Accepted);
        Assert.Equal(RejectionReason.ProfileNotOpen, outcome.Transaction!.Reason);
    }

    // Hand-built frames (Encode refuses invalid values) built with explicit spans so the
    // declared payload length is written into the header.
    private static byte[] HandInputFrame(float thrust, byte flags)
    {
        var payload = new byte[21];
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(0), 1u);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(4), 1u);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(8), 0u);
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(12), thrust);
        BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(16), 0f);
        payload[20] = flags;
        var frame = new byte[ProtocolLimits.HeaderBytes + payload.Length];
        frame[0] = ProtocolLimits.Version;
        frame[1] = (byte)MessageType.PlayerInput;
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(2), (uint)payload.Length);
        payload.CopyTo(frame, ProtocolLimits.HeaderBytes);
        return frame;
    }

    private static byte[] HandRequestFrame(ulong requestId, byte kind, string itemId, uint quantity)
    {
        var itemBytes = Encoding.UTF8.GetBytes(itemId);
        var payload = new byte[8 + 1 + 1 + itemBytes.Length + 4];
        BinaryPrimitives.WriteUInt64LittleEndian(payload.AsSpan(0), requestId);
        payload[8] = kind;
        payload[9] = (byte)itemBytes.Length;
        itemBytes.CopyTo(payload, 10);
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(10 + itemBytes.Length), quantity);
        var frame = new byte[ProtocolLimits.HeaderBytes + payload.Length];
        frame[0] = ProtocolLimits.Version;
        frame[1] = (byte)MessageType.TransactionRequest;
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(2), (uint)payload.Length);
        payload.CopyTo(frame, ProtocolLimits.HeaderBytes);
        return frame;
    }

    [Fact]
    public async Task NonFiniteThrust_RejectedWithCodecErrorAndNoStateChange()
    {
        var rig = await Rig.CreateAsync();
        var outcome = await rig.Gate.HandleAsync(HandInputFrame(float.NaN, 0), Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Equal(ProtocolError.NonFiniteValue, outcome.ProtocolError);
        Assert.Equal(0, rig.Session.QueuedInputCount);
    }

    [Fact]
    public async Task UndefinedTransactionKind_RejectedWithCodecErrorAndNoStateChange()
    {
        var rig = await Rig.CreateAsync();
        var outcome = await rig.Gate.HandleAsync(HandRequestFrame(1, 99, Fx.OreA, 1), Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Equal(ProtocolError.InvalidEnumValue, outcome.ProtocolError);
        Assert.Equal(Wallet, rig.Snapshot.Wallet);
        Assert.Empty(rig.Snapshot.Inventory);
    }

    [Fact]
    public async Task ReservedInputFlag_RejectedWithCodecErrorAndNoStateChange()
    {
        var rig = await Rig.CreateAsync();
        var outcome = await rig.Gate.HandleAsync(HandInputFrame(0f, 0x80), Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Equal(ProtocolError.InvalidFlags, outcome.ProtocolError);
        Assert.Equal(0, rig.Session.QueuedInputCount);
    }

    [Fact]
    public async Task BuyWithTwoDockedStations_RejectedBeforeEconomy()
    {
        var rig = await Rig.CreateAsync(twoStations: true);
        var outcome = await rig.Gate.HandleAsync(Tx(1, TransactionKind.Buy, Fx.OreA, 1), Fx.ProfileId);
        Assert.False(outcome.Accepted);
        Assert.Equal(Wallet, rig.Snapshot.Wallet);
        Assert.Empty(rig.Snapshot.Inventory);
    }
}
