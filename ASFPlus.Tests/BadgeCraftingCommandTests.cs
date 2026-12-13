using ArchiSteamFarm.Steam;

namespace ASFPlus.Tests;

public sealed class BadgeCraftingCommandTests {
	private static readonly string[] NoCountArgs = { "CB" };
	private static readonly string[] ValidCountArgs = { "CB", "2" };
	private static readonly string[] NamedBotArgs = { "CRAFTBADGES", "TestBot" };
	private static readonly string[] NamedBotCountArgs = { "CRAFTBADGES", "TestBot", "2" };
	private static readonly string[] NamedBotAbcArgs = { "CB", "abc" };

	[Fact]
	public void FormatCraftResult_ReportsSuccessAndTotal() {
		string result = BadgeCraftingCommand.FormatCraftResult("bot1", 2, 5);

		Assert.Equal("<bot1> Crafted 2/5 badge(s) successfully.", result);
	}

	[Fact]
	public void FormatCraftResult_AllSucceeded() {
		string result = BadgeCraftingCommand.FormatCraftResult("bot1", 3, 3);

		Assert.Equal("<bot1> Crafted 3/3 badge(s) successfully.", result);
	}

	[Fact]
	public void FormatCraftResult_NoneSucceeded() {
		string result = BadgeCraftingCommand.FormatCraftResult("bot1", 0, 4);

		Assert.Equal("<bot1> Crafted 0/4 badge(s) successfully.", result);
	}

	[Theory]
	[InlineData("CRAFTBADGE", EBotUserAccess.Master, true)]
	[InlineData("CRAFTBADGES", EBotUserAccess.Master, true)]
	[InlineData("CB", EBotUserAccess.Master, true)]
	[InlineData("craftbadge", EBotUserAccess.Master, true)]
	[InlineData("CRAFTBADGE", EBotUserAccess.Operator, false)]
	[InlineData("CRAFTBADGE", EBotUserAccess.FamilySharing, false)]
	[InlineData("CRAFTBADGE", EBotUserAccess.None, false)]
	[InlineData("UNKNOWN", EBotUserAccess.Master, false)]
	public void IsBadgeCraftCommand_ChecksCommandAndAccess(string command, EBotUserAccess access, bool expected) {
		Assert.Equal(expected, ASFPlus.IsBadgeCraftCommand(command, access));
	}

	[Fact]
	public void TryParseBadgeCraftCount_NoCount_PassesNull() {
		Assert.True(ASFPlus.TryParseBadgeCraftCount(NoCountArgs, out int? count));
		Assert.Null(count);
	}

	[Fact]
	public void TryParseBadgeCraftCount_ValidCount_PassesParsedCount() {
		Assert.True(ASFPlus.TryParseBadgeCraftCount(ValidCountArgs, out int? count));
		Assert.Equal(2, count);
	}

	[Theory]
	[InlineData("abc")]
	[InlineData("0")]
	[InlineData("-1")]
	[InlineData("")]
	public void TryParseBadgeCraftCount_InvalidCount_ReturnsFalse(string value) {
		Assert.False(ASFPlus.TryParseBadgeCraftCount(new[] { "CB", value }, out int? count));
		Assert.Null(count);
	}

	[Fact]
	public void TryParseCraftCommandArgs_NoArgs_ReceivingBotAllBadges() {
		Assert.True(ASFPlus.TryParseCraftCommandArgs(NoCountArgs, out string? botName, out int? count));
		Assert.Null(botName);
		Assert.Null(count);
	}

	[Fact]
	public void TryParseCraftCommandArgs_NumericFirstArg_BareCountForReceivingBot() {
		Assert.True(ASFPlus.TryParseCraftCommandArgs(ValidCountArgs, out string? botName, out int? count));
		Assert.Null(botName);
		Assert.Equal(2, count);
	}

	[Theory]
	[InlineData("0")]
	[InlineData("-1")]
	public void TryParseCraftCommandArgs_NonPositiveFirstArg_InvalidCount(string value) {
		Assert.False(ASFPlus.TryParseCraftCommandArgs(new[] { "CB", value }, out string? botName, out int? count));
		Assert.Null(botName);
		Assert.Null(count);
	}

	[Fact]
	public void TryParseCraftCommandArgs_BotNameOnly_NamedBotAllBadges() {
		Assert.True(ASFPlus.TryParseCraftCommandArgs(NamedBotArgs, out string? botName, out int? count));
		Assert.Equal("TestBot", botName);
		Assert.Null(count);
	}

	[Fact]
	public void TryParseCraftCommandArgs_BotNameWithCount_NamedBotCapped() {
		Assert.True(ASFPlus.TryParseCraftCommandArgs(NamedBotCountArgs, out string? botName, out int? count));
		Assert.Equal("TestBot", botName);
		Assert.Equal(2, count);
	}

	[Theory]
	[InlineData("0")]
	[InlineData("-1")]
	[InlineData("abc")]
	public void TryParseCraftCommandArgs_BotNameWithInvalidCount_ReturnsFalse(string value) {
		Assert.False(ASFPlus.TryParseCraftCommandArgs(new[] { "CRAFTBADGES", "TestBot", value }, out string? botName, out int? count));
	}

	[Fact]
	public void TryParseCraftCommandArgs_NonNumericFirstArg_IsBotNameNotCount() {
		Assert.True(ASFPlus.TryParseCraftCommandArgs(NamedBotAbcArgs, out string? botName, out int? _));
		Assert.Equal("abc", botName);
	}

	[Theory]
	[InlineData("2", 2)]
	[InlineData("10", 10)]
	public void TryParseCount_ValidCount_PassesParsedCount(string value, int expected) {
		Assert.True(ASFPlus.TryParseCount(value, out int? count));
		Assert.Equal(expected, count);
	}

	[Theory]
	[InlineData("0")]
	[InlineData("-1")]
	[InlineData("abc")]
	[InlineData("")]
	public void TryParseCount_InvalidCount_ReturnsFalse(string value) {
		Assert.False(ASFPlus.TryParseCount(value, out int? count));
		Assert.Null(count);
	}
	[Fact]
	public void GetCappedCount_NoCount_ReturnsTotal() {
		Assert.Equal(3, BadgeCraftingCommand.GetCappedCount(3, null));
	}

	[Fact]
	public void GetCappedCount_CountBelowTotal_ReturnsCount() {
		Assert.Equal(2, BadgeCraftingCommand.GetCappedCount(3, 2));
	}

	[Fact]
	public void GetCappedCount_CountAboveTotal_CapsAtTotal() {
		Assert.Equal(3, BadgeCraftingCommand.GetCappedCount(3, 10));
	}

	[Fact]
	public void GetCappedCount_CountEqualsTotal_ReturnsTotal() {
		Assert.Equal(3, BadgeCraftingCommand.GetCappedCount(3, 3));
	}

	[Fact]
	public void CappedCount_UsedAsReportedTotal() {
		int capped = BadgeCraftingCommand.GetCappedCount(3, 2);

		Assert.Equal(2, capped);
		Assert.Equal("<bot1> Crafted 1/2 badge(s) successfully.", BadgeCraftingCommand.FormatCraftResult("bot1", 1, capped));
	}

	[Theory]
	[InlineData("Bot is not connected.")]
	[InlineData("No craftable badges found.")]
	[InlineData("Failed to fetch craftable badges (network error).")]
	[InlineData("Invalid badge count.")]
	public void FormatError_IncludesErrorPrefix(string reason) {
		string result = BadgeCraftingCommand.FormatError("bot1", reason);

		Assert.Equal($"<bot1> Error: {reason}", result);
		Assert.True(BadgeCraftingCommand.IsErrorReply(result));
	}

	[Fact]
	public void IsErrorReply_SuccessReply_ReturnsFalse() {
		Assert.False(BadgeCraftingCommand.IsErrorReply(BadgeCraftingCommand.FormatCraftResult("bot1", 2, 2)));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void IsErrorReply_NullOrEmpty_ReturnsFalse(string? reply) {
		Assert.False(BadgeCraftingCommand.IsErrorReply(reply));
	}
}
