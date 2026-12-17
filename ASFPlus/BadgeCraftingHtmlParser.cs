using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace ASFPlus;

internal static partial class BadgeCraftingHtmlParser {
	private const string BadgeRowSelector = "div.badge_row.is_link";
	private const string CraftButtonSelector = "a.badge_craft_button";
	private const string LevelSelector = "div.badge_info_description>div:nth-child(2)";

	// AppId is embedded in the craft button href as /gamecards/<appid>/
	[GeneratedRegex(@"gamecards\/(\d+)")]
	private static partial Regex MatchBadgeAppId();

	// Level is the leading number in the description, e.g. "Level 3"
	[GeneratedRegex(@"(\d)[^,]*,?")]
	private static partial Regex MatchLevel();

	// Returns a map of (appId, foil) -> current level for every craftable badge variant.
	internal static Dictionary<(int AppId, bool Foil), int>? ParseCraftableBadgeDict(IDocument? document) {
		if (document == null) {
			return null;
		}

		var badgeElements = document.QuerySelectorAll(BadgeRowSelector);
		if (badgeElements == null) {
			return null;
		}

		var result = new Dictionary<(int AppId, bool Foil), int>();
		var appIdRegex = MatchBadgeAppId();
		var levelRegex = MatchLevel();

		foreach (var badgeElement in badgeElements) {
			var craftableElement = badgeElement.QuerySelector(CraftButtonSelector);
			string? href = craftableElement?.GetAttribute("href");
			if (string.IsNullOrEmpty(href)) {
				continue;
			}

			bool foil = href.EndsWith("border=1", StringComparison.OrdinalIgnoreCase);
			var appIdMatch = appIdRegex.Match(href);
			if (!appIdMatch.Success || !int.TryParse(appIdMatch.Groups[1].Value, out int appId)) {
				continue;
			}

			int level = 0;
			var levelElement = badgeElement.QuerySelector(LevelSelector);
			string? description = levelElement?.TextContent;
			if (!string.IsNullOrEmpty(description)) {
				var levelMatch = levelRegex.Match(description);
				if (levelMatch.Success && int.TryParse(levelMatch.Groups[1].Value, out int parsedLevel)) {
					level = parsedLevel;
				}
			}

			result[(appId, foil)] = level;
		}

		return result;
	}
}
