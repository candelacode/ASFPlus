using System;
using System.Globalization;
using System.Text.Json;
using AngleSharp.Dom;
using SteamKit2;

namespace ASFPlus;

internal static partial class PrivacyHtmlParser {
	internal static PrivacySettings? ParsePrivacySettings(IDocument? document) {
		if (document == null) {
			return null;
		}

		IElement? profileEditConfig = document.QuerySelector("#profile_edit_config");

		if (profileEditConfig != null) {
			return ParseProfileEditConfig(profileEditConfig.GetAttribute("data-profile-edit"));
		}

		// Older settings pages exposed the same values as form controls.
		return ParseLegacySettings(document);
	}

	private static PrivacySettings? ParseProfileEditConfig(string? rawConfig) {
		if (string.IsNullOrWhiteSpace(rawConfig)) {
			return null;
		}

		try {
			using JsonDocument jsonDocument = JsonDocument.Parse(rawConfig);
			JsonElement root = jsonDocument.RootElement;

			if (!TryGetObject(root, "Privacy", out JsonElement privacy) || !TryGetObject(privacy, "PrivacySettings", out JsonElement settings)) {
				return null;
			}

			if (!TryReadPrivacyValue(settings, "PrivacyProfile", out ECommunityPrivacy profile) ||
				!TryReadPrivacyValue(settings, "PrivacyOwnedGames", out ECommunityPrivacy ownedGames) ||
				!TryReadPrivacyValue(settings, "PrivacyPlaytime", out ECommunityPrivacy playtime) ||
				!TryReadPrivacyValue(settings, "PrivacyFriendsList", out ECommunityPrivacy friendsList) ||
				!TryReadPrivacyValue(settings, "PrivacyInventory", out ECommunityPrivacy inventory) ||
				!TryReadPrivacyValue(settings, "PrivacyInventoryGifts", out ECommunityPrivacy inventoryGifts) ||
				!TryReadCommentPermission(privacy, out byte commentPermission)) {
				return null;
			}

			return new PrivacySettings {
				Profile = profile,
				OwnedGames = ownedGames,
				Playtime = playtime,
				FriendsList = friendsList,
				Inventory = inventory,
				InventoryGifts = inventoryGifts,
				CommentPermission = commentPermission
			};
		} catch (JsonException) {
			return null;
		}
	}

	private static PrivacySettings? ParseLegacySettings(IDocument document) {
		var settings = new PrivacySettings();

		if (!TryReadPrivacyValue(document, "PrivacyProfile", out ECommunityPrivacy profile)) {
			return null;
		}

		settings.Profile = profile;

		if (!TryReadPrivacyValue(document, "PrivacyOwnedGames", out ECommunityPrivacy ownedGames)) {
			return null;
		}

		settings.OwnedGames = ownedGames;

		if (!TryReadPrivacyValue(document, "PrivacyPlaytime", out ECommunityPrivacy playtime)) {
			return null;
		}

		settings.Playtime = playtime;

		if (!TryReadPrivacyValue(document, "PrivacyFriendsList", out ECommunityPrivacy friendsList)) {
			return null;
		}

		settings.FriendsList = friendsList;

		if (!TryReadPrivacyValue(document, "PrivacyInventory", out ECommunityPrivacy inventory)) {
			return null;
		}

		settings.Inventory = inventory;

		if (!TryReadPrivacyValue(document, "PrivacyInventoryGifts", out ECommunityPrivacy inventoryGifts)) {
			return null;
		}

		settings.InventoryGifts = inventoryGifts;

		if (!TryReadCommentPermission(document, out byte commentPermission)) {
			return null;
		}

		settings.CommentPermission = commentPermission;

		return settings;
	}

	private static bool TryReadPrivacyValue(IDocument document, string name, out ECommunityPrivacy value) {
		value = ECommunityPrivacy.Invalid;

		return TryReadValue(document, name, out int rawValue) && TryParsePrivacyValue(rawValue, out value);
	}

	private static bool TryReadCommentPermission(IDocument document, out byte value) {
		value = 0;

		return TryReadValue(document, "eCommentPermission", out int rawValue) && TryParseCommentPermission(rawValue, out value);
	}

	private static bool TryReadPrivacyValue(JsonElement settings, string name, out ECommunityPrivacy value) {
		value = ECommunityPrivacy.Invalid;

		return TryReadJsonInt(settings, name, out int rawValue) && TryParsePrivacyValue(rawValue, out value);
	}

	private static bool TryReadCommentPermission(JsonElement privacy, out byte value) {
		value = 0;

		return TryReadJsonInt(privacy, "eCommentPermission", out int rawValue) && TryParseCommentPermission(rawValue, out value);
	}

	private static bool TryParsePrivacyValue(int rawValue, out ECommunityPrivacy value) {
		value = (ECommunityPrivacy) rawValue;

		return value is ECommunityPrivacy.Private or ECommunityPrivacy.FriendsOnly or ECommunityPrivacy.Public;
	}

	private static bool TryParseCommentPermission(int rawValue, out byte value) {
		value = 0;

		if ((rawValue < byte.MinValue) || (rawValue > byte.MaxValue) || !Enum.IsDefined((ECommentPermission) rawValue)) {
			return false;
		}

		value = (byte) rawValue;
		return true;
	}

	private static bool TryGetObject(JsonElement element, string name, out JsonElement value) {
		value = default;

		return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value) && (value.ValueKind == JsonValueKind.Object);
	}

	private static bool TryReadJsonInt(JsonElement element, string name, out int value) {
		value = 0;

		return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement property) && property.TryGetInt32(out value);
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
