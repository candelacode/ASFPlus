using ArchiSteamFarm.Steam;
using SteamKit2;

namespace ASFPlus.Tests;

public sealed class PrivacyCommandTests {
	[Theory]
	[InlineData("SETINVPRIVACY", EBotUserAccess.Master, true)]
	[InlineData("INVPRIVACY", EBotUserAccess.Master, true)]
	[InlineData("setinvprivacy", EBotUserAccess.Master, true)]
	[InlineData("SETINVPRIVACY", EBotUserAccess.Operator, false)]
	[InlineData("SETINVPRIVACY", EBotUserAccess.FamilySharing, false)]
	[InlineData("SETINVPRIVACY", EBotUserAccess.None, false)]
	[InlineData("UNKNOWN", EBotUserAccess.Master, false)]
	public void IsSetInventoryPrivacyCommand_ChecksCommandAndAccess(string command, EBotUserAccess access, bool expected) {
		Assert.Equal(expected, ASFPlus.IsSetInventoryPrivacyCommand(command, access));
	}

	[Theory]
	[InlineData("SETGAMEDETAILSPRIVACY", EBotUserAccess.Master, true)]
	[InlineData("GAMEDETAILSPRIVACY", EBotUserAccess.Master, true)]
	[InlineData("setgamedetailsprivacy", EBotUserAccess.Master, true)]
	[InlineData("SETGAMEDETAILSPRIVACY", EBotUserAccess.Operator, false)]
	[InlineData("SETGAMEDETAILSPRIVACY", EBotUserAccess.FamilySharing, false)]
	[InlineData("SETGAMEDETAILSPRIVACY", EBotUserAccess.None, false)]
	[InlineData("UNKNOWN", EBotUserAccess.Master, false)]
	public void IsSetGameDetailsPrivacyCommand_ChecksCommandAndAccess(string command, EBotUserAccess access, bool expected) {
		Assert.Equal(expected, ASFPlus.IsSetGameDetailsPrivacyCommand(command, access));
	}

	[Theory]
	[InlineData("public", ECommunityPrivacy.Public)]
	[InlineData("Public", ECommunityPrivacy.Public)]
	[InlineData("PUBLIC", ECommunityPrivacy.Public)]
	[InlineData("private", ECommunityPrivacy.Private)]
	[InlineData("Private", ECommunityPrivacy.Private)]
	[InlineData("PRIVATE", ECommunityPrivacy.Private)]
	public void TryParsePrivacyValue_ValidValues_ReturnsPrivacy(string value, ECommunityPrivacy expected) {
		Assert.True(PrivacyCommand.TryParsePrivacyValue(value, out ECommunityPrivacy privacy));
		Assert.Equal(expected, privacy);
	}

	[Theory]
	[InlineData("friends")]
	[InlineData("")]
	[InlineData("  ")]
	public void TryParsePrivacyValue_InvalidValues_ReturnsFalse(string value) {
		Assert.False(PrivacyCommand.TryParsePrivacyValue(value, out _));
	}

	[Fact]
	public void TryParsePrivacyArgs_ValidArgs_ReturnsBotNameAndValue() {
		string[] args = { "SETINVPRIVACY", "bot1", "public" };

		Assert.True(PrivacyCommand.TryParsePrivacyArgs(args, out string? botName, out ECommunityPrivacy? value));
		Assert.Equal("bot1", botName);
		Assert.Equal(ECommunityPrivacy.Public, value);
	}

	[Fact]
	public void TryParsePrivacyArgs_CaseInsensitiveValue_ReturnsParsedValue() {
		string[] args = { "SETGAMEDETAILSPRIVACY", "bot1", "PRIVATE" };

		Assert.True(PrivacyCommand.TryParsePrivacyArgs(args, out string? botName, out ECommunityPrivacy? value));
		Assert.Equal("bot1", botName);
		Assert.Equal(ECommunityPrivacy.Private, value);
	}

	[Fact]
	public void TryParsePrivacyArgs_MissingBotName_ReturnsFalse() {
		string[] args = { "SETINVPRIVACY", "public" };

		Assert.False(PrivacyCommand.TryParsePrivacyArgs(args, out _, out _));
	}

	[Fact]
	public void TryParsePrivacyArgs_MissingValue_ReturnsFalse() {
		string[] args = { "SETINVPRIVACY", "bot1" };

		Assert.False(PrivacyCommand.TryParsePrivacyArgs(args, out _, out _));
	}

	[Fact]
	public void TryParsePrivacyArgs_InvalidValue_ReturnsFalse() {
		string[] args = { "SETINVPRIVACY", "bot1", "friends" };

		Assert.False(PrivacyCommand.TryParsePrivacyArgs(args, out _, out _));
	}

	[Fact]
	public void TryParsePrivacyArgs_EmptyBotName_ReturnsFalse() {
		string[] args = { "SETINVPRIVACY", "", "public" };

		Assert.False(PrivacyCommand.TryParsePrivacyArgs(args, out _, out _));
	}

	[Fact]
	public void ApplyRequestedValue_InventoryPublicWhileProfilePrivate_RaisesProfileToPublic() {
		var settings = new PrivacySettings {
			Profile = ECommunityPrivacy.Private,
			OwnedGames = ECommunityPrivacy.Private,
			Playtime = ECommunityPrivacy.Private,
			FriendsList = ECommunityPrivacy.Private,
			Inventory = ECommunityPrivacy.Private,
			InventoryGifts = ECommunityPrivacy.Private
		};

		PrivacyCommand.ApplyRequestedValue(settings, PrivacySetting.Inventory, ECommunityPrivacy.Public);

		Assert.Equal(ECommunityPrivacy.Public, settings.Profile);
		Assert.Equal(ECommunityPrivacy.Public, settings.Inventory);
		Assert.Equal(ECommunityPrivacy.Private, settings.OwnedGames);
		Assert.Equal(ECommunityPrivacy.Private, settings.Playtime);
		Assert.Equal(ECommunityPrivacy.Private, settings.FriendsList);
		Assert.Equal(ECommunityPrivacy.Private, settings.InventoryGifts);
	}

	[Fact]
	public void ApplyRequestedValue_GameDetailsPrivateWhileProfilePublic_LeavesProfileUnchanged() {
		var settings = new PrivacySettings {
			Profile = ECommunityPrivacy.Public,
			OwnedGames = ECommunityPrivacy.Public,
			Playtime = ECommunityPrivacy.Public,
			FriendsList = ECommunityPrivacy.Public,
			Inventory = ECommunityPrivacy.Public,
			InventoryGifts = ECommunityPrivacy.Public
		};

		PrivacyCommand.ApplyRequestedValue(settings, PrivacySetting.GameDetails, ECommunityPrivacy.Private);

		Assert.Equal(ECommunityPrivacy.Public, settings.Profile);
		Assert.Equal(ECommunityPrivacy.Private, settings.OwnedGames);
		Assert.Equal(ECommunityPrivacy.Public, settings.Inventory);
	}

	[Fact]
	public void ApplyRequestedValue_GameDetailsPublicWhileProfilePrivate_RaisesProfileToPublic() {
		var settings = new PrivacySettings {
			Profile = ECommunityPrivacy.Private,
			OwnedGames = ECommunityPrivacy.Private,
			Playtime = ECommunityPrivacy.Private,
			FriendsList = ECommunityPrivacy.FriendsOnly,
			Inventory = ECommunityPrivacy.Public,
			InventoryGifts = ECommunityPrivacy.Private
		};

		PrivacyCommand.ApplyRequestedValue(settings, PrivacySetting.GameDetails, ECommunityPrivacy.Public);

		Assert.Equal(ECommunityPrivacy.Public, settings.Profile);
		Assert.Equal(ECommunityPrivacy.Public, settings.OwnedGames);
		Assert.Equal(ECommunityPrivacy.Private, settings.Playtime);
		Assert.Equal(ECommunityPrivacy.FriendsOnly, settings.FriendsList);
		Assert.Equal(ECommunityPrivacy.Public, settings.Inventory);
		Assert.Equal(ECommunityPrivacy.Private, settings.InventoryGifts);
	}

	[Fact]
	public void ApplyRequestedValue_InventoryPublicWhileProfileFriendsOnly_RaisesProfileToPublic() {
		var settings = new PrivacySettings {
			Profile = ECommunityPrivacy.FriendsOnly,
			OwnedGames = ECommunityPrivacy.Private,
			Playtime = ECommunityPrivacy.Private,
			FriendsList = ECommunityPrivacy.Private,
			Inventory = ECommunityPrivacy.Private,
			InventoryGifts = ECommunityPrivacy.Private
		};

		PrivacyCommand.ApplyRequestedValue(settings, PrivacySetting.Inventory, ECommunityPrivacy.Public);

		Assert.Equal(ECommunityPrivacy.Public, settings.Profile);
		Assert.Equal(ECommunityPrivacy.Public, settings.Inventory);
	}

	[Fact]
	public void FormatUsage_ReturnsCommandSpecificUsage() {
		string result = PrivacyCommand.FormatUsage("bot1", PrivacySetting.Inventory);

		Assert.Equal("<bot1> Usage: SETINVPRIVACY <botName> <public|private>", result);
	}

	[Fact]
	public void FormatSuccess_InventoryPublic() {
		string result = PrivacyCommand.FormatSuccess("bot1", PrivacySetting.Inventory, ECommunityPrivacy.Public);

		Assert.Equal("<bot1> Inventory privacy set to Public.", result);
	}

	[Fact]
	public void FormatSuccess_GameDetailsPrivate() {
		string result = PrivacyCommand.FormatSuccess("bot1", PrivacySetting.GameDetails, ECommunityPrivacy.Private);

		Assert.Equal("<bot1> Game Details privacy set to Private.", result);
	}

	[Fact]
	public void FormatChangeFailed_ReportsFailure() {
		string result = PrivacyCommand.FormatChangeFailed("bot1", PrivacySetting.Inventory);

		Assert.Equal("<bot1> Failed to change Inventory privacy.", result);
	}

	[Theory]
	[InlineData("Inventory", "Success", "bot1: Inventory privacy Public change succeeded.")]
	[InlineData("GameDetails", "Success", "bot1: Game Details privacy Public change succeeded.")]
	[InlineData("Inventory", "TargetUnavailable", "bot1: Inventory privacy Public change failed: target is unavailable.")]
	[InlineData("GameDetails", "ReadFailed", "bot1: Game Details privacy Public change failed: current settings could not be read.")]
	[InlineData("Inventory", "ChangeFailed", "bot1: Inventory privacy Public change failed: privacy change was rejected.")]
	public void FormatPublicPrivacyOutcome_IdentifiesSettingAndOutcome(string settingName, string outcomeName, string expected) {
		var setting = Enum.Parse<PrivacySetting>(settingName);
		var outcome = Enum.Parse<PrivacyOutcome>(outcomeName);

		Assert.Equal(expected, PrivacyCommand.FormatPublicPrivacyOutcome("bot1", setting, outcome));
	}

	[Theory]
	[InlineData(ECommunityPrivacy.Public, true)]
	[InlineData(ECommunityPrivacy.Private, false)]
	public void ShouldLogPublicPrivacyOutcome_OnlyMatchesPublic(ECommunityPrivacy value, bool expected) {
		Assert.Equal(expected, PrivacyCommand.ShouldLogPublicPrivacyOutcome(value));
	}

	[Fact]
	public void FormatReadFailed_ReportsReadFailure() {
		string result = PrivacyCommand.FormatReadFailed("bot1");

		Assert.Equal("<bot1> Failed to read current privacy settings.", result);
	}

	[Fact]
	public void FormatNotConnected_ReportsBotNotConnected() {
		string result = PrivacyCommand.FormatNotConnected("bot1");

		Assert.Equal("<bot1> Bot is not connected.", result);
	}

	[Fact]
	public void FormatBotNotFound_ReportsBotNotFound() {
		string result = PrivacyCommand.FormatBotNotFound("bot1");

		Assert.Equal("<bot1> Bot not found.", result);
	}
}
