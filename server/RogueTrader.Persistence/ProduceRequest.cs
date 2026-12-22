namespace RogueTrader.Persistence;

/// <summary>
/// Makes one product at a station (RT-F055, a VEH ComputerProduct block with a fixed input): its credits and input items are taken and
/// its output items given in one saved step. Prices, items and quantities come from the price source, never from the request.
/// </summary>
public sealed record ProduceRequest(string TransactionId, string ProfileId, string StationId, string ProductId);

/// <summary>What one product costs and gives.</summary>
public readonly record struct ProductOffer(string InputItemId, int InputQuantity, long Cost, string OutputItemId, int OutputQuantity);
