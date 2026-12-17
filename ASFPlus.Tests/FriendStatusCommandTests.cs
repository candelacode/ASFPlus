using ArchiSteamFarm.Steam;
using SteamKit2;

namespace ASFPlus.Tests;

public sealed class FriendStatusCommandTests {
	[Theory]
	[InlineData("FRIENDSTATUS", EBotUserAccess.Master, true)]
	[InlineData("FRIENDSTATUS", EBotUserAccess.Owner, true)]
	[InlineData("friendstatus", EBotUserAccess.Master, true)]
	[InlineData("FriendStatus", EBotUserAccess.Master, true)]
	[InlineData("FRIENDSTATUS", EBotUserAccess.Operator, false)]
	[InlineData("FRIENDSTATUS", EBotUserAccess.FamilySharing, false)]
	[InlineData("FRIENDSTATUS", EBotUserAccess.None, false)]
	[InlineData("FS", EBotUserAccess.Master, false)]
	[InlineData("ADDFRIEND", EBotUserAccess.Master, false)]
	[InlineData("UNKNOWN", EBotUserAccess.Master, false)]
	public void IsFriendStatusCommand_ChecksCommandAndAccess(string command, EBotUserAccess access, bool expected) {
		Assert.Equal(expected, ASFPlus.IsFriendStatusCommand(command, access));
	}

	[Theory]
	[InlineData(EFriendRelationship.Friend, "Friend")]
	[InlineData(EFriendRelationship.RequestInitiator, "RequestInitiator")]
	[InlineData(EFriendRelationship.RequestRecipient, "RequestRecipient")]
	[InlineData(EFriendRelationship.None, "None")]
	[InlineData(EFriendRelationship.Blocked, "Blocked")]
	[InlineData(EFriendRelationship.Ignored, "Ignored")]
	[InlineData(EFriendRelationship.IgnoredFriend, "Suggested")]
	public void FormatFriendRelationship_MapsKnownTokens(EFriendRelationship relationship, string expectedToken) {
		string result = FriendInviteCommand.FormatFriendRelationship("TestBot", relationship);

		Assert.Equal($"<TestBot> {expectedToken}", result);
		Assert.False(FriendInviteCommand.IsErrorReply(result));
	}

	[Fact]
	public void FormatFriendRelationship_MapsUndefinedValueToUnknown() {
		string result = FriendInviteCommand.FormatFriendRelationship("TestBot", (EFriendRelationship) 999);

		Assert.Equal("<TestBot> Unknown", result);
	}

	[Fact]
	public void FormatFriendStatusUsage_DescribesSyntax() {
		Assert.Equal("<TestBot> Usage: FRIENDSTATUS <botName> <steamId>", FriendInviteCommand.FormatFriendStatusUsage("TestBot"));
	}

	[Fact]
	public void TryParseAddFriendArgs_FriendStatusArgs_ReturnsBotNameAndSteamId() {
		string[] args = { "FRIENDSTATUS", "TestBot", "76561198000000042" };

		Assert.True(FriendInviteCommand.TryParseAddFriendArgs(args, out string? botName, out ulong? steamId));
		Assert.Equal("TestBot", botName);
		Assert.Equal<ulong?>(76561198000000042, steamId);
	}

	[Theory]
	[InlineData("FRIENDSTATUS")]
	[InlineData("FRIENDSTATUS", "TestBot")]
	[InlineData("FRIENDSTATUS", "TestBot", "0")]
	[InlineData("FRIENDSTATUS", "TestBot", "-1")]
	[InlineData("FRIENDSTATUS", "TestBot", "not-a-number")]
	[InlineData("FRIENDSTATUS", "", "76561198000000042")]
	public void TryParseAddFriendArgs_FriendStatusMalformedArgs_ReturnsFalse(params string[] args) {
		Assert.False(FriendInviteCommand.TryParseAddFriendArgs(args, out _, out _));
	}

	[Fact]
	public void GetFriendStatusReply_ConnectedBotReadsRelationshipOnce() {
		const ulong steamId = 76561198000000042;
		var reads = 0;

		string result = FriendInviteCommand.GetFriendStatusReply(
			"TestBot",
			isConnectedAndLoggedOn: true,
			getRelationship: id => {
				reads++;
				Assert.Equal(steamId, id);

				return EFriendRelationship.Friend;
			},
			steamId);

		Assert.Equal("<TestBot> Friend", result);
		Assert.Equal(1, reads);
	}

	[Fact]
	public void GetFriendStatusReply_DisconnectedBotDoesNotReadRelationship() {
		var readRelationship = false;

		string result = FriendInviteCommand.GetFriendStatusReply(
			"TestBot",
			isConnectedAndLoggedOn: false,
			getRelationship: _ => {
				readRelationship = true;

				return EFriendRelationship.Friend;
			},
			steamId: 76561198000000042);

		Assert.Equal("<TestBot> Error: Bot is not connected.", result);
		Assert.False(readRelationship);
	}

	[Fact]
	public void FormatBotNotLoaded_UsesRequestedBotNameForFriendCommands() {
		string result = FriendInviteCommand.FormatBotNotLoaded("soymongolo693");

		Assert.Equal("<soymongolo693> Error: Bot not found (not loaded in ASF; it may be disabled).", result);
		Assert.True(FriendInviteCommand.IsErrorReply(result));
	}
}
