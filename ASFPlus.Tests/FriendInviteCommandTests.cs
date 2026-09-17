using ASFPlus;
using ArchiSteamFarm.Steam;
using SteamKit2;
using Xunit;

namespace ASFPlus.Tests;

public sealed class FriendInviteCommandTests {
	[Theory]
	[InlineData("ADDFRIEND", EAccess.Master, true)]
	[InlineData("ADDFRIEND", EAccess.Owner, true)]
	[InlineData("addfriend", EAccess.Master, true)]
	[InlineData("AddFriend", EAccess.Master, true)]
	[InlineData("ADDFRIEND", EAccess.Operator, false)]
	[InlineData("ADDFRIEND", EAccess.FamilySharing, false)]
	[InlineData("ADDFRIEND", EAccess.None, false)]
	[InlineData("AF", EAccess.Master, false)]
	[InlineData("UNKNOWN", EAccess.Master, false)]
	public void IsAddFriendCommand_ChecksCommandAndAccess(string command, EAccess access, bool expected) {
		Assert.Equal(expected, ASFPlus.IsAddFriendCommand(command, access));
	}

	[Fact]
	public void TryParseAddFriendArgs_ValidArgs_ReturnsBotNameAndSteamId() {
		string[] args = { "ADDFRIEND", "soymongolo69", "76561198705253879" };

		Assert.True(FriendInviteCommand.TryParseAddFriendArgs(args, out string? botName, out ulong? steamId));
		Assert.Equal("soymongolo69", botName);
		Assert.Equal<ulong?>(76561198705253879, steamId);
	}

	[Fact]
	public void TryParseAddFriendArgs_MissingSteamId_ReturnsFalse() {
		Assert.False(FriendInviteCommand.TryParseAddFriendArgs(["ADDFRIEND", "soymongolo69"], out _, out ulong? steamId));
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
		Assert.False(FriendInviteCommand.TryParseAddFriendArgs(["ADDFRIEND", botName, "76561198705253879"], out _, out _));
	}

	[Theory]
	[InlineData("not-a-number")]
	[InlineData("0")]
	[InlineData("-1")]
	[InlineData("")]
	[InlineData("76561198705253879.5")]
	public void TryParseAddFriendArgs_InvalidSteamId_ReturnsFalse(string steamId) {
		Assert.False(FriendInviteCommand.TryParseAddFriendArgs(["ADDFRIEND", "soymongolo69", steamId], out _, out ulong? parsed));
		Assert.Null(parsed);
	}

	[Fact]
	public void FormatSuccess_ContainsOkMarker() {
		string result = FriendInviteCommand.FormatSuccess("soymongolo69");

		Assert.Equal("<soymongolo69> OK", result);
		Assert.True(FriendInviteCommand.IsSuccessReply(result));
		Assert.False(FriendInviteCommand.IsErrorReply(result));
	}

	[Fact]
	public void FormatAlreadyFriends_ContainsOkMarker() {
		string result = FriendInviteCommand.FormatAlreadyFriends("soymongolo69");

		Assert.Contains("OK", result, StringComparison.OrdinalIgnoreCase);
		Assert.True(FriendInviteCommand.IsSuccessReply(result));
		Assert.False(FriendInviteCommand.IsErrorReply(result));
	}

	[Theory]
	[InlineData("Invite could not be sent.")]
	[InlineData("Cannot add itself as a friend.")]
	public void FormatError_IncludesErrorPrefix(string reason) {
		string result = FriendInviteCommand.FormatError("soymongolo69", reason);

		Assert.Equal($"<soymongolo69> Error: {reason}", result);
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
		Assert.Equal("<soymongolo69> Usage: ADDFRIEND <botName> <steamId>", FriendInviteCommand.FormatUsage("soymongolo69"));
	}

	[Fact]
	public void FormatBotNotFound_ReportsMissingBot() {
		Assert.Equal("<soymongolo69> Bot not found.", FriendInviteCommand.FormatBotNotFound("soymongolo69"));
	}

	[Fact]
	public void FormatNotConnected_ReportsDisconnectedBot() {
		Assert.Equal("<soymongolo69> Bot is not connected.", FriendInviteCommand.FormatNotConnected("soymongolo69"));
	}
}
