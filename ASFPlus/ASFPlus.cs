using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Composition;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.Core;
using ArchiSteamFarm.Plugins.Interfaces;
using ArchiSteamFarm.Steam;
using ArchiSteamFarm.Steam.Exchange;
using ArchiSteamFarm.Storage;
using ArchiSteamFarm.Web.GitHub;
using ArchiSteamFarm.Web.GitHub.Data;
using JetBrains.Annotations;
using SteamKit2;

namespace ASFPlus;

[Export(typeof(IPlugin))]
[UsedImplicitly]
public sealed class ASFPlus : IASF, IBot, IBotConnection, IBotCommand, IGitHubPluginUpdates, IBotModules, IBotTradeOfferResults, IBotCardsFarmerInfo {
	private static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, JsonElement>?> BotAdditionalProperties = new();
	private static readonly ConcurrentDictionary<string, bool> BotStartupScanned = new();

	[JsonInclude]
	public string Name => nameof(ASFPlus);

	public string RepositoryName => "candelacode/ASFPlus";

	[JsonInclude]
	public Version Version => typeof(ASFPlus).Assembly.GetName().Version ?? throw new InvalidOperationException(nameof(Version));

	public Task OnASFInit(IReadOnlyDictionary<string, JsonElement>? additionalConfigProperties = null, CancellationToken cancellationToken = default) {
		ASF.ArchiLogger.LogGenericInfo($"{Name} initialized - bot management and CS item monitoring available.");
		return Task.CompletedTask;
	}

	public Task OnLoaded(CancellationToken cancellationToken = default) {
		ASF.ArchiLogger.LogGenericInfo($"{Name} loaded!");
		return Task.CompletedTask;
	}

	public Task OnBotDestroy(Bot bot, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		BotAdditionalProperties.TryRemove(bot.BotName, out _);
		BotStartupScanned.TryRemove(bot.BotName, out _);

		// FarmingStateTracker records intentionally survive unload: they describe
		// the last observed episode, and readers must not treat them as live state.
		return Task.CompletedTask;
	}

	public Task OnBotInit(Bot bot, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		FarmingStateTracker.RecordLoaded(bot.BotName, DateTime.UtcNow);
		return Task.CompletedTask;
	}

	public Task OnBotInitModules(Bot bot, IReadOnlyDictionary<string, JsonElement>? additionalConfigProperties = null, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		BotAdditionalProperties[bot.BotName] = additionalConfigProperties;
		return Task.CompletedTask;
	}

	public Task OnBotDisconnected(Bot bot, EResult reason, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		FarmingStateTracker.RecordDisconnected(bot.BotName, DateTime.UtcNow);
		return Task.CompletedTask;
	}

	public Task OnBotFarmingStarted(Bot bot, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		FarmingStateTracker.RecordFarmingStarted(bot.BotName, DateTime.UtcNow);
		return Task.CompletedTask;
	}

	public Task OnBotFarmingStopped(Bot bot, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		FarmingStateTracker.RecordFarmingStopped(bot.BotName, DateTime.UtcNow);
		return Task.CompletedTask;
	}

	public Task OnBotFarmingFinished(Bot bot, bool farmedSomething, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		FarmingStateTracker.RecordFarmingFinished(bot.BotName, farmedSomething, DateTime.UtcNow);
		return Task.CompletedTask;
	}

	public async Task OnBotLoggedOn(Bot bot, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		if (!bot.IsConnectedAndLoggedOn) {
			return;
		}

		FarmingStateTracker.RecordLoggedOn(bot.BotName, DateTime.UtcNow);

		if (!IsSendCsItemsEnabled(bot)) {
			return;
		}

		if (!BotStartupScanned.TryAdd(bot.BotName, true)) {
			bot.ArchiLogger.LogGenericInfo($"{bot.BotName}: Startup CS item scan already performed, skipping.");
			return;
		}

		await CSItemForwarder.PerformStartupScan(bot).ConfigureAwait(false);
	}

	public async Task OnBotTradeOfferResults(Bot bot, IReadOnlyCollection<ParseTradeResult> tradeResults, CancellationToken cancellationToken = default) {
		if (bot == null || !bot.IsConnectedAndLoggedOn || (tradeResults == null) || (tradeResults.Count == 0)) {
			return;
		}

		if (!IsSendCsItemsEnabled(bot)) {
			return;
		}

		var receivedItems = CSItemUtilities.FilterCsItems(
			tradeResults
				.Where(result => result.ItemsToReceive?.Count > 0)
				.SelectMany(result => result.ItemsToReceive!)
		);

		if (receivedItems.Count == 0) {
			return;
		}

		bot.ArchiLogger.LogGenericInfo($"{bot.BotName}: Found {receivedItems.Count} CS item(s) received in trade.");
		await CSItemForwarder.ForwardCsItemsToMaster(bot, receivedItems).ConfigureAwait(false);
	}

	public async Task<string?> OnBotCommand(Bot bot, EBotUserAccess access, string message, string[] args, ulong steamID = 0, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);
		ArgumentNullException.ThrowIfNull(args);

		if (args.Length == 0) {
			return null;
		}

		if (IsBadgeCraftCommand(args[0], access)) {
			return await ResponseCraftBadgeCommand(bot, args, cancellationToken).ConfigureAwait(false);
		}

		if (IsAddFriendCommand(args[0], access)) {
			return await FriendInviteCommand.ResponseAddFriend(bot, args).ConfigureAwait(false);
		}

		if (IsFriendStatusCommand(args[0], access)) {
			return await FriendInviteCommand.ResponseFriendStatus(bot, args).ConfigureAwait(false);
		}

		if (IsSetInventoryPrivacyCommand(args[0], access)) {
			return await PrivacyCommand.ResponseSetInventoryPrivacy(bot, args).ConfigureAwait(false);
		}

		if (IsSetGameDetailsPrivacyCommand(args[0], access)) {
			return await PrivacyCommand.ResponseSetGameDetailsPrivacy(bot, args).ConfigureAwait(false);
		}

		return null;
	}

	internal static bool IsBadgeCraftCommand(string command, EBotUserAccess access) {
		ArgumentException.ThrowIfNullOrEmpty(command);

		return command.ToUpperInvariant() switch {
			"CRAFTBADGE" or "CRAFTBADGES" or "CB" when access >= EBotUserAccess.Master => true,
			_ => false
		};
	}

	internal static bool IsAddFriendCommand(string command, EBotUserAccess access) {
		ArgumentException.ThrowIfNullOrEmpty(command);

		return command.ToUpperInvariant() switch {
			"ADDFRIEND" when access >= EBotUserAccess.Master => true,
			_ => false
		};
	}

	internal static bool IsFriendStatusCommand(string command, EBotUserAccess access) {
		ArgumentException.ThrowIfNullOrEmpty(command);

		return command.ToUpperInvariant() switch {
			"FRIENDSTATUS" when access >= EBotUserAccess.Master => true,
			_ => false
		};
	}

	internal static bool IsSetInventoryPrivacyCommand(string command, EBotUserAccess access) {
		ArgumentException.ThrowIfNullOrEmpty(command);

		return command.ToUpperInvariant() switch {
			"SETINVPRIVACY" or "INVPRIVACY" when access >= EBotUserAccess.Master => true,
			_ => false
		};
	}

	internal static bool IsSetGameDetailsPrivacyCommand(string command, EBotUserAccess access) {
		ArgumentException.ThrowIfNullOrEmpty(command);

		return command.ToUpperInvariant() switch {
			"SETGAMEDETAILSPRIVACY" or "GAMEDETAILSPRIVACY" when access >= EBotUserAccess.Master => true,
			_ => false
		};
	}

	internal static async Task<string?> ResponseCraftBadgeCommand(Bot bot, string[] args, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);
		ArgumentNullException.ThrowIfNull(args);

		// Bare form (CRAFTBADGES [count]): no bot name, or a numeric first argument -> receiving bot.
		if (!TryParseCraftCommandArgs(args, out string? botName, out int? count)) {
			return BadgeCraftingCommand.FormatError(bot.BotName, "Invalid badge count.");
		}

		if (botName == null) {
			return await BadgeCraftingCommand.ResponseCraftBadge(bot, count, cancellationToken).ConfigureAwait(false);
		}

		// Bot-name-first form (CRAFTBADGES <botName> [count]): same convention as ADDFRIEND/redeem/status.
		HashSet<Bot>? bots = Bot.GetBots(botName);

		if ((bots == null) || (bots.Count == 0)) {
			return FriendInviteCommand.FormatBotNotFound(bot.BotName);
		}

		IList<string> responses = await Utilities.InParallel(bots.Select(async targetBot => await BadgeCraftingCommand.ResponseCraftBadge(targetBot, count, cancellationToken).ConfigureAwait(false) ?? BadgeCraftingCommand.FormatError(targetBot.BotName, "No response.")), cancellationToken).ConfigureAwait(false);

		return string.Join(Environment.NewLine, responses);
	}

	internal static bool TryParseCraftCommandArgs(string[] args, out string? botName, out int? count) {
		ArgumentNullException.ThrowIfNull(args);

		botName = null;
		count = null;

		if (args.Length < 2) {
			return true;
		}

		if (int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _)) {
			return TryParseBadgeCraftCount(args, out count);
		}

		botName = args[1];

		if (args.Length > 2) {
			return TryParseCount(args[2], out count);
		}

		return true;
	}

	internal static bool TryParseCount(string value, out int? count) {
		count = null;

		if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) && (parsed > 0)) {
			count = parsed;

			return true;
		}

		return false;
	}

	internal static bool TryParseBadgeCraftCount(string[] args, out int? count) {
		ArgumentNullException.ThrowIfNull(args);

		count = null;

		if (args.Length < 2) {
			return true;
		}

		return TryParseCount(args[1], out count);
	}

	private static bool IsSendCsItemsEnabled(Bot bot) {
		BotAdditionalProperties.TryGetValue(bot.BotName, out IReadOnlyDictionary<string, JsonElement>? additionalProperties);

		bool valid = CSBotConfig.TryGetSendCsItems(additionalProperties, out bool enabled, out bool explicitlySet);

		if (!valid) {
			bot.ArchiLogger.LogGenericWarning($"{bot.BotName}: Invalid SendCSItems value, expected boolean. Using default (false).");
		}

		if (explicitlySet) {
			bot.ArchiLogger.LogGenericInfo($"{bot.BotName}: SendCSItems is {(enabled ? "enabled" : "disabled")}.");
		}

		return enabled;
	}

	// Mirrors ArchiSteamFarm/.../IGitHubPluginUpdates.cs:60 and :154. The default interface method in IGitHubPluginUpdates
	// is sealed and the helper it delegates to is also sealed, so we re-implement IPluginUpdates.GetTargetReleaseURL
	// on the class to take precedence over the DIM at dispatch time. The only behavioral difference is that
	// ParseTagAsVersion strips a leading v/V before constructing the System.Version.
	Task<Uri?> IPluginUpdates.GetTargetReleaseURL(Version asfVersion, string asfVariant, bool asfUpdate, EUpdateChannel updateChannel, bool forced, CancellationToken cancellationToken) {
		ArgumentNullException.ThrowIfNull(asfVersion);
		ArgumentException.ThrowIfNullOrEmpty(asfVariant);

		IGitHubPluginUpdates dim = this;

		if (!dim.CanUpdate) {
			return Task.FromResult<Uri?>(null);
		}

		if (string.IsNullOrEmpty(RepositoryName) || (RepositoryName == "JustArchiNET/ASF-PluginTemplate")) {
			ASF.ArchiLogger.LogGenericError($"Plugin update failed: RepositoryName is not set.");

			return Task.FromResult<Uri?>(null);
		}

		return GetTargetReleaseURLInternalAsync(asfVersion, asfVariant, asfUpdate, updateChannel == EUpdateChannel.Stable, forced, cancellationToken);
	}

	private async Task<Uri?> GetTargetReleaseURLInternalAsync(Version asfVersion, string asfVariant, bool asfUpdate, bool stable, bool forced, CancellationToken cancellationToken) {
		ArgumentNullException.ThrowIfNull(asfVersion);
		ArgumentException.ThrowIfNullOrEmpty(asfVariant);

		ReleaseResponse? releaseResponse = await GitHubService.GetLatestRelease(RepositoryName, stable, cancellationToken).ConfigureAwait(false);

		if (releaseResponse == null) {
			return null;
		}

		Version newVersion = ParseTagAsVersion(releaseResponse.Tag);

		if (!forced && (Version >= newVersion)) {
			// Start from evaluating whether the version is the same and we're actually updating ASF as part of this call
			// Then calculate assets that can possibly take part in the update process, in order to determine whether the change of plugin variant is possible
			// The base condition is that the release must have at least 2 total assets, therefore we need to only take into account GetPossibleMatchesByName() logic, while assuming that version is flexible
			// If by the end we have at least 2 assets we're considering for an update, then that's a possible variant change and in this case we should proceed to cover for the edge case explained above
			if ((Version > newVersion) || !asfUpdate || (releaseResponse.Assets.Count < 2) || GetPossibleNames().All(pluginName => releaseResponse.Assets.Count(asset => asset.Name.Equals($"{pluginName}.zip", StringComparison.OrdinalIgnoreCase) || (asset.Name.StartsWith($"{pluginName}-V", StringComparison.OrdinalIgnoreCase) && asset.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))) < 2)) {
				ASF.ArchiLogger.LogGenericInfo($"No plugin update found (current: {Version}, remote: {newVersion}).");

				return null;
			}
		}

		if (releaseResponse.Assets.Count == 0) {
			ASF.ArchiLogger.LogGenericWarning($"Plugin update failed: no usable asset found in release {newVersion}.");

			return null;
		}

		IGitHubPluginUpdates dim = this;
		ReleaseAsset? asset = await dim.GetTargetReleaseAsset(asfVersion, asfVariant, newVersion, releaseResponse.Assets, cancellationToken).ConfigureAwait(false);

		if ((asset == null) || !releaseResponse.Assets.Contains(asset)) {
			ASF.ArchiLogger.LogGenericWarning($"Plugin update failed: no usable asset found in release {newVersion}.");

			return null;
		}

		ASF.ArchiLogger.LogGenericInfo($"Plugin update found (current: {Version}, remote: {newVersion}).");

		return asset.DownloadURL;

		IEnumerable<string> GetPossibleNames() {
			string pluginName = Name;

			if (!string.IsNullOrEmpty(pluginName)) {
				yield return pluginName;
			}

			string? assemblyName = GetType().Assembly.GetName().Name;

			if (!string.IsNullOrEmpty(assemblyName) && !assemblyName.Equals(pluginName, StringComparison.OrdinalIgnoreCase)) {
				yield return assemblyName;
			}
		}
	}

	internal static Version ParseTagAsVersion(string tag) {
		if (!string.IsNullOrEmpty(tag) && ((tag[0] == 'v') || (tag[0] == 'V'))) {
			tag = tag.Substring(1);
		}

		int dashIndex = tag.IndexOf('-', StringComparison.Ordinal);
		if (dashIndex >= 0) {
			tag = tag.Substring(0, dashIndex);
		}

		string[] parts = tag.Split('.');
		if (parts.Length < 4) {
			string[] padded = new string[4];
			for (int i = 0; i < 4; i++) {
				padded[i] = i < parts.Length ? parts[i] : "0";
			}
			tag = string.Join(".", padded);
		}

		return new Version(tag);
	}
}
