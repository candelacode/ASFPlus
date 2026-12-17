using ArchiSteamFarm.Steam;
using SteamKit2;

namespace ASFPlus.Tests;

public sealed class FriendInviteCommandTests {
	[Theory]
	[InlineData("ADDFRIEND", EBotUserAccess.Master, true)]
	[InlineData("ADDFRIEND", EBotUserAccess.Owner, true)]
	[InlineData("addfriend", EBotUserAccess.Master, true)]
	[InlineData("AddFriend", EBotUserAccess.Master, true)]
	[InlineData("ADDFRIEND", EBotUserAccess.Operator, false)]
	[InlineData("ADDFRIEND", EBotUserAccess.FamilySharing, false)]
	[InlineData("ADDFRIEND", EBotUserAccess.None, false)]
	[InlineData("AF", EBotUserAccess.Master, false)]
	[InlineData("UNKNOWN", EBotUserAccess.Master, false)]
	public void IsAddFriendCommand_ChecksCommandAndAccess(string command, EBotUserAccess access, bool expected) {
		Assert.Equal(expected, ASFPlus.IsAddFriendCommand(command, access));
	}

	[Fact]
	public void TryParseAddFriendArgs_ValidArgs_ReturnsBotNameAndSteamId() {
		string[] args = { "ADDFRIEND", "TestBot", "76561198000000042" };

		Assert.True(FriendInviteCommand.TryParseAddFriendArgs(args, out string? botName, out ulong? steamId));
		Assert.Equal("TestBot", botName);
		Assert.Equal<ulong?>(76561198000000042, steamId);
	}

	[Fact]
	public void TryParseAddFriendArgs_MissingSteamId_ReturnsFalse() {
		Assert.False(FriendInviteCommand.TryParseAddFriendArgs(["ADDFRIEND", "TestBot"], out _, out ulong? steamId));
		Assert.Null(steamId);
	}

	[Fact]
	public void TryParseAddFriendArgs_NoTargetArgs_ReturnsFalse() {
		Assert.False(FriendInviteCommand.TryParseAddFriendArgs(["ADDFRIEND"], out _, out ulong? steamId));
		Assert.Null(steamId);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void TryParseAddFriendArgs_EmptyBotName_ReturnsFalse(string botName) {
		Assert.False(FriendInviteCommand.TryParseAddFriendArgs(["ADDFRIEND", botName, "76561198000000042"], out _, out _));
	}

	[Theory]
	[InlineData("not-a-number")]
	[InlineData("0")]
	[InlineData("-1")]
	[InlineData("")]
	[InlineData("76561198000000042.5")]
	public void TryParseAddFriendArgs_InvalidSteamId_ReturnsFalse(string steamId) {
		Assert.False(FriendInviteCommand.TryParseAddFriendArgs(["ADDFRIEND", "TestBot", steamId], out _, out ulong? parsed));
		Assert.Null(parsed);
	}

	[Fact]
	public void FormatSuccess_ContainsOkMarker() {
		string result = FriendInviteCommand.FormatSuccess("TestBot");

		Assert.Equal("<TestBot> OK", result);
		Assert.True(FriendInviteCommand.IsSuccessReply(result));
		Assert.False(FriendInviteCommand.IsErrorReply(result));
	}

	[Fact]
	public void FormatAlreadyFriends_ContainsOkMarker() {
		string result = FriendInviteCommand.FormatAlreadyFriends("TestBot");

		Assert.Contains("OK", result, StringComparison.OrdinalIgnoreCase);
		Assert.True(FriendInviteCommand.IsSuccessReply(result));
		Assert.False(FriendInviteCommand.IsErrorReply(result));
	}

	[Theory]
	[InlineData("Invite could not be sent.")]
	[InlineData("Cannot add itself as a friend.")]
	public void FormatError_IncludesErrorPrefix(string reason) {
		string result = FriendInviteCommand.FormatError("TestBot", reason);

		Assert.Equal($"<TestBot> Error: {reason}", result);
		Assert.True(FriendInviteCommand.IsErrorReply(result));
		Assert.False(FriendInviteCommand.IsSuccessReply(result));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void IsErrorReply_NullOrEmpty_ReturnsFalse(string? reply) {
		Assert.False(FriendInviteCommand.IsErrorReply(reply));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void IsSuccessReply_NullOrEmpty_ReturnsFalse(string? reply) {
		Assert.False(FriendInviteCommand.IsSuccessReply(reply));
	}

	[Theory]
	[InlineData(EFriendRelationship.Friend)]
	[InlineData(EFriendRelationship.RequestInitiator)]
	public void ShouldSkipInvite_AlreadyFriendsOrInvited_ReturnsTrue(EFriendRelationship relationship) {
		Assert.True(FriendInviteCommand.ShouldSkipInvite(relationship));
	}

	[Theory]
	[InlineData(EFriendRelationship.None)]
	[InlineData(EFriendRelationship.Blocked)]
	[InlineData(EFriendRelationship.RequestRecipient)]
	[InlineData(EFriendRelationship.Ignored)]
	public void ShouldSkipInvite_NotFriends_ReturnsFalse(EFriendRelationship relationship) {
		Assert.False(FriendInviteCommand.ShouldSkipInvite(relationship));
	}

	[Fact]
	public void FormatUsage_DescribesSyntax() {
		Assert.Equal("<TestBot> Usage: ADDFRIEND <botName> <steamId>", FriendInviteCommand.FormatUsage("TestBot"));
	}

	[Fact]
	public void FormatBotNotFound_ReportsMissingBot() {
		Assert.Equal("<TestBot> Bot not found.", FriendInviteCommand.FormatBotNotFound("TestBot"));
	}

	[Fact]
	public void FormatBotNotLoaded_NamesRequestedBotWithErrorMarker() {
		string result = FriendInviteCommand.FormatBotNotLoaded("TestBot");

		Assert.Equal("<TestBot> Error: Bot not found (not loaded in ASF; it may be disabled).", result);
		Assert.True(FriendInviteCommand.IsErrorReply(result));
		Assert.False(FriendInviteCommand.IsSuccessReply(result));
	}

	[Fact]
	public void FormatNotConnected_ReportsDisconnectedBotAsError() {
		string result = FriendInviteCommand.FormatNotConnected("TestBot");

		Assert.Equal("<TestBot> Error: Bot is not connected.", result);
		Assert.True(FriendInviteCommand.IsErrorReply(result));
		Assert.False(FriendInviteCommand.IsSuccessReply(result));
	}
}
