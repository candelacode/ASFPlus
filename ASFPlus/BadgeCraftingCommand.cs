using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArchiSteamFarm.Steam;

namespace ASFPlus;

internal static class BadgeCraftingCommand {
	internal static async Task<string?> ResponseCraftBadge(Bot bot, int? count = null) {
		ArgumentNullException.ThrowIfNull(bot);

		if (!bot.IsConnectedAndLoggedOn) {
			return $"<{bot.BotName}> Bot is not connected.";
		}

		Dictionary<int, int>? craftableAppIds = await BadgeCraftingWebRequest.FetchCraftableBadgeDict(bot).ConfigureAwait(false);
		if (craftableAppIds == null) {
			return $"<{bot.BotName}> Failed to fetch craftable badges (network error).";
		}

		if (craftableAppIds.Count == 0) {
			return $"<{bot.BotName}> No craftable badges found.";
		}

		int total = GetCappedCount(craftableAppIds.Count, count);

		int success = 0;
		foreach (KeyValuePair<int, int> entry in craftableAppIds.Take(total)) {
			if (await BadgeCraftingWebRequest.CraftBadge(bot, entry.Key, entry.Value < 0, 1).ConfigureAwait(false)) {
				success++;
			}

			await Task.Delay(800).ConfigureAwait(false);
		}

		return FormatCraftResult(bot.BotName, success, total);
	}

	internal static int GetCappedCount(int total, int? count) {
		return count.HasValue ? Math.Min(count.Value, total) : total;
	}

	internal static string FormatCraftResult(string botName, int success, int total) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Crafted {success}/{total} badge(s) successfully.";
	}
}
