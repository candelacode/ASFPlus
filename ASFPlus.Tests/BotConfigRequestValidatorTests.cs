namespace ASFPlus.Tests;

public sealed class BotConfigRequestValidatorTests {
	[Theory]
	[InlineData("")]
	[InlineData(" ")]
	[InlineData(".hidden")]
	[InlineData("ASF")]
	[InlineData("../outside")]
	[InlineData(@"..\outside")]
	[InlineData(@"C:\bots\outside")]
	public void IsValidBotName_RejectsEmptyReservedOrPathLikeNames(string botName) {
		Assert.False(BotConfigRequestValidator.IsValidBotName(botName));
	}

	[Fact]
	public void IsValidBotName_RejectsNull() {
		Assert.False(BotConfigRequestValidator.IsValidBotName(null));
	}

	[Theory]
	[InlineData("bot-1")]
	[InlineData("bot.name")]
	public void IsValidBotName_AcceptsValidNames(string botName) {
		Assert.True(BotConfigRequestValidator.IsValidBotName(botName));
	}

	[Fact]
	public void ValidateCreateRequest_RejectsNullRequest() {
		Assert.Equal("Config creation request is required.", BotConfigRequestValidator.ValidateCreateRequest(null));
	}

	[Theory]
	[InlineData("", "template", "password")]
	[InlineData("bot", "../template", "password")]
	[InlineData("bot", "template", " ")]
	public void ValidateCreateRequest_RejectsMalformedInputs(string botName, string templateBotName, string password) {
		var request = new CreateBotConfigRequest(botName, templateBotName, password);

		Assert.NotNull(BotConfigRequestValidator.ValidateCreateRequest(request));
	}

	[Fact]
	public void ValidateCreateRequest_AcceptsValidRequest() {
		var request = new CreateBotConfigRequest("new-bot", "template-bot", "password");

		Assert.Null(BotConfigRequestValidator.ValidateCreateRequest(request));
	}

	[Fact]
	public void ValidateStatusRequest_RejectsNullRequest() {
		Assert.Equal("Bot names are required.", BotConfigRequestValidator.ValidateStatusRequest(null));
	}

	[Fact]
	public void ValidateStatusRequest_RejectsInvalidNameInBatch() {
		var request = new BotConfigStatusRequest(["valid-bot", "../outside"]);

		Assert.NotNull(BotConfigRequestValidator.ValidateStatusRequest(request));
	}

	[Fact]
	public void ValidateInspectionRequest_RejectsMissingBotName() {
		Assert.NotNull(BotConfigRequestValidator.ValidateInspectionRequest(new LevelUpConfigInspectionRequest(" ")));
	}

	[Fact]
	public void ValidatePreferencesRequest_RejectsPathTraversal() {
		var request = new UpdateBotConfigPreferencesRequest("../outside", 4, 1, null, null);

		Assert.NotNull(BotConfigRequestValidator.ValidatePreferencesRequest(request));
	}

	[Fact]
	public void ValidateCraftBadgesRequest_RejectsNullRequest() {
		Assert.Equal("Badge craft request is required.", BotConfigRequestValidator.ValidateCraftBadgesRequest(null));
	}

	[Theory]
	[InlineData("")]
	[InlineData(" ")]
	[InlineData(".hidden")]
	[InlineData("ASF")]
	[InlineData("../outside")]
	public void ValidateCraftBadgesRequest_RejectsInvalidBotName(string botName) {
		var request = new CraftBadgesRequest(botName);

		Assert.Equal("Bot name is required and must be a valid ASF bot name.", BotConfigRequestValidator.ValidateCraftBadgesRequest(request));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public void ValidateCraftBadgesRequest_RejectsNonPositiveCount(int count) {
		var request = new CraftBadgesRequest("bot1", count);

		Assert.Equal("Badge count must be a positive integer when provided.", BotConfigRequestValidator.ValidateCraftBadgesRequest(request));
	}

	[Theory]
	[InlineData(null)]
	[InlineData(1)]
	[InlineData(30)]
	public void ValidateCraftBadgesRequest_AcceptsValidRequest(int? count) {
		var request = new CraftBadgesRequest("bot1", count);

		Assert.Null(BotConfigRequestValidator.ValidateCraftBadgesRequest(request));
	}
}
