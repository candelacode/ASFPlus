using AngleSharp;
using AngleSharp.Dom;

namespace ASFPlus.Tests;

public sealed class BadgeCraftingHtmlParserTests {
	private static IDocument Parse(string html) {
		IBrowsingContext context = BrowsingContext.New(Configuration.Default);
		return context.OpenAsync(req => req.Content(html)).GetAwaiter().GetResult();
	}

	private const string NormalBadgeHtml = """
		<div class="badge_row is_link">
			<a class="badge_craft_button" href="https://steamcommunity.com/profiles/1/gamecards/730/"></a>
			<div class="badge_info_description"><div></div><div>Level 3</div></div>
		</div>
		""";

	private const string FoilBadgeHtml = """
		<div class="badge_row is_link">
			<a class="badge_craft_button" href="https://steamcommunity.com/profiles/1/gamecards/730/?border=1"></a>
			<div class="badge_info_description"><div></div><div>Level 2</div></div>
		</div>
		""";

	private const string NoCraftButtonHtml = """
		<div class="badge_row is_link">
			<div class="badge_info_description"><div></div><div>Level 5</div></div>
		</div>
		""";

	private const string EmptyHtml = "<html><body></body></html>";

	[Fact]
	public void Parse_OneCraftableNormalBadge_ReturnsAppIdWithPositiveLevel() {
		var result = BadgeCraftingHtmlParser.ParseCraftableBadgeDict(Parse(NormalBadgeHtml));

		Assert.NotNull(result);
		Assert.Equal(3, result[(730, false)]);
	}

	[Fact]
	public void Parse_CraftableFoilBadge_ReturnsFoilTargetWithPositiveLevel() {
		var result = BadgeCraftingHtmlParser.ParseCraftableBadgeDict(Parse(FoilBadgeHtml));

		Assert.NotNull(result);
		Assert.Equal(2, result[(730, true)]);
	}

	[Fact]
	public void Parse_BadgeWithoutCraftButton_IsExcluded() {
		var result = BadgeCraftingHtmlParser.ParseCraftableBadgeDict(Parse(NoCraftButtonHtml));

		Assert.NotNull(result);
		Assert.Empty(result);
	}

	[Fact]
	public void Parse_EmptyPage_ReturnsEmpty() {
		var result = BadgeCraftingHtmlParser.ParseCraftableBadgeDict(Parse(EmptyHtml));

		Assert.NotNull(result);
		Assert.Empty(result);
	}

	[Fact]
	public void Parse_NullDocument_ReturnsNull() {
		var result = BadgeCraftingHtmlParser.ParseCraftableBadgeDict(null);

		Assert.Null(result);
	}

	[Fact]
	public void Parse_MultipleBadges_ReturnsAllTargets() {
		const string html = """
			<div class="badge_row is_link">
				<a class="badge_craft_button" href="https://steamcommunity.com/profiles/1/gamecards/730/"></a>
				<div class="badge_info_description"><div></div><div>Level 3</div></div>
			</div>
			<div class="badge_row is_link">
				<a class="badge_craft_button" href="https://steamcommunity.com/profiles/1/gamecards/440/"></a>
				<div class="badge_info_description"><div></div><div>Level 1</div></div>
			</div>
			""";

		var result = BadgeCraftingHtmlParser.ParseCraftableBadgeDict(Parse(html));

		Assert.NotNull(result);
		Assert.Equal(2, result.Count);
		Assert.Equal(3, result[(730, false)]);
		Assert.Equal(1, result[(440, false)]);
	}

	[Fact]
	public void Parse_SameGameNormalAndFoil_ReturnsBothTargets() {
		const string html = """
			<div class="badge_row is_link">
				<a class="badge_craft_button" href="https://steamcommunity.com/profiles/1/gamecards/730/"></a>
				<div class="badge_info_description"><div></div><div>Level 3</div></div>
			</div>
			<div class="badge_row is_link">
				<a class="badge_craft_button" href="https://steamcommunity.com/profiles/1/gamecards/730/?border=1"></a>
				<div class="badge_info_description"><div></div><div>Level 1</div></div>
			</div>
			""";

		var result = BadgeCraftingHtmlParser.ParseCraftableBadgeDict(Parse(html));

		Assert.NotNull(result);
		Assert.Equal(2, result.Count);
		Assert.Equal(3, result[(730, false)]);
		Assert.Equal(1, result[(730, true)]);
	}
}
