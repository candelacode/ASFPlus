using System;
using System.Globalization;
using AngleSharp.Dom;
using SteamKit2;

namespace ASFPlus;

internal static partial class PrivacyHtmlParser {
	// The privacy settings page renders each setting as a <select> whose name mirrors the
	// ajaxsetprivacy payload property (e.g. PrivacyInventory). Comment permission uses
	// eCommentPermission. Fails closed: any missing/unparseable field yields null.
	internal static PrivacySettings? ParsePrivacySettings(IDocument? document) {
		if (document == null) {
			return null;
		}

		var settings = new PrivacySettings();

		if (!TryReadValue(document, "PrivacyProfile", out int profile)) {
			return null;
		}

		settings.Profile = (ECommunityPrivacy) profile;

		if (!TryReadValue(document, "PrivacyOwnedGames", out int ownedGames)) {
			return null;
		}

		settings.OwnedGames = (ECommunityPrivacy) ownedGames;

		if (!TryReadValue(document, "PrivacyPlaytime", out int playtime)) {
			return null;
		}

		settings.Playtime = (ECommunityPrivacy) playtime;

		if (!TryReadValue(document, "PrivacyFriendsList", out int friendsList)) {
			return null;
		}

		settings.FriendsList = (ECommunityPrivacy) friendsList;

		if (!TryReadValue(document, "PrivacyInventory", out int inventory)) {
			return null;
		}

		settings.Inventory = (ECommunityPrivacy) inventory;

		if (!TryReadValue(document, "PrivacyInventoryGifts", out int inventoryGifts)) {
			return null;
		}

		settings.InventoryGifts = (ECommunityPrivacy) inventoryGifts;

		if (!TryReadValue(document, "eCommentPermission", out int commentPermission)) {
			return null;
		}

		settings.CommentPermission = (byte) commentPermission;

		return settings;
	}

	private static bool TryReadValue(IDocument document, string name, out int value) {
		value = 0;

		IElement? select = document.QuerySelector($"select[name=\"{name}\"]");

		if (select != null) {
			IElement? option = select.QuerySelector("option[selected]") ?? select.QuerySelector("option");

			return TryParseValue(option, out value);
		}

		IElement? checkedInput = document.QuerySelector($"input[name=\"{name}\"][checked]");

		if (checkedInput != null) {
			return TryParseValue(checkedInput, out value);
		}

		return false;
	}

	private static bool TryParseValue(IElement? element, out int value) {
		value = 0;

		string? raw = element?.GetAttribute("value");

		if (string.IsNullOrEmpty(raw)) {
			raw = element?.TextContent?.Trim();
		}

		return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
	}
}