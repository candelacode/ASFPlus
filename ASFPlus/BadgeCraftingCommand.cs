using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.Steam;

namespace ASFPlus;

internal static class BadgeCraftingCommand {
	private const int MaxNormalBadgeLevel = 5;
	private static readonly TimeSpan CraftAttemptDelay = TimeSpan.FromMilliseconds(800);

	internal static async Task<string?> ResponseCraftBadge(Bot bot, int? count = null, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		BadgeCraftingRunResult run = await ExecuteCraftRunAsync(bot, count, cancellationToken).ConfigureAwait(false);

		return run.Status switch {
			BadgeCraftingRunStatus.BotNotConnected => FormatError(bot.BotName, "Bot is not connected."),
			BadgeCraftingRunStatus.FetchFailed => FormatError(bot.BotName, "Failed to fetch craftable badges (network error)."),
			_ when !run.HasCraftableBadges => FormatError(bot.BotName, "No craftable badges found."),
			_ => FormatCraftResult(bot.BotName, run.Crafted, run.Attempted)
		};
	}

	internal static async Task<BadgeCraftingRunResult> ExecuteCraftRunAsync(Bot bot, int? count, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		if (count is <= 0) {
			throw new ArgumentOutOfRangeException(nameof(count), count, "Badge count must be a positive integer when provided.");
		}

		if (!bot.IsConnectedAndLoggedOn) {
			return new BadgeCraftingRunResult(BadgeCraftingRunStatus.BotNotConnected, 0, 0, false);
		}

		BadgeCraftingWebRequest.CraftableBadgesSnapshot? snapshot = await BadgeCraftingWebRequest.FetchCraftableBadgesAsync(bot, cancellationToken).ConfigureAwait(false);
		if (snapshot == null) {
			bot.ArchiLogger.LogGenericWarning($"{bot.BotName}: Failed to fetch craftable badges (network error).");

			return new BadgeCraftingRunResult(BadgeCraftingRunStatus.FetchFailed, 0, 0, false);
		}

		if (snapshot.Badges.Count == 0) {
			bot.ArchiLogger.LogGenericInfo($"{bot.BotName}: Badge crafting finished: crafted 0, attempted 0, rejected 0.");

			return new BadgeCraftingRunResult(BadgeCraftingRunStatus.Completed, 0, 0, false);
		}

		CraftAttemptResult result = await CraftAvailableBadgesAsync(
			snapshot.Badges,
			count,
			(appId, foil) => BadgeCraftingWebRequest.CraftBadge(bot, snapshot.ProfileLink, appId, foil, cancellationToken),
			() => Task.Delay(CraftAttemptDelay, cancellationToken),
			cancellationToken
		).ConfigureAwait(false);

		bot.ArchiLogger.LogGenericInfo($"{bot.BotName}: Badge crafting finished: crafted {result.Crafted}, attempted {result.Attempted}, rejected {result.Rejected}.");

		return new BadgeCraftingRunResult(BadgeCraftingRunStatus.Completed, result.Crafted, result.Attempted, true);
	}

	internal static async Task<CraftAttemptResult> CraftAvailableBadgesAsync(
		IReadOnlyDictionary<(int AppId, bool Foil), int> craftableBadges,
		int? count,
		Func<int, bool, Task<CraftAttemptOutcome>> craftBadge,
		Func<Task>? delay = null,
		CancellationToken cancellationToken = default
	) {
		ArgumentNullException.ThrowIfNull(craftableBadges);
		ArgumentNullException.ThrowIfNull(craftBadge);

		var active = new List<(int AppId, bool Foil, int RemainingCapacity)>();

		foreach (KeyValuePair<(int AppId, bool Foil), int> entry in craftableBadges) {
			int capacity = entry.Key.Foil ? 1 : Math.Max(0, MaxNormalBadgeLevel - entry.Value);
			if (capacity > 0) {
				active.Add((entry.Key.AppId, entry.Key.Foil, capacity));
			}
		}

		int requested = count ?? int.MaxValue;
		int crafted = 0;
		int attempted = 0;

		while ((crafted < requested) && (active.Count > 0)) {
			int index = 0;

			while ((index < active.Count) && (crafted < requested)) {
				cancellationToken.ThrowIfCancellationRequested();

				(int appId, bool foil, int remaining) = active[index];
				attempted++;

				CraftAttemptOutcome outcome = await craftBadge(appId, foil).ConfigureAwait(false);
				if (outcome == CraftAttemptOutcome.Crafted) {
					crafted++;
					remaining--;
					if (remaining <= 0) {
						active.RemoveAt(index);
					} else {
						active[index] = (appId, foil, remaining);
						index++;
					}
				} else {
					active.RemoveAt(index);
				}

				if (delay != null) {
					await delay().ConfigureAwait(false);
				}
			}
		}

		return new CraftAttemptResult(crafted, attempted);
	}

	internal static string FormatCraftResult(string botName, int success, int total) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Crafted {success}/{total} badge(s) successfully.";
	}

	internal static string FormatError(string botName, string reason) {
		ArgumentException.ThrowIfNullOrEmpty(botName);
		ArgumentException.ThrowIfNullOrEmpty(reason);

		return $"<{botName}> Error: {reason}";
	}

	internal static bool IsErrorReply(string? reply) {
		return !string.IsNullOrEmpty(reply) && reply.Contains("Error:", StringComparison.OrdinalIgnoreCase);
	}

	internal readonly record struct CraftAttemptResult(int Crafted, int Attempted) {
		internal int Rejected => Attempted - Crafted;
	}
}

internal enum BadgeCraftingRunStatus {
	Completed,
	BotNotConnected,
	FetchFailed
}

internal sealed record BadgeCraftingRunResult(BadgeCraftingRunStatus Status, int Crafted, int Attempted, bool HasCraftableBadges) {
	internal int Rejected => Attempted - Crafted;
}
