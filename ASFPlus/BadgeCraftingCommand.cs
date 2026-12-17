using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArchiSteamFarm.Steam;

namespace ASFPlus;

internal static class BadgeCraftingCommand {
	private const int MaxNormalBadgeLevel = 5;

	internal static async Task<string?> ResponseCraftBadge(Bot bot, int? count = null) {
		ArgumentNullException.ThrowIfNull(bot);

		if (!bot.IsConnectedAndLoggedOn) {
			return FormatError(bot.BotName, "Bot is not connected.");
		}

		Dictionary<(int AppId, bool Foil), int>? craftableBadges = await BadgeCraftingWebRequest.FetchCraftableBadgeDict(bot).ConfigureAwait(false);
		if (craftableBadges == null) {
			return FormatError(bot.BotName, "Failed to fetch craftable badges (network error).");
		}

		if (craftableBadges.Count == 0) {
			return FormatError(bot.BotName, "No craftable badges found.");
		}

		CraftAttemptResult result = await CraftAvailableBadgesAsync(
			craftableBadges,
			count,
			(appId, foil) => BadgeCraftingWebRequest.CraftBadge(bot, appId, foil, 1),
			() => Task.Delay(800)
		).ConfigureAwait(false);

		return FormatCraftResult(bot.BotName, result.Success, result.Attempted);
	}

	internal static async Task<CraftAttemptResult> CraftAvailableBadgesAsync(
		IReadOnlyDictionary<(int AppId, bool Foil), int> craftableBadges,
		int? count,
		Func<int, bool, Task<bool>> craftBadge,
		Func<Task>? delay = null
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
		int success = 0;
		int attempted = 0;

		while ((success < requested) && (active.Count > 0)) {
			int index = 0;

			while ((index < active.Count) && (success < requested)) {
				(int appId, bool foil, int remaining) = active[index];
				attempted++;

				bool crafted = await craftBadge(appId, foil).ConfigureAwait(false);
				if (crafted) {
					success++;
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

		return new CraftAttemptResult(success, attempted);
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

	internal readonly record struct CraftAttemptResult(int Success, int Attempted);
}
