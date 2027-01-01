using System;
using System.Collections.Generic;

namespace ASFPlus;

/// <summary>Stable string values for <see cref="BotFarmingStateResponse.FarmingState"/>.</summary>
internal static class BotFarmingStates {
	internal const string Farming = "Farming";
	internal const string Idle = "Idle";
	internal const string NotConnected = "NotConnected";
	internal const string NotLoaded = "NotLoaded";
	internal const string Paused = "Paused";
	internal const string Unknown = "Unknown";
}

public sealed record BotFarmingStatusRequest(IReadOnlyList<string> BotNames);

public sealed record BotFarmingGameResponse(uint AppId, string GameName, int CardsRemaining, float HoursPlayed);

public sealed record BotFarmingStateResponse(
	string BotName,
	bool Loaded,
	bool ConnectedAndLoggedOn,
	string FarmingState,
	bool NowFarming,
	bool Paused,
	int? QueueSize,
	int? GamesRemaining,
	int? CardsRemaining,
	IReadOnlyList<BotFarmingGameResponse> CurrentGames,
	DateTime? StateSinceUtc,
	DateTime? LoadedAtUtc,
	DateTime? LastLoggedOnUtc,
	DateTime? LastDisconnectedUtc,
	DateTime? LastFarmingStartedUtc,
	DateTime? LastFarmingStoppedUtc,
	DateTime? LastFarmingFinishedUtc,
	bool? LastFinishedFarmedSomething);
