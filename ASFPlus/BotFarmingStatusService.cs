using System;
using System.Collections.Generic;
using System.Linq;
using ArchiSteamFarm.Steam;
using ArchiSteamFarm.Steam.Cards;

namespace ASFPlus;

/// <summary>
/// Pure derivation of farming state and state-since timestamps from live
/// bot flags plus plugin-observed transition records. Kept free of
/// <see cref="Bot"/> dependencies so every branch is unit-testable.
/// </summary>
internal static class FarmingStateResolver {
	internal static string ResolveState(bool loaded, bool connectedAndLoggedOn, bool paused, bool nowFarming) {
		if (!loaded) {
			return BotFarmingStates.NotLoaded;
		}

		if (!connectedAndLoggedOn) {
			return BotFarmingStates.NotConnected;
		}

		if (paused) {
			return BotFarmingStates.Paused;
		}

		return nowFarming ? BotFarmingStates.Farming : BotFarmingStates.Idle;
	}

	internal static DateTime? ResolveStateSince(string farmingState, BotFarmingRecord? record) {
		if (record == null) {
			return null;
		}

		return farmingState switch {
			BotFarmingStates.Farming => record.LastFarmingStartedUtc ?? record.LastLoggedOnUtc ?? record.LoadedAtUtc,
			BotFarmingStates.Idle => Latest(record.LastFarmingFinishedUtc, record.LastFarmingStoppedUtc, record.LastLoggedOnUtc),
			BotFarmingStates.NotConnected => Latest(record.LastDisconnectedUtc, record.LastLoggedOnUtc, record.LoadedAtUtc),
			_ => Latest(record.LastFarmingStartedUtc, record.LastFarmingStoppedUtc, record.LastFarmingFinishedUtc, record.LastLoggedOnUtc, record.LastDisconnectedUtc, record.LoadedAtUtc)
		};
	}

	private static DateTime? Latest(params DateTime?[] values) {
		DateTime? latest = null;

		foreach (DateTime? value in values) {
			if (value.HasValue && (!latest.HasValue || (value.Value > latest.Value))) {
				latest = value;
			}
		}

		return latest;
	}
}

/// <summary>
/// Builds structured farming-state entries by merging live cards-farming
/// state with plugin-observed transition records. Read-only: resolving a
/// bot never starts, stops, enables, or disables anything.
/// </summary>
internal static class BotFarmingStatusService {
	// The resolver is injectable only so tests can run without a live ASF
	// bot registry (Bot.GetBot throws when ASF is uninitialized); production
	// callers omit it and get exact loaded-bot resolution.
	internal static IReadOnlyDictionary<string, BotFarmingStateResponse> GetFarmingStates(IReadOnlyList<string> botNames, Func<string, Bot?>? botResolver = null) {
		ArgumentNullException.ThrowIfNull(botNames);

		Func<string, Bot?> resolve = botResolver ?? Bot.GetBot;
		Dictionary<string, BotFarmingStateResponse> result = new(StringComparer.OrdinalIgnoreCase);

		foreach (string botName in botNames) {
			result[botName] = GetFarmingState(botName, resolve);
		}

		return result;
	}

	private static BotFarmingStateResponse GetFarmingState(string botName, Func<string, Bot?> resolve) {
		BotFarmingRecord? record = FarmingStateTracker.GetSnapshot(botName);
		Bot? bot = resolve(botName);

		if (bot == null) {
			return new BotFarmingStateResponse(
				BotName: botName,
				Loaded: false,
				ConnectedAndLoggedOn: false,
				FarmingState: BotFarmingStates.NotLoaded,
				NowFarming: false,
				Paused: false,
				QueueSize: null,
				GamesRemaining: null,
				CardsRemaining: null,
				CurrentGames: [],
				StateSinceUtc: FarmingStateResolver.ResolveStateSince(BotFarmingStates.NotLoaded, record),
				LoadedAtUtc: record?.LoadedAtUtc,
				LastLoggedOnUtc: record?.LastLoggedOnUtc,
				LastDisconnectedUtc: record?.LastDisconnectedUtc,
				LastFarmingStartedUtc: record?.LastFarmingStartedUtc,
				LastFarmingStoppedUtc: record?.LastFarmingStoppedUtc,
				LastFarmingFinishedUtc: record?.LastFarmingFinishedUtc,
				LastFinishedFarmedSomething: record?.LastFinishedFarmedSomething);
		}

		// Copy the live collections immediately; ASF may mutate them concurrently.
		List<Game> games = bot.CardsFarmer.GamesToFarmReadOnly.ToList();
		List<Game> currentGames = bot.CardsFarmer.CurrentGamesFarmingReadOnly.ToList();

		bool connected = bot.IsConnectedAndLoggedOn;
		bool nowFarming = bot.CardsFarmer.NowFarming;
		bool paused = bot.CardsFarmer.Paused;
		string state = FarmingStateResolver.ResolveState(loaded: true, connected, paused, nowFarming);

		return new BotFarmingStateResponse(
			BotName: bot.BotName,
			Loaded: true,
			ConnectedAndLoggedOn: connected,
			FarmingState: state,
			NowFarming: nowFarming,
			Paused: paused,
			QueueSize: games.Count,
			GamesRemaining: games.Count,
			CardsRemaining: games.Sum(game => (int) game.CardsRemaining),
			CurrentGames: currentGames.Select(game => new BotFarmingGameResponse(game.AppID, game.GameName, game.CardsRemaining, game.HoursPlayed)).ToList(),
			StateSinceUtc: FarmingStateResolver.ResolveStateSince(state, record),
			LoadedAtUtc: record?.LoadedAtUtc,
			LastLoggedOnUtc: record?.LastLoggedOnUtc,
			LastDisconnectedUtc: record?.LastDisconnectedUtc,
			LastFarmingStartedUtc: record?.LastFarmingStartedUtc,
			LastFarmingStoppedUtc: record?.LastFarmingStoppedUtc,
			LastFarmingFinishedUtc: record?.LastFarmingFinishedUtc,
			LastFinishedFarmedSomething: record?.LastFinishedFarmedSomething);
	}
}
