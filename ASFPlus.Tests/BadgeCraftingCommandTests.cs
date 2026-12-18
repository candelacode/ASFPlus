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
	public async Task CraftAvailableBadgesAsync_ThirteenAcrossFourGames_StopsAtRequestedCount() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> {
			{ (730, false), 0 },
			{ (440, false), 0 },
			{ (570, false), 4 },
			{ (620, false), 3 }
		};
		var remaining = new Dictionary<int, int> {
			{ 730, 5 },
			{ 440, 5 },
			{ 570, 1 },
			{ 620, 2 }
		};

		var result = await BadgeCraftingCommand.CraftAvailableBadgesAsync(craftable, 13, CraftFrom(remaining));

		Assert.Equal(13, result.Crafted);
		Assert.Equal(13, result.Attempted);
		Assert.All(remaining.Values, left => Assert.Equal(0, left));
	}

	[Fact]
	public async Task CraftAvailableBadgesAsync_RepeatedLevelsOfSameGame_StopsAtRequestedCount() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> { { (730, false), 0 } };
		var remaining = new Dictionary<int, int> { { 730, 3 } };

		var result = await BadgeCraftingCommand.CraftAvailableBadgesAsync(craftable, 3, CraftFrom(remaining));

		Assert.Equal(3, result.Crafted);
		Assert.Equal(3, result.Attempted);
		Assert.Equal(0, remaining[730]);
	}

	[Fact]
	public async Task CraftAvailableBadgesAsync_OmittedCount_CraftsAllAvailable() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> { { (730, false), 0 } };
		var remaining = new Dictionary<int, int> { { 730, 3 } };

		var result = await BadgeCraftingCommand.CraftAvailableBadgesAsync(craftable, null, CraftFrom(remaining));

		Assert.Equal(3, result.Crafted);
		Assert.Equal(4, result.Attempted);
		Assert.Equal(0, remaining[730]);
	}

	[Fact]
	public async Task CraftAvailableBadgesAsync_CountLimited_SpansGames() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> {
			{ (730, false), 0 },
			{ (440, false), 0 }
		};
		var remaining = new Dictionary<int, int> {
			{ 730, 3 },
			{ 440, 3 }
		};

		var result = await BadgeCraftingCommand.CraftAvailableBadgesAsync(craftable, 2, CraftFrom(remaining));

		Assert.Equal(2, result.Crafted);
		Assert.Equal(2, result.Attempted);
		Assert.Equal(2, remaining[730]);
		Assert.Equal(2, remaining[440]);
	}

	[Fact]
	public async Task CraftAvailableBadgesAsync_AllFailed_ReportsZeroOfAttempted() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> {
			{ (730, false), 0 },
			{ (440, false), 0 },
			{ (570, false), 0 },
			{ (620, false), 0 }
		};

		var result = await BadgeCraftingCommand.CraftAvailableBadgesAsync(craftable, null, (_, _) => Task.FromResult(CraftAttemptOutcome.Rejected));

		Assert.Equal(0, result.Crafted);
		Assert.Equal(4, result.Attempted);
		Assert.Equal(4, result.Rejected);
		Assert.Equal("<bot1> Crafted 0/4 badge(s) successfully.", BadgeCraftingCommand.FormatCraftResult("bot1", result.Crafted, result.Attempted));
	}

	[Fact]
	public async Task CraftAvailableBadgesAsync_MixedPartialSuccess_ContinuesAfterFailure() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> {
			{ (730, false), 0 },
			{ (440, false), 0 }
		};
		var remaining = new Dictionary<int, int> {
			{ 730, 2 },
			{ 440, 0 }
		};

		var result = await BadgeCraftingCommand.CraftAvailableBadgesAsync(craftable, null, CraftFrom(remaining));

		Assert.Equal(2, result.Crafted);
		Assert.Equal(4, result.Attempted);
		Assert.Equal(0, remaining[730]);
		Assert.Equal("<bot1> Crafted 2/4 badge(s) successfully.", BadgeCraftingCommand.FormatCraftResult("bot1", result.Crafted, result.Attempted));
	}

	[Fact]
	public async Task CraftAvailableBadgesAsync_RespectsRemainingNormalLevelCapacity() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> { { (730, false), 3 } };
		var remaining = new Dictionary<int, int> { { 730, 10 } };

		var result = await BadgeCraftingCommand.CraftAvailableBadgesAsync(craftable, null, CraftFrom(remaining));

		Assert.Equal(2, result.Crafted);
		Assert.Equal(2, result.Attempted);
		Assert.Equal(8, remaining[730]);
	}

	[Fact]
	public async Task CraftAvailableBadgesAsync_FoilTargetCraftsOnce() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> { { (730, true), 1 } };
		var foilCrafted = 0;

		var result = await BadgeCraftingCommand.CraftAvailableBadgesAsync(
			craftable,
			null,
			(_, foil) => {
				if (!foil) {
					return Task.FromResult(CraftAttemptOutcome.Rejected);
				}

				foilCrafted++;
				return Task.FromResult(foilCrafted == 1 ? CraftAttemptOutcome.Crafted : CraftAttemptOutcome.Rejected);
			}
		);

		Assert.Equal(1, result.Crafted);
		Assert.Equal(1, result.Attempted);
		Assert.Equal(0, result.Rejected);
		Assert.Equal(1, foilCrafted);
	}

	[Fact]
	public async Task CraftAvailableBadgesAsync_RejectedTargetAttemptedOnceAndContinues() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> {
			{ (730, false), 0 },
			{ (440, false), 0 }
		};
		var attempts = new Dictionary<int, int>();

		var result = await BadgeCraftingCommand.CraftAvailableBadgesAsync(
			craftable,
			1,
			(appId, _) => {
				attempts[appId] = attempts.GetValueOrDefault(appId) + 1;

				return Task.FromResult(appId == 440 ? CraftAttemptOutcome.Crafted : CraftAttemptOutcome.Rejected);
			}
		);

		Assert.Equal(1, result.Crafted);
		Assert.Equal(2, result.Attempted);
		Assert.Equal(1, result.Rejected);
		Assert.Equal(1, attempts[730]);
		Assert.Equal(1, attempts[440]);
	}

	[Fact]
	public async Task CraftAvailableBadgesAsync_CancellationStopsFurtherAttempts() {
		var craftable = new Dictionary<(int AppId, bool Foil), int> {
			{ (730, false), 0 },
			{ (440, false), 0 }
		};
		using var cts = new CancellationTokenSource();
		int attempts = 0;

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => BadgeCraftingCommand.CraftAvailableBadgesAsync(
			craftable,
			null,
			async (_, _) => {
				attempts++;

				await cts.CancelAsync().ConfigureAwait(false);

				return CraftAttemptOutcome.Rejected;
			},
			cancellationToken: cts.Token
		));

		Assert.Equal(1, attempts);
	}

	private static Func<int, bool, Task<CraftAttemptOutcome>> CraftFrom(Dictionary<int, int> remaining) =>
		(appId, _) => {
			if (remaining.GetValueOrDefault(appId) <= 0) {
				return Task.FromResult(CraftAttemptOutcome.Rejected);
			}

			remaining[appId]--;

			return Task.FromResult(CraftAttemptOutcome.Crafted);
		};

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
