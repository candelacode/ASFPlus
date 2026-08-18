using System;
using System.IO;
using System.Threading.Tasks;
using ASFPlus;
using Xunit;

namespace ASFPlus.Tests;

public class BotManagementServiceTests {
	[Fact]
	public async Task EnableBotAsync_NullBotName_ThrowsArgumentException() {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.EnableBotAsync(null!));
	}

	[Fact]
	public async Task EnableBotAsync_EmptyBotName_ThrowsArgumentException() {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.EnableBotAsync(string.Empty));
	}

	[Fact]
	public async Task DisableBotAsync_NullBotName_ThrowsArgumentException() {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.DisableBotAsync(null!));
	}

	[Fact]
	public async Task DisableBotAsync_EmptyBotName_ThrowsArgumentException() {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.DisableBotAsync(string.Empty));
	}

	[Fact]
	public async Task GetAllBotsStatusAsync_ReturnsList() {
		var service = new BotManagementService();

		// This should return a list (possibly empty) without throwing
		var result = await service.GetAllBotsStatusAsync();

		Assert.NotNull(result);
	}

	[Fact]
	public async Task GetAllBotsStatusAsync_MissingConfigDirectory_ReturnsEmpty() {
		string originalDirectory = Directory.GetCurrentDirectory();
		string emptyDirectory = Path.Combine(Path.GetTempPath(), $"asfplus-tests-{Guid.NewGuid():N}");
		Directory.CreateDirectory(emptyDirectory);

		try {
			Directory.SetCurrentDirectory(emptyDirectory);

			var service = new BotManagementService();

			var enabled = await service.GetEnabledBotsAsync();
			var disabled = await service.GetDisabledBotsAsync();

			Assert.Empty(enabled);
			Assert.Empty(disabled);
		} finally {
			Directory.SetCurrentDirectory(originalDirectory);
			Directory.Delete(emptyDirectory, recursive: true);
		}
	}

	[Fact]
	public async Task IsBotEnabledAsync_NullBotName_ThrowsArgumentException() {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.IsBotEnabledAsync(null!));
	}

	[Fact]
	public async Task IsBotEnabledAsync_EmptyBotName_ThrowsArgumentException() {
		var service = new BotManagementService();

		await Assert.ThrowsAsync<ArgumentException>(() => service.IsBotEnabledAsync(string.Empty));
	}
}
