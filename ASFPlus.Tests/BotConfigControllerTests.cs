using System.Text.Json;
using ArchiSteamFarm.IPC.Responses;
using Microsoft.AspNetCore.Mvc;

namespace ASFPlus.Tests;

public sealed class BotConfigControllerTests {
	private static readonly JsonSerializerOptions JsonWebOptions = new(JsonSerializerDefaults.Web);

	[Fact]
	public async Task GetTemplatesAsync_ReturnsGenericResponseWithTemplates() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "template.json"), "{}");
			var controller = CreateController(home);

			var action = await controller.GetTemplatesAsync(CancellationToken.None);

			var result = Assert.IsType<OkObjectResult>(action.Result);
			var response = Assert.IsType<GenericResponse<IReadOnlyList<BotConfigTemplateResponse>>>(result.Value);
			Assert.True(response.Success);
			Assert.Equal("template", Assert.Single(response.Result!).BotName);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task CreateConfigAsync_NullRequestReturnsBadRequest() {
		string home = CreateHomeDirectory();

		try {
			var controller = CreateController(home);

			var action = await controller.CreateConfigAsync(null, CancellationToken.None);

			Assert.IsType<BadRequestObjectResult>(action.Result);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task CreateConfigAsync_ValidRequestReturnsCreatedJson() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "template.json"), "{}");
			var controller = CreateController(home);

			var action = await controller.CreateConfigAsync(
				new CreateBotConfigRequest("new-bot", "template", "secret"),
				CancellationToken.None);

			var result = Assert.IsType<OkObjectResult>(action.Result);
			var response = Assert.IsType<GenericResponse<BotConfigOperationResponse>>(result.Value);
			Assert.True(response.Success);
			Assert.Contains("\"SteamPassword\": \"secret\"", response.Result!.Json, StringComparison.Ordinal);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task CreateConfigAsync_InvalidNameReturnsBadRequest() {
		string home = CreateHomeDirectory();
		Directory.CreateDirectory(Path.Combine(home, "config"));

		try {
			var controller = CreateController(home);

			var action = await controller.CreateConfigAsync(
				new CreateBotConfigRequest("../outside", "template", "secret"),
				CancellationToken.None);

			Assert.IsType<BadRequestObjectResult>(action.Result);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task CreateConfigAsync_ExistingConfigReturnsConflict() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "template.json"), "{}");
			await File.WriteAllTextAsync(Path.Combine(config, "new-bot.zip"), "archive");
			var controller = CreateController(home);

			var action = await controller.CreateConfigAsync(
				new CreateBotConfigRequest("new-bot", "template", "secret"),
				CancellationToken.None);

			Assert.IsType<ConflictObjectResult>(action.Result);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public void GetStatuses_ReturnsStatusForEveryRequestedBot() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			File.WriteAllText(Path.Combine(config, "BOT1.JSON"), "{}");
			File.WriteAllText(Path.Combine(config, "bot2.zip"), "archive");
			var controller = CreateController(home);

			var action = controller.GetStatuses(new BotConfigStatusRequest(["bot1", "BOT2", "missing"]));

			var result = Assert.IsType<OkObjectResult>(action.Result);
			var response = Assert.IsType<GenericResponse<BotConfigStatusResponse>>(result.Value);
			Assert.True(response.Success);
			Assert.Equal(nameof(BotConfigState.Configured), response.Result!.Statuses["BOT1"]);
			Assert.Equal(nameof(BotConfigState.Zipped), response.Result.Statuses["bot2"]);
			Assert.Equal(nameof(BotConfigState.NotConfigured), response.Result.Statuses["missing"]);
			string json = JsonSerializer.Serialize(response.Result, JsonWebOptions);
			Assert.DoesNotContain("configDirectoryPath", json, StringComparison.OrdinalIgnoreCase);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public void GetStatuses_InvalidRequestReturnsBadRequest() {
		string home = CreateHomeDirectory();
		Directory.CreateDirectory(Path.Combine(home, "config"));

		try {
			var action = CreateController(home).GetStatuses(new BotConfigStatusRequest(["../outside"]));

			Assert.IsType<BadRequestObjectResult>(action.Result);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task InspectLevelUpConfigAsync_ReturnsOnlySafeMetadata() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(
				Path.Combine(config, "bot1.json"),
				"{\"SteamPassword\":\"secret-value\",\"SendCSItems\":true}");

			var action = await CreateController(home).InspectLevelUpConfigAsync(
				new LevelUpConfigInspectionRequest("bot1"),
				CancellationToken.None);

			var result = Assert.IsType<OkObjectResult>(action.Result);
			var response = Assert.IsType<GenericResponse<LevelUpConfigInspectionResponse>>(result.Value);
			Assert.True(response.Result!.Exists);
			Assert.True(response.Result.IsValidJson);
			Assert.True(response.Result.HasSendCSItems);
			Assert.True(response.Result.SendCSItems);
			Assert.DoesNotContain("secret-value", JsonSerializer.Serialize(response.Result), StringComparison.Ordinal);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}
	[Fact]
	public async Task UpdateLevelUpPreferencesAsync_ValidRequestReturnsOperationResult() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "bot1.json"), "{\"FarmingPreferences\":4}");

			var action = await CreateController(home).UpdateLevelUpPreferencesAsync(
				new UpdateBotConfigPreferencesRequest("bot1", 0, 1, null, null),
				CancellationToken.None);

			var result = Assert.IsType<OkObjectResult>(action.Result);
			var response = Assert.IsType<GenericResponse<BotConfigOperationResponse>>(result.Value);
			Assert.True(response.Success);
			Assert.True(response.Result!.Changed);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task UpdateLevelUpPreferencesAsync_InvalidConfigReturnsUnprocessableEntity() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "bot1.json"), "not json");

			var action = await CreateController(home).UpdateLevelUpPreferencesAsync(
				new UpdateBotConfigPreferencesRequest("bot1", 0, 1, null, null),
				CancellationToken.None);

			Assert.IsType<UnprocessableEntityObjectResult>(action.Result);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}
	private static BotConfigController CreateController(string home)
		=> new(new BotConfigService(new AsfConfigDirectory(home)));

	private static string CreateHomeDirectory() {
		string path = Path.Combine(Path.GetTempPath(), $"asfplus-controller-{Guid.NewGuid():N}");
		Directory.CreateDirectory(path);
		return path;
	}
}
