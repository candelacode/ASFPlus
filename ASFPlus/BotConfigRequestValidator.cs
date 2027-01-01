using System;
using System.IO;
using System.Linq;

namespace ASFPlus;

internal static class BotConfigRequestValidator {
	internal static string? ValidateCreateRequest(CreateBotConfigRequest? request) {
		if (request is null) {
			return "Config creation request is required.";
		}

		if (!IsValidBotName(request.BotName)) {
			return "Bot name is required and must be a valid ASF bot name.";
		}

		if (!IsValidBotName(request.TemplateBotName)) {
			return "Template bot name is required and must be a valid ASF bot name.";
		}

		return string.IsNullOrWhiteSpace(request.SteamPassword)
			? "Steam password is required."
			: null;
	}

	internal static string? ValidateStatusRequest(BotConfigStatusRequest? request) {
		if (request?.BotNames is null) {
			return "Bot names are required.";
		}

		return request.BotNames.Any(name => !IsValidBotName(name))
			? "Every bot name must be a valid ASF bot name."
			: null;
	}

	internal static string? ValidateInspectionRequest(LevelUpConfigInspectionRequest? request)
		=> request is null || !IsValidBotName(request.BotName)
			? "Bot name is required and must be a valid ASF bot name."
			: null;

	internal static string? ValidatePreferencesRequest(UpdateBotConfigPreferencesRequest? request)
		=> request is null || !IsValidBotName(request.BotName)
			? "Bot name is required and must be a valid ASF bot name."
			: null;

	internal static string? ValidateFarmingStatusRequest(BotFarmingStatusRequest? request) {
		if (request?.BotNames is null) {
			return "Bot names are required.";
		}

		if (request.BotNames.Count == 0) {
			return "Bot names are required.";
		}

		return request.BotNames.Any(name => !IsValidBotName(name))
			? "Every bot name must be a valid ASF bot name."
			: null;
	}

	internal static string? ValidateCraftBadgesRequest(CraftBadgesRequest? request) {
		if (request is null) {
			return "Badge craft request is required.";
		}

		if (!IsValidBotName(request.BotName)) {
			return "Bot name is required and must be a valid ASF bot name.";
		}

		if (request.Count is <= 0) {
			return "Badge count must be a positive integer when provided.";
		}

		return null;
	}

	internal static bool IsValidBotName(string? botName) {
		if (string.IsNullOrWhiteSpace(botName)
			|| botName.StartsWith('.', StringComparison.Ordinal)
			|| botName.Equals("ASF", StringComparison.OrdinalIgnoreCase)
			|| Path.IsPathRooted(botName)
			|| botName.Contains('/', StringComparison.Ordinal)
			|| botName.Contains('\\', StringComparison.Ordinal)
			|| botName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) {
			return false;
		}

		try {
			return Path.GetRelativePath(".", botName) == botName;
		} catch (ArgumentException) {
			return false;
		}
	}
}
