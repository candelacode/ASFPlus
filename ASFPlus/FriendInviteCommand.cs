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
			return FormatBotNotFound(bot.BotName);
		}

		IList<string> responses = await Utilities.InParallel(bots.Select(targetBot => ResponseAddFriendForBot(targetBot, steamId!.Value))).ConfigureAwait(false);

		return string.Join(Environment.NewLine, responses);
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

	internal static string FormatNotConnected(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return $"<{botName}> Bot is not connected.";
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
