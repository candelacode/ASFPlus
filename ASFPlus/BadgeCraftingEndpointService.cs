using System;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.Steam;

namespace ASFPlus;

internal interface IBadgeCraftingEndpointService {
	Task<BadgeCraftingResult> CraftAsync(string botName, int? count, CancellationToken cancellationToken);
}

internal sealed class BadgeCraftingEndpointService : IBadgeCraftingEndpointService {
	public async Task<BadgeCraftingResult> CraftAsync(string botName, int? count, CancellationToken cancellationToken) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		Bot? bot = Bot.GetBot(botName);
		if ((bot == null) || !string.Equals(bot.BotName, botName, StringComparison.OrdinalIgnoreCase)) {
			throw new BadgeCraftingApiException("bot-not-found", $"Bot '{botName}' was not found in ASF.");
		}

		BadgeCraftingRunResult run = await BadgeCraftingCommand.ExecuteCraftRunAsync(bot, count, cancellationToken).ConfigureAwait(false);

		return run.Status switch {
			BadgeCraftingRunStatus.BotNotConnected => throw new BadgeCraftingApiException("bot-not-connected", $"Bot '{bot.BotName}' is not connected."),
			BadgeCraftingRunStatus.FetchFailed => throw new BadgeCraftingApiException("badges-fetch-failed", "Failed to fetch craftable badges (network error)."),
			_ => new BadgeCraftingResult(
				run.Crafted,
				run.Attempted,
				run.Rejected,
				run.HasCraftableBadges
					? BadgeCraftingCommand.FormatCraftResult(bot.BotName, run.Crafted, run.Attempted)
					: "No craftable badges found.")
		};
	}
}

public sealed class BadgeCraftingApiException : Exception {
	public string ErrorCode { get; }

	public BadgeCraftingApiException() : this("badge-crafting-failed", "Badge crafting operation failed.") {
	}

	public BadgeCraftingApiException(string message) : this("badge-crafting-failed", message) {
	}

	public BadgeCraftingApiException(string message, Exception innerException) : this("badge-crafting-failed", message, innerException) {
	}

	internal BadgeCraftingApiException(string errorCode, string message) : base(message) {
		ErrorCode = errorCode;
	}

	internal BadgeCraftingApiException(string errorCode, string message, Exception? innerException) : base(message, innerException) {
		ErrorCode = errorCode;
	}
}
