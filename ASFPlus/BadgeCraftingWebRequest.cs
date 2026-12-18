using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.Steam;
using ArchiSteamFarm.Steam.Integration;
using ArchiSteamFarm.Web;
using ArchiSteamFarm.Web.Responses;
using SteamKit2;

namespace ASFPlus;

internal static class BadgeCraftingWebRequest {
	private const EWebRequestOptions CraftRequestOptions = EWebRequestOptions.ReturnClientErrors | EWebRequestOptions.ReturnServerErrors | EWebRequestOptions.AllowInvalidBodyOnErrors;

	private static Uri SteamCommunityURL => ArchiWebHandler.SteamCommunityURL;

	internal static async Task<CraftableBadgesSnapshot?> FetchCraftableBadgesAsync(Bot bot, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);

		string? profileLink = await bot.ArchiWebHandler.GetAbsoluteProfileURL(cancellationToken: cancellationToken).ConfigureAwait(false);
		if (string.IsNullOrEmpty(profileLink)) {
			return null;
		}

		var request = new Uri(SteamCommunityURL, $"{profileLink}/badges/");
		HtmlDocumentResponse? response = await bot.ArchiWebHandler.UrlGetToHtmlDocumentWithSession(request, cancellationToken: cancellationToken).ConfigureAwait(false);
		Dictionary<(int AppId, bool Foil), int>? craftableBadges = BadgeCraftingHtmlParser.ParseCraftableBadgeDict(response?.Content);

		return craftableBadges == null ? null : new CraftableBadgesSnapshot(profileLink, craftableBadges);
	}

	internal static async Task<CraftAttemptOutcome> CraftBadge(Bot bot, string profileLink, int appId, bool foil, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(bot);
		ArgumentException.ThrowIfNullOrEmpty(profileLink);

		var request = new Uri(SteamCommunityURL, $"{profileLink}/ajaxcraftbadge/");
		var referer = new Uri(SteamCommunityURL, $"{profileLink}/gamecards/{appId}/");

		Dictionary<string, string> data = new(4) {
			{ "appid", appId.ToString(CultureInfo.InvariantCulture) },
			{ "series", "1" },
			{ "border_color", foil ? "1" : "0" },
			{ "levels", "1" }
		};

		ObjectResponse<CraftBadgeResponse>? response = await bot.ArchiWebHandler.UrlPostToJsonObjectWithSession<CraftBadgeResponse>(
			request,
			data: data,
			referer: referer,
			requestOptions: CraftRequestOptions,
			maxTries: 1,
			cancellationToken: cancellationToken).ConfigureAwait(false);

		if (response == null) {
			return CraftAttemptOutcome.TransportError;
		}

		return ClassifyContent(response.Content);
	}

	internal static CraftAttemptOutcome ClassifyContent(CraftBadgeResponse? response)
		=> IsCraftSuccess(response) ? CraftAttemptOutcome.Crafted : CraftAttemptOutcome.Rejected;

	internal static bool IsCraftSuccess(CraftBadgeResponse? response) {
		if (response == null) {
			return false;
		}

		EResult? result = response.Success ?? response.Result;

		return result == EResult.OK;
	}

	internal sealed record CraftableBadgesSnapshot(string ProfileLink, Dictionary<(int AppId, bool Foil), int> Badges);

	internal sealed record CraftBadgeResponse {
		[JsonPropertyName("success")]
		public EResult? Success { get; init; }

		[JsonPropertyName("result")]
		public EResult? Result { get; init; }
	}
}

internal enum CraftAttemptOutcome {
	Crafted,
	Rejected,
	TransportError
}
