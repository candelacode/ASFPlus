using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using ArchiSteamFarm.Core;
using ArchiSteamFarm.Steam;
using SteamKit2;

namespace ASFPlus;

internal enum PrivacySetting {
	Inventory,
	GameDetails
}

internal enum PrivacyOutcome {
	Success,
	TargetUnavailable,
	ReadFailed,
	ChangeFailed
}

internal sealed class PrivacySettings {
	[JsonPropertyName("PrivacyProfile")]
	public ECommunityPrivacy Profile { get; set; }

	[JsonPropertyName("PrivacyOwnedGames")]
	public ECommunityPrivacy OwnedGames { get; set; }

	[JsonPropertyName("PrivacyPlaytime")]
	public ECommunityPrivacy Playtime { get; set; }

	[JsonPropertyName("PrivacyFriendsList")]
	public ECommunityPrivacy FriendsList { get; set; }

	[JsonPropertyName("PrivacyInventory")]
	public ECommunityPrivacy Inventory { get; set; }

	[JsonPropertyName("PrivacyInventoryGifts")]
	public ECommunityPrivacy InventoryGifts { get; set; }

	[JsonIgnore]
	public byte CommentPermission { get; set; }
}

internal static class PrivacyCommand {
	internal static async Task<string?> ResponseSetInventoryPrivacy(Bot bot, string[] args) {
		ArgumentNullException.ThrowIfNull(bot);
		ArgumentNullException.ThrowIfNull(args);

		return await ResponseSetPrivacy(bot, args, PrivacySetting.Inventory).ConfigureAwait(false);
	}

	internal static async Task<string?> ResponseSetGameDetailsPrivacy(Bot bot, string[] args) {
		ArgumentNullException.ThrowIfNull(bot);
		ArgumentNullException.ThrowIfNull(args);

		return await ResponseSetPrivacy(bot, args, PrivacySetting.GameDetails).ConfigureAwait(false);
	}

	private static async Task<string?> ResponseSetPrivacy(Bot bot, string[] args, PrivacySetting setting) {
		if (!TryParsePrivacyArgs(args, out string? botName, out ECommunityPrivacy? value)) {
			return FormatUsage(bot.BotName, setting);
		}

		HashSet<Bot>? bots = Bot.GetBots(botName!);

		if ((bots == null) || (bots.Count == 0)) {
			return FormatBotNotFound(bot.BotName);
		}

		IList<string> responses = await Utilities.InParallel(bots.Select(targetBot => ResponseSetPrivacyForBot(targetBot, setting, value!.Value))).ConfigureAwait(false);

		return string.Join(Environment.NewLine, responses);
	}

	private static async Task<string> ResponseSetPrivacyForBot(Bot targetBot, PrivacySetting setting, ECommunityPrivacy value) {
		if (!targetBot.IsConnectedAndLoggedOn) {
			if (ShouldLogPublicPrivacyOutcome(value)) {
				LogPublicPrivacyOutcome(targetBot, setting, PrivacyOutcome.TargetUnavailable);
			}

			return FormatNotConnected(targetBot.BotName);
		}

		PrivacySettings? current;

		try {
			current = await PrivacyWebRequest.FetchCurrentSettings(targetBot).ConfigureAwait(false);
		} catch {
			if (ShouldLogPublicPrivacyOutcome(value)) {
				LogPublicPrivacyOutcome(targetBot, setting, PrivacyOutcome.ReadFailed);
			}

			return FormatReadFailed(targetBot.BotName);
		}

		if (current == null) {
			if (ShouldLogPublicPrivacyOutcome(value)) {
				LogPublicPrivacyOutcome(targetBot, setting, PrivacyOutcome.ReadFailed);
			}

			return FormatReadFailed(targetBot.BotName);
		}

		ApplyRequestedValue(current, setting, value);

		bool success;

		try {
			success = await PrivacyWebRequest.ChangePrivacySettings(targetBot, current).ConfigureAwait(false);
		} catch {
			success = false;
		}

		if (ShouldLogPublicPrivacyOutcome(value)) {
			LogPublicPrivacyOutcome(targetBot, setting, success ? PrivacyOutcome.Success : PrivacyOutcome.ChangeFailed);
		}

		return success ? FormatSuccess(targetBot.BotName, setting, value) : FormatChangeFailed(targetBot.BotName, setting);
	}

	private static void LogPublicPrivacyOutcome(Bot targetBot, PrivacySetting setting, PrivacyOutcome outcome) {
		targetBot.ArchiLogger.LogGenericInfo(FormatPublicPrivacyOutcome(targetBot.BotName, setting, outcome));
	}

	internal static bool ShouldLogPublicPrivacyOutcome(ECommunityPrivacy value) => value == ECommunityPrivacy.Public;

	internal static bool TryParsePrivacyArgs(string[] args, out string? botName, out ECommunityPrivacy? value) {
		ArgumentNullException.ThrowIfNull(args);

		botName = null;
		value = null;

		if ((args.Length < 3) || string.IsNullOrWhiteSpace(args[1]) || !TryParsePrivacyValue(args[2], out ECommunityPrivacy parsedValue)) {
			return false;
		}

		botName = args[1];
		value = parsedValue;

		return true;
	}

	internal static bool TryParsePrivacyValue(string value, out ECommunityPrivacy privacy) {
		privacy = ECommunityPrivacy.Invalid;

		if (string.IsNullOrWhiteSpace(value)) {
			return false;
		}

		switch (value.ToUpperInvariant()) {
			case "PUBLIC":
				privacy = ECommunityPrivacy.Public;

				return true;
			case "PRIVATE":
				privacy = ECommunityPrivacy.Private;

				return true;
			default:
				return false;
		}
	}

	internal static void ApplyRequestedValue(PrivacySettings settings, PrivacySetting setting, ECommunityPrivacy value) {
		ArgumentNullException.ThrowIfNull(settings);

		switch (setting) {
			case PrivacySetting.Inventory:
				settings.Inventory = value;

				break;
			case PrivacySetting.GameDetails:
				settings.OwnedGames = value;

				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(setting));
		}

		// A child setting can't be more public than its parent, so raise the profile when needed
		if (settings.Profile < value) {
			settings.Profile = value;
		}
	}

	internal static string FormatUsage(string botName, PrivacySetting setting) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		string command = GetCommandVerb(setting);

		return $"<{botName}> Usage: {command} <botName> <public|private>";
	}

	internal static string FormatBotNotFound(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Bot not found.";
	}

	internal static string FormatNotConnected(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Bot is not connected.";
	}

	internal static string FormatReadFailed(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Failed to read current privacy settings.";
	}

	internal static string FormatSuccess(string botName, PrivacySetting setting, ECommunityPrivacy value) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> {GetSettingDisplayName(setting)} privacy set to {GetValueDisplayName(value)}.";
	}

	internal static string FormatChangeFailed(string botName, PrivacySetting setting) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Failed to change {GetSettingDisplayName(setting)} privacy.";
	}

	internal static string FormatPublicPrivacyOutcome(string botName, PrivacySetting setting, PrivacyOutcome outcome) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		string result = outcome switch {
			PrivacyOutcome.Success => "succeeded",
			PrivacyOutcome.TargetUnavailable => "failed: target is unavailable",
			PrivacyOutcome.ReadFailed => "failed: current settings could not be read",
			PrivacyOutcome.ChangeFailed => "failed: privacy change was rejected",
			_ => throw new ArgumentOutOfRangeException(nameof(outcome))
		};

		return $"{botName}: {GetSettingDisplayName(setting)} privacy Public change {result}.";
	}

	private static string GetCommandVerb(PrivacySetting setting) => setting switch {
		PrivacySetting.Inventory => "SETINVPRIVACY",
		PrivacySetting.GameDetails => "SETGAMEDETAILSPRIVACY",
		_ => throw new ArgumentOutOfRangeException(nameof(setting))
	};

	private static string GetSettingDisplayName(PrivacySetting setting) => setting switch {
		PrivacySetting.Inventory => "Inventory",
		PrivacySetting.GameDetails => "Game Details",
		_ => throw new ArgumentOutOfRangeException(nameof(setting))
	};

	private static string GetValueDisplayName(ECommunityPrivacy value) => value switch {
		ECommunityPrivacy.Public => "Public",
		ECommunityPrivacy.Private => "Private",
		_ => value.ToString()
	};
}
