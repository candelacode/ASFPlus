using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArchiSteamFarm.Steam;
using ArchiSteamFarm.Steam.Integration;
using ArchiSteamFarm.Web.Responses;
using SteamKit2;

namespace ASFPlus;

internal static class BadgeCraftingWebRequest {
	private static Uri SteamCommunityURL => ArchiWebHandler.SteamCommunityURL;

	internal static async Task<Dictionary<int, int>?> FetchCraftableBadgeDict(Bot bot) {
		ArgumentNullException.ThrowIfNull(bot);

		string? profileLink = await bot.ArchiWebHandler.GetAbsoluteProfileURL().ConfigureAwait(false);
		if (string.IsNullOrEmpty(profileLink)) {
			return null;
		}

		var request = new Uri(SteamCommunityURL, $"{profileLink}/badges/");
		HtmlDocumentResponse? response = await bot.ArchiWebHandler.UrlGetToHtmlDocumentWithSession(request).ConfigureAwait(false);

		return BadgeCraftingHtmlParser.ParseCraftableBadgeDict(response?.Content);
	}

	internal static async Task<bool> CraftBadge(Bot bot, int appId, bool foil, int level = 1) {
		ArgumentNullException.ThrowIfNull(bot);

		string? profileLink = await bot.ArchiWebHandler.GetAbsoluteProfileURL().ConfigureAwait(false);
		if (string.IsNullOrEmpty(profileLink)) {
			return false;
		}

		var request = new Uri(SteamCommunityURL, $"{profileLink}/ajaxcraftbadge/");
		var referer = new Uri(SteamCommunityURL, $"{profileLink}/gamecards/{appId}/");

		Dictionary<string, string> data = new(4) {
			{ "appid", appId.ToString(System.Globalization.CultureInfo.InvariantCulture) },
			{ "series", "1" },
			{ "border_color", foil ? "1" : "0" },
			{ "levels", level.ToString(System.Globalization.CultureInfo.InvariantCulture) }
		};

		ObjectResponse<BaseResultResponse>? response = await bot.ArchiWebHandler.UrlPostToJsonObjectWithSession<BaseResultResponse>(request, data: data, referer: referer).ConfigureAwait(false);

		return response?.Content?.Result == EResult.OK;
	}

	private sealed record BaseResultResponse {
		public EResult Result { get; init; }
	}
}
