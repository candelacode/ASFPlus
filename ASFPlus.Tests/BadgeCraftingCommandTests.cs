using ASFPlus;
using ArchiSteamFarm.Steam;
using Xunit;

namespace ASFPlus.Tests;

public sealed class BadgeCraftingCommandTests {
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
	[InlineData("CRAFTBADGE", EAccess.Master, true)]
	[InlineData("CRAFTBADGES", EAccess.Master, true)]
	[InlineData("CB", EAccess.Master, true)]
	[InlineData("craftbadge", EAccess.Master, true)]
	[InlineData("CRAFTBADGE", EAccess.Operator, false)]
	[InlineData("CRAFTBADGE", EAccess.FamilySharing, false)]
	[InlineData("CRAFTBADGE", EAccess.None, false)]
	[InlineData("UNKNOWN", EAccess.Master, false)]
	public void IsBadgeCraftCommand_ChecksCommandAndAccess(string command, EAccess access, bool expected) {
		Assert.Equal(expected, ASFPlus.IsBadgeCraftCommand(command, access));
	}
}
