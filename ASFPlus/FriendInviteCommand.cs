using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using ArchiSteamFarm.Core;
using ArchiSteamFarm.Steam;
using SteamKit2;

namespace ASFPlus;

internal static class FriendInviteCommand {
	internal static async Task<string?> ResponseAddFriend(Bot bot, string[] args) {
		ArgumentNullException.ThrowIfNull(bot);
		ArgumentNullException.ThrowIfNull(args);

		if (!TryParseAddFriendArgs(args, out string? botName, out ulong? steamId)) {
			return FormatUsage(bot.BotName);
		}

		HashSet<Bot>? bots = Bot.GetBots(botName!);

		if ((bots == null) || (bots.Count == 0)) {
			return FormatBotNotLoaded(botName!);
		}

		IList<string> responses = await Utilities.InParallel(bots.Select(targetBot => ResponseAddFriendForBot(targetBot, steamId!.Value))).ConfigureAwait(false);

		return string.Join(Environment.NewLine, responses);
	}

	internal static async Task<string?> ResponseFriendStatus(Bot bot, string[] args) {
		ArgumentNullException.ThrowIfNull(bot);
		ArgumentNullException.ThrowIfNull(args);

		if (!TryParseAddFriendArgs(args, out string? botName, out ulong? steamId)) {
			return FormatFriendStatusUsage(bot.BotName);
		}

		HashSet<Bot>? bots = Bot.GetBots(botName!);

		if ((bots == null) || (bots.Count == 0)) {
			return FormatBotNotLoaded(botName!);
		}

		IList<string> responses = await Utilities.InParallel(bots.Select(targetBot => ResponseFriendStatusForBot(targetBot, steamId!.Value))).ConfigureAwait(false);

		return string.Join(Environment.NewLine, responses);
	}

	private static Task<string> ResponseFriendStatusForBot(Bot targetBot, ulong steamId) {
		try {
			return Task.FromResult(GetFriendStatusReply(
				targetBot.BotName,
				targetBot.IsConnectedAndLoggedOn,
				id => targetBot.SteamFriends.GetFriendRelationship(id),
				steamId));
		} catch (Exception e) {
			targetBot.ArchiLogger.LogGenericWarning($"{targetBot.BotName}: Failed to read friend relationship for {steamId}: {e.Message}");

			return Task.FromResult(FormatError(targetBot.BotName, e.Message));
		}
	}

	internal static string GetFriendStatusReply(string botName, bool isConnectedAndLoggedOn, Func<ulong, EFriendRelationship> getRelationship, ulong steamId) {
		ArgumentException.ThrowIfNullOrEmpty(botName);
		ArgumentNullException.ThrowIfNull(getRelationship);

		if (!isConnectedAndLoggedOn) {
			return FormatNotConnected(botName);
		}

		return FormatFriendRelationship(botName, getRelationship(steamId));
	}

	internal static string FormatFriendRelationship(string botName, EFriendRelationship relationship) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		string token = relationship switch {
			EFriendRelationship.Friend => "Friend",
			EFriendRelationship.RequestInitiator => "RequestInitiator",
			EFriendRelationship.RequestRecipient => "RequestRecipient",
			EFriendRelationship.None => "None",
			EFriendRelationship.Blocked => "Blocked",
			EFriendRelationship.Ignored => "Ignored",
			// SteamKit2 names Steam relationship value 6 IgnoredFriend; the command contract exposes it as Suggested.
			EFriendRelationship.IgnoredFriend => "Suggested",
			_ => "Unknown"
		};

		return $"<{botName}> {token}";
	}

	internal static string FormatFriendStatusUsage(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Usage: FRIENDSTATUS <botName> <steamId>";
	}

	private static Task<string> ResponseAddFriendForBot(Bot targetBot, ulong steamId) {
		if (!targetBot.IsConnectedAndLoggedOn) {
			return Task.FromResult(FormatNotConnected(targetBot.BotName));
		}

		if (steamId == targetBot.SteamID) {
			return Task.FromResult(FormatError(targetBot.BotName, "Cannot add itself as a friend."));
		}

		if (ShouldSkipInvite(targetBot.SteamFriends.GetFriendRelationship(steamId))) {
			targetBot.ArchiLogger.LogGenericInfo($"{targetBot.BotName}: {steamId} is already a friend, skipping invite.");

			return Task.FromResult(FormatAlreadyFriends(targetBot.BotName));
		}

		try {
			targetBot.SteamFriends.AddFriend(steamId);
		} catch (Exception e) {
			targetBot.ArchiLogger.LogGenericWarning($"{targetBot.BotName}: Failed to send friend invite to {steamId}: {e.Message}");

			return Task.FromResult(FormatError(targetBot.BotName, e.Message));
		}

		targetBot.ArchiLogger.LogGenericInfo($"{targetBot.BotName}: Friend invite sent to {steamId}.");

		return Task.FromResult(FormatSuccess(targetBot.BotName));
	}

	internal static bool ShouldSkipInvite(EFriendRelationship relationship) => relationship is EFriendRelationship.Friend or EFriendRelationship.RequestInitiator;

	internal static bool TryParseAddFriendArgs(string[] args, out string? botName, out ulong? steamId) {
		ArgumentNullException.ThrowIfNull(args);

		botName = null;
		steamId = null;

		if ((args.Length < 3) || string.IsNullOrWhiteSpace(args[1])) {
			return false;
		}

		if (!ulong.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong parsed) || (parsed == 0)) {
			return false;
		}

		botName = args[1];
		steamId = parsed;

		return true;
	}

	internal static string FormatUsage(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Usage: ADDFRIEND <botName> <steamId>";
	}

	internal static string FormatBotNotFound(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Bot not found.";
	}

	internal static string FormatBotNotLoaded(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return FormatError(botName, "Bot not found (not loaded in ASF; it may be disabled).");
	}

	internal static string FormatNotConnected(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return FormatError(botName, "Bot is not connected.");
	}

	internal static string FormatSuccess(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> OK";
	}

	internal static string FormatAlreadyFriends(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> OK (already friends)";
	}

	internal static string FormatError(string botName, string reason) {
		ArgumentException.ThrowIfNullOrEmpty(botName);
		ArgumentException.ThrowIfNullOrEmpty(reason);

		return $"<{botName}> Error: {reason}";
	}

	internal static bool IsErrorReply(string? reply) {
		return !string.IsNullOrEmpty(reply) && reply.Contains("Error:", StringComparison.OrdinalIgnoreCase);
	}

	internal static bool IsSuccessReply(string? reply) {
		return !string.IsNullOrEmpty(reply) && reply.Contains("OK", StringComparison.OrdinalIgnoreCase) && !IsErrorReply(reply);
	}
}
