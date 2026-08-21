using AngleSharp;
using AngleSharp.Dom;
using ASFPlus;
using SteamKit2;
using Xunit;

namespace ASFPlus.Tests;

public sealed class PrivacyHtmlParserTests {
	private static IDocument Parse(string html) {
		IBrowsingContext context = BrowsingContext.New(Configuration.Default);
		return context.OpenAsync(req => req.Content(html)).GetAwaiter().GetResult();
	}

	private const string FullSettingsHtml = """
		<html><body>
			<select name="PrivacyProfile"><option value="1" selected>Private</option><option value="2">Friends Only</option><option value="3">Public</option></select>
			<select name="PrivacyOwnedGames"><option value="1">Private</option><option value="2">Friends Only</option><option value="3" selected>Public</option></select>
			<select name="PrivacyPlaytime"><option value="1" selected>Private</option><option value="2">Friends Only</option><option value="3">Public</option></select>
			<select name="PrivacyFriendsList"><option value="1">Private</option><option value="2" selected>Friends Only</option><option value="3">Public</option></select>
			<select name="PrivacyInventory"><option value="1">Private</option><option value="2">Friends Only</option><option value="3" selected>Public</option></select>
			<select name="PrivacyInventoryGifts"><option value="1" selected>Private</option><option value="2">Friends Only</option><option value="3">Public</option></select>
			<select name="eCommentPermission"><option value="0">Friends Only</option><option value="1">Anyone</option><option value="2" selected>Self Only</option></select>
		</body></html>
		""";

	[Fact]
	public void Parse_FullSettings_ReturnsAllValues() {
		var result = PrivacyHtmlParser.ParsePrivacySettings(Parse(FullSettingsHtml));

		Assert.NotNull(result);
		Assert.Equal(ECommunityPrivacy.Private, result.Profile);
		Assert.Equal(ECommunityPrivacy.Public, result.OwnedGames);
		Assert.Equal(ECommunityPrivacy.Private, result.Playtime);
		Assert.Equal(ECommunityPrivacy.FriendsOnly, result.FriendsList);
		Assert.Equal(ECommunityPrivacy.Public, result.Inventory);
		Assert.Equal(ECommunityPrivacy.Private, result.InventoryGifts);
		Assert.Equal(2, result.CommentPermission);
	}

	[Fact]
	public void Parse_ProfileEditConfigJson_ReturnsAllValues() {
		const string html = """
			<html><body>
				<div id="profile_edit_config" data-profile-edit='{"Privacy":{"PrivacySettings":{"PrivacyProfile":1,"PrivacyOwnedGames":3,"PrivacyPlaytime":1,"PrivacyFriendsList":2,"PrivacyInventory":3,"PrivacyInventoryGifts":1},"eCommentPermission":2}}'></div>
			</body></html>
			""";

		var result = PrivacyHtmlParser.ParsePrivacySettings(Parse(html));

		Assert.NotNull(result);
		Assert.Equal(ECommunityPrivacy.Private, result.Profile);
		Assert.Equal(ECommunityPrivacy.Public, result.OwnedGames);
		Assert.Equal(ECommunityPrivacy.Private, result.Playtime);
		Assert.Equal(ECommunityPrivacy.FriendsOnly, result.FriendsList);
		Assert.Equal(ECommunityPrivacy.Public, result.Inventory);
		Assert.Equal(ECommunityPrivacy.Private, result.InventoryGifts);
		Assert.Equal(2, result.CommentPermission);
	}

	[Fact]
	public void Parse_ProfileEditConfigJson_MissingValue_ReturnsNull() {
		const string html = """
			<html><body>
				<div id="profile_edit_config" data-profile-edit='{"Privacy":{"PrivacySettings":{"PrivacyProfile":1,"PrivacyOwnedGames":3,"PrivacyPlaytime":1,"PrivacyFriendsList":2,"PrivacyInventory":3},"eCommentPermission":2}}'></div>
			</body></html>
			""";

		var result = PrivacyHtmlParser.ParsePrivacySettings(Parse(html));

		Assert.Null(result);
	}

	[Fact]
	public void Parse_ProfileEditConfigJson_InvalidPrivacyValue_ReturnsNull() {
		const string html = """
			<html><body>
				<div id="profile_edit_config" data-profile-edit='{"Privacy":{"PrivacySettings":{"PrivacyProfile":0,"PrivacyOwnedGames":3,"PrivacyPlaytime":1,"PrivacyFriendsList":2,"PrivacyInventory":3,"PrivacyInventoryGifts":1},"eCommentPermission":2}}'></div>
			</body></html>
			""";

		var result = PrivacyHtmlParser.ParsePrivacySettings(Parse(html));

		Assert.Null(result);
	}

	[Fact]
	public void Parse_MissingField_ReturnsNull() {
		const string html = """
			<html><body>
				<select name="PrivacyProfile"><option value="1" selected>Private</option></select>
				<select name="PrivacyOwnedGames"><option value="1" selected>Private</option></select>
				<select name="PrivacyPlaytime"><option value="1" selected>Private</option></select>
				<select name="PrivacyFriendsList"><option value="1" selected>Private</option></select>
				<select name="PrivacyInventory"><option value="1" selected>Private</option></select>
				<!-- PrivacyInventoryGifts missing -->
				<select name="eCommentPermission"><option value="1" selected>Private</option></select>
			</body></html>
			""";

		var result = PrivacyHtmlParser.ParsePrivacySettings(Parse(html));

		Assert.Null(result);
	}

	[Fact]
	public void Parse_NonNumericValue_ReturnsNull() {
		const string html = """
			<html><body>
				<select name="PrivacyProfile"><option value="friends" selected>Friends</option></select>
			</body></html>
			""";

		var result = PrivacyHtmlParser.ParsePrivacySettings(Parse(html));

		Assert.Null(result);
	}

	[Fact]
	public void Parse_EmptyPage_ReturnsNull() {
		var result = PrivacyHtmlParser.ParsePrivacySettings(Parse("<html><body></body></html>"));

		Assert.Null(result);
	}

	[Fact]
	public void Parse_NullDocument_ReturnsNull() {
		var result = PrivacyHtmlParser.ParsePrivacySettings(null);

		Assert.Null(result);
	}

	[Fact]
	public void Parse_RadioButtons_ReadsCheckedInput() {
		const string html = """
			<html><body>
				<input type="radio" name="PrivacyProfile" value="1">
				<input type="radio" name="PrivacyProfile" value="2">
				<input type="radio" name="PrivacyProfile" value="3" checked>
				<input type="radio" name="PrivacyOwnedGames" value="1" checked>
				<input type="radio" name="PrivacyOwnedGames" value="3">
				<input type="radio" name="PrivacyPlaytime" value="1" checked>
				<input type="radio" name="PrivacyFriendsList" value="1" checked>
				<input type="radio" name="PrivacyInventory" value="1" checked>
				<input type="radio" name="PrivacyInventoryGifts" value="1" checked>
				<input type="radio" name="eCommentPermission" value="1" checked>
			</body></html>
			""";

		var result = PrivacyHtmlParser.ParsePrivacySettings(Parse(html));

		Assert.NotNull(result);
		Assert.Equal(ECommunityPrivacy.Public, result.Profile);
		Assert.Equal(ECommunityPrivacy.Private, result.OwnedGames);
		Assert.Equal(1, result.CommentPermission);
	}
}
