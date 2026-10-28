namespace ASFPlus.Tests;

public class BotManagementServiceTests {
	[Fact]
	public async Task EnableBotAsync_NullBotName_ThrowsArgumentException() {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.EnableBotAsync(null!));
	}

	[Theory]
	[InlineData("")]
	[InlineData("../outside")]
	[InlineData(@"..\outside")]
	public async Task EnableBotAsync_InvalidBotName_ThrowsArgumentException(string botName) {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.EnableBotAsync(botName));
	}

	[Fact]
	public async Task DisableBotAsync_NullBotName_ThrowsArgumentException() {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.DisableBotAsync(null!));
	}

	[Theory]
	[InlineData("")]
	[InlineData("../outside")]
	[InlineData(@"..\outside")]
	public async Task DisableBotAsync_InvalidBotName_ThrowsArgumentException(string botName) {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.DisableBotAsync(botName));
	}

	[Fact]
	public async Task GetAllBotsStatusAsync_ReturnsList() {
		var service = new BotManagementService();

		var result = await service.GetAllBotsStatusAsync();

		Assert.NotNull(result);
	}

	[Fact]
	public async Task GetAllBotsStatusAsync_MissingConfigDirectory_ReturnsEmpty() {
		string tempDirectory = Path.Combine(Path.GetTempPath(), $"asfplus-tests-{Guid.NewGuid():N}");
		Directory.CreateDirectory(tempDirectory);

		try {
			var service = new BotManagementService(new AsfConfigDirectory(tempDirectory));

			var enabled = await service.GetEnabledBotsAsync();
			var disabled = await service.GetDisabledBotsAsync();

			Assert.Empty(enabled);
			Assert.Empty(disabled);
		} finally {
			Directory.Delete(tempDirectory, recursive: true);
		}
	}

	[Fact]
	public async Task IsBotEnabledAsync_MatchesBotNameCaseInsensitively() {
		string tempDirectory = Path.Combine(Path.GetTempPath(), $"asfplus-tests-{Guid.NewGuid():N}");
		string configDirectory = Path.Combine(tempDirectory, "config");
		Directory.CreateDirectory(configDirectory);

		try {
			await File.WriteAllTextAsync(Path.Combine(configDirectory, "Bot.One.JSON"), "{}");
			var service = new BotManagementService(new AsfConfigDirectory(tempDirectory));

			var result = await service.IsBotEnabledAsync("bot.one");

			Assert.True(result);
		} finally {
			Directory.Delete(tempDirectory, recursive: true);
		}
	}

	[Fact]
	public async Task IsBotEnabledAsync_NullBotName_ThrowsArgumentException() {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.IsBotEnabledAsync(null!));
	}

	[Theory]
	[InlineData("")]
	[InlineData("../outside")]
	[InlineData(@"..\outside")]
	public async Task IsBotEnabledAsync_InvalidBotName_ThrowsArgumentException(string botName) {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.IsBotEnabledAsync(botName));
	}
}
