namespace ASFPlus;

public sealed record CraftBadgesRequest(string BotName, int? Count = null);

public sealed record BadgeCraftingResult(int Crafted, int Attempted, int Rejected, string Message);
