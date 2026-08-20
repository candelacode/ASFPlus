using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;
using ArchiSteamFarm.Steam;
using ArchiSteamFarm.Steam.Data;
using ArchiSteamFarm.Steam.Integration;
using ArchiSteamFarm.Web.Responses;
using SteamKit2;

namespace ASFPlus;

internal static class PrivacyWebRequest {
	private static Uri SteamCommunityURL => ArchiWebHandler.SteamCommunityURL;

	internal static async Task<PrivacySettings?> FetchCurrentSettings(Bot bot) {
		ArgumentNullException.ThrowIfNull(bot);

		string? profileLink = await bot.ArchiWebHandler.GetAbsoluteProfileURL().ConfigureAwait(false);
		if (string.IsNullOrEmpty(profileLink)) {
			return null;
		}

		var request = new Uri(SteamCommunityURL, $"{profileLink}/edit/settings");
		HtmlDocumentResponse? response = await bot.ArchiWebHandler.UrlGetToHtmlDocumentWithSession(request).ConfigureAwait(false);

		return PrivacyHtmlParser.ParsePrivacySettings(response?.Content);
	}

	internal static async Task<bool> ChangePrivacySettings(Bot bot, PrivacySettings settings) {
		ArgumentNullException.ThrowIfNull(bot);
		ArgumentNullException.ThrowIfNull(settings);

		string? profileLink = await bot.ArchiWebHandler.GetAbsoluteProfileURL().ConfigureAwait(false);
		if (string.IsNullOrEmpty(profileLink)) {
			return false;
		}

		var request = new Uri(SteamCommunityURL, $"{profileLink}/ajaxsetprivacy");
		var referer = new Uri(SteamCommunityURL, $"{profileLink}/edit/settings");

		Dictionary<string, string> data = new(2, StringComparer.Ordinal) {
			{ "eCommentPermission", settings.CommentPermission.ToString(CultureInfo.InvariantCulture) },
			{ "Privacy", JsonSerializer.Serialize(settings) }
		};

		ObjectResponse<ResultResponse>? response = await bot.ArchiWebHandler.UrlPostToJsonObjectWithSession<ResultResponse>(request, data: data, referer: referer).ConfigureAwait(false);

		return response?.Content?.Result == EResult.OK;
	}
}