using System.Text.Json;

namespace ASFPlus.Tests;

public sealed class BotConfigServiceTests {
	private static readonly JsonSerializerOptions JsonWebOptions = new(JsonSerializerDefaults.Web);

	[Fact]
	public async Task GetTemplatesAsync_ExcludesGlobalConfigAndSortsCaseInsensitively() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "zeta.json"), "{\"Enabled\":true}");
			await File.WriteAllTextAsync(Path.Combine(config, "ASF.json"), "{\"IPC\":true}");
			await File.WriteAllTextAsync(Path.Combine(config, "Alpha.JSON"), "{\"Enabled\":false}");
			var service = new BotConfigService(new AsfConfigDirectory(home));

			var result = await service.GetTemplatesAsync();

			Assert.Equal(["Alpha", "zeta"], result.Select(template => template.BotName));
			Assert.Equal("{\"Enabled\":false}", result[0].Json);
			Assert.Equal("{\"Enabled\":true}", result[1].Json);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task GetTemplatesAsync_MissingDirectoryReturnsEmpty() {
		string home = CreateHomeDirectory();

		try {
			var result = await new BotConfigService(new AsfConfigDirectory(home)).GetTemplatesAsync();

			Assert.Empty(result);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task CreateConfigAsync_CopiesOnlySupportedPropertiesAndDefaults() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(
				Path.Combine(config, "template.json"),
				"{\"AcceptGifts\":false,\"Enabled\":true,\"FarmingPreferences\":7,\"OnlineStatus\":0,\"TradingPreferences\":3,\"SteamPassword\":\"old-secret\"}");
			var service = new BotConfigService(new AsfConfigDirectory(home));

			var result = await service.CreateConfigAsync(new CreateBotConfigRequest("new-bot", "template", "new-secret"));
			string createdPath = Path.Combine(config, "new-bot.json");
			using var document = JsonDocument.Parse(await File.ReadAllTextAsync(createdPath));
			JsonElement root = document.RootElement;

			Assert.True(result.Changed);
			Assert.Equal("new-bot", root.GetProperty("SteamLogin").GetString());
			Assert.Equal("new-secret", root.GetProperty("SteamPassword").GetString());
			Assert.False(root.GetProperty("AcceptGifts").GetBoolean());
			Assert.True(root.GetProperty("Enabled").GetBoolean());
			Assert.Equal(7, root.GetProperty("FarmingPreferences").GetInt32());
			Assert.False(root.TryGetProperty("OnlineStatus", out _));
			Assert.False(root.TryGetProperty("TradingPreferences", out _));
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task CreateConfigAsync_UsesDefaultsWhenTemplatePropertiesAreMissing() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "template.json"), "{}");
			var service = new BotConfigService(new AsfConfigDirectory(home));

			await service.CreateConfigAsync(new CreateBotConfigRequest("new-bot", "template", "secret"));
			using var document = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(config, "new-bot.json")));
			JsonElement root = document.RootElement;

			Assert.True(root.GetProperty("AcceptGifts").GetBoolean());
			Assert.True(root.GetProperty("Enabled").GetBoolean());
			Assert.Equal(4, root.GetProperty("FarmingPreferences").GetInt32());
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Theory]
	[InlineData("new-bot.json")]
	[InlineData("new-bot.zip")]
	public async Task CreateConfigAsync_ExistingJsonOrZipThrowsConflictWithoutWriting(string existingFile) {
		ArgumentException.ThrowIfNullOrWhiteSpace(existingFile);
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "template.json"), "{}");
			await File.WriteAllTextAsync(Path.Combine(config, existingFile), "existing");
			var service = new BotConfigService(new AsfConfigDirectory(home));

			var exception = await Assert.ThrowsAsync<BotConfigServiceException>(
				() => service.CreateConfigAsync(new CreateBotConfigRequest("new-bot", "template", "secret")));

			Assert.Equal("config-conflict", exception.ErrorCode);
			if (existingFile.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) {
				Assert.Equal("existing", await File.ReadAllTextAsync(Path.Combine(config, existingFile)));
			} else {
				Assert.False(File.Exists(Path.Combine(config, "new-bot.json")));
			}
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task CreateConfigAsync_UnknownTemplateReturnsValidationFailureWithoutWriting() {
		string home = CreateHomeDirectory();
		Directory.CreateDirectory(Path.Combine(home, "config"));

		try {
			var service = new BotConfigService(new AsfConfigDirectory(home));

			var exception = await Assert.ThrowsAsync<BotConfigServiceException>(
				() => service.CreateConfigAsync(new CreateBotConfigRequest("new-bot", "missing", "secret")));

			Assert.Equal("unknown-template", exception.ErrorCode);
			Assert.False(File.Exists(Path.Combine(home, "config", "new-bot.json")));
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task CreateConfigAsync_MalformedTemplateReturnsValidationFailureWithoutWriting() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "template.json"), "not json");
			var service = new BotConfigService(new AsfConfigDirectory(home));

			var exception = await Assert.ThrowsAsync<BotConfigServiceException>(
				() => service.CreateConfigAsync(new CreateBotConfigRequest("new-bot", "template", "secret")));

			Assert.Equal("invalid-template-json", exception.ErrorCode);
			Assert.False(File.Exists(Path.Combine(config, "new-bot.json")));
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task CreateConfigAsync_MissingDirectoryReturnsUnavailableFailure() {
		string home = CreateHomeDirectory();

		try {
			var exception = await Assert.ThrowsAsync<BotConfigServiceException>(
				() => new BotConfigService(new AsfConfigDirectory(home))
					.CreateConfigAsync(new CreateBotConfigRequest("new-bot", "template", "secret")));

			Assert.Equal("config-unavailable", exception.ErrorCode);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public void GetStatuses_MatchesNamesCaseInsensitivelyAndPrefersJson() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			File.WriteAllText(Path.Combine(config, "BOT1.JSON"), "{}");
			File.WriteAllText(Path.Combine(config, "bot2.ZIP"), "archive");
			File.WriteAllText(Path.Combine(config, "both.zip"), "archive");
			File.WriteAllText(Path.Combine(config, "BOTH.Json"), "{}");
			var service = new BotConfigService(new AsfConfigDirectory(home));

			var result = service.GetStatuses(new BotConfigStatusRequest(["bot1", "BOT2", "missing", "both"]));

			Assert.Equal(nameof(BotConfigState.Configured), result.Statuses["BOT1"]);
			Assert.Equal(nameof(BotConfigState.Zipped), result.Statuses["bot2"]);
			Assert.Equal(nameof(BotConfigState.NotConfigured), result.Statuses["missing"]);
			Assert.Equal(nameof(BotConfigState.Configured), result.Statuses["BoTh"]);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public void GetStatuses_MissingDirectoryReturnsNotConfiguredForEveryRequestedBot() {
		string home = CreateHomeDirectory();

		try {
			var result = new BotConfigService(new AsfConfigDirectory(home))
				.GetStatuses(new BotConfigStatusRequest(["bot1", "bot2"]));

			Assert.Equal(nameof(BotConfigState.NotConfigured), result.Statuses["bot1"]);
			Assert.Equal(nameof(BotConfigState.NotConfigured), result.Statuses["bot2"]);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public void GetStatuses_ResponseCarriesNoFilesystemPath() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			File.WriteAllText(Path.Combine(config, "bot1.json"), "{}");
			var service = new BotConfigService(new AsfConfigDirectory(home));

			var result = service.GetStatuses(new BotConfigStatusRequest(["bot1", "missing"]));

			string json = JsonSerializer.Serialize(result, JsonWebOptions);
			Assert.DoesNotContain("configDirectoryPath", json, StringComparison.OrdinalIgnoreCase);
			Assert.DoesNotContain(Path.GetFullPath(config), json, StringComparison.OrdinalIgnoreCase);
			Assert.DoesNotContain(home, json, StringComparison.OrdinalIgnoreCase);
			using var document = JsonDocument.Parse(json);
			var propertyNames = document.RootElement.EnumerateObject().Select(property => property.Name).ToArray();
			Assert.Single(propertyNames);
			Assert.Equal("statuses", propertyNames[0]);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task InspectLevelUpConfigAsync_ReturnsValidityAndBooleanSendCSItemsWithoutJson() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(
				Path.Combine(config, "bot1.json"),
				"{\"SteamPassword\":\"secret\",\"SendCSItems\":true}");
			var result = await new BotConfigService(new AsfConfigDirectory(home))
				.InspectLevelUpConfigAsync(new LevelUpConfigInspectionRequest("BOT1"));

			Assert.True(result.Exists);
			Assert.True(result.IsValidJson);
			Assert.True(result.HasSendCSItems);
			Assert.True(result.SendCSItems);
			Assert.Null(result.Message);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task InspectLevelUpConfigAsync_ReportsAbsentSendCSItems() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "bot1.json"), "{}");
			var result = await new BotConfigService(new AsfConfigDirectory(home))
				.InspectLevelUpConfigAsync(new LevelUpConfigInspectionRequest("bot1"));

			Assert.True(result.Exists);
			Assert.True(result.IsValidJson);
			Assert.False(result.HasSendCSItems);
			Assert.Null(result.SendCSItems);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task InspectLevelUpConfigAsync_NonBooleanSendCSItemsIsPresentButHasNoBooleanValue() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "bot1.json"), "{\"SendCSItems\":\"yes\"}");
			var result = await new BotConfigService(new AsfConfigDirectory(home))
				.InspectLevelUpConfigAsync(new LevelUpConfigInspectionRequest("bot1"));

			Assert.True(result.Exists);
			Assert.True(result.IsValidJson);
			Assert.True(result.HasSendCSItems);
			Assert.Null(result.SendCSItems);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task InspectLevelUpConfigAsync_MalformedJsonReturnsSafeFailure() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);

		try {
			await File.WriteAllTextAsync(Path.Combine(config, "bot1.json"), "{\"SteamPassword\":\"secret\"");
			var result = await new BotConfigService(new AsfConfigDirectory(home))
				.InspectLevelUpConfigAsync(new LevelUpConfigInspectionRequest("bot1"));

			Assert.True(result.Exists);
			Assert.False(result.IsValidJson);
			Assert.Equal("config-invalid", result.ErrorCode);
			Assert.DoesNotContain("secret", result.Message, StringComparison.Ordinal);
			Assert.Null(result.SendCSItems);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task InspectLevelUpConfigAsync_MissingConfigReturnsSafeFailure() {
		string home = CreateHomeDirectory();
		Directory.CreateDirectory(Path.Combine(home, "config"));

		try {
			var result = await new BotConfigService(new AsfConfigDirectory(home))
				.InspectLevelUpConfigAsync(new LevelUpConfigInspectionRequest("bot1"));

			Assert.False(result.Exists);
			Assert.Equal("config-not-found", result.ErrorCode);
			Assert.DoesNotContain("SteamPassword", result.Message, StringComparison.Ordinal);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task InspectLevelUpConfigAsync_UnreadableConfigReturnsSafeFailure() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);
		string configPath = Path.Combine(config, "bot1.json");
		await File.WriteAllTextAsync(configPath, "{}");

		try {
			using var lockStream = new FileStream(configPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
			var result = await new BotConfigService(new AsfConfigDirectory(home))
				.InspectLevelUpConfigAsync(new LevelUpConfigInspectionRequest("bot1"));

			Assert.True(result.Exists);
			Assert.False(result.IsValidJson);
			Assert.Equal("config-unavailable", result.ErrorCode);
			Assert.Null(result.SendCSItems);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}
	[Fact]
	public async Task UpdateLevelUpPreferencesAsync_FlipPreservesUnrelatedAndOmittedProperties() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);
		string configPath = Path.Combine(config, "bot1.json");

		try {
			await File.WriteAllTextAsync(
				configPath,
				"{\"AcceptGifts\":true,\"SteamPassword\":\"secret\",\"FarmingPreferences\":4,\"SendCSItems\":true,\"LootableTypes\":[2]}");
			var result = await new BotConfigService(new AsfConfigDirectory(home))
				.UpdateLevelUpPreferencesAsync(new UpdateBotConfigPreferencesRequest("bot1", 0, 1, null, null));
			using var document = JsonDocument.Parse(await File.ReadAllTextAsync(configPath));
			JsonElement root = document.RootElement;

			Assert.True(result.Changed);
			Assert.Equal(0, root.GetProperty("FarmingPreferences").GetInt32());
			Assert.Equal(1, root.GetProperty("TradingPreferences").GetInt32());
			Assert.True(root.GetProperty("SendCSItems").GetBoolean());
			Assert.Equal(2, root.GetProperty("LootableTypes")[0].GetInt32());
			Assert.True(root.GetProperty("AcceptGifts").GetBoolean());
			Assert.Equal("secret", root.GetProperty("SteamPassword").GetString());
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task UpdateLevelUpPreferencesAsync_RestoreRemovesTradingAndSetsBaselineValues() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);
		string configPath = Path.Combine(config, "bot1.json");

		try {
			await File.WriteAllTextAsync(
				configPath,
				"{\"FarmingPreferences\":0,\"TradingPreferences\":1,\"SendCSItems\":false,\"LootableTypes\":[1]}");
			var result = await new BotConfigService(new AsfConfigDirectory(home))
				.UpdateLevelUpPreferencesAsync(
					new UpdateBotConfigPreferencesRequest("bot1", 4, null, true, [1, 2, 3, 4, 5]));
			using var document = JsonDocument.Parse(await File.ReadAllTextAsync(configPath));
			JsonElement root = document.RootElement;

			Assert.True(result.Changed);
			Assert.Equal(4, root.GetProperty("FarmingPreferences").GetInt32());
			Assert.False(root.TryGetProperty("TradingPreferences", out _));
			Assert.True(root.GetProperty("SendCSItems").GetBoolean());
			Assert.Equal([1, 2, 3, 4, 5], root.GetProperty("LootableTypes").EnumerateArray().Select(value => value.GetInt32()));
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task UpdateLevelUpPreferencesAsync_OmittedOptionalValuesRemainAbsent() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);
		string configPath = Path.Combine(config, "bot1.json");

		try {
			await File.WriteAllTextAsync(configPath, "{\"FarmingPreferences\":4}");
			await new BotConfigService(new AsfConfigDirectory(home))
				.UpdateLevelUpPreferencesAsync(new UpdateBotConfigPreferencesRequest("bot1", 0, 1, null, null));
			using var document = JsonDocument.Parse(await File.ReadAllTextAsync(configPath));

			Assert.False(document.RootElement.TryGetProperty("SendCSItems", out _));
			Assert.False(document.RootElement.TryGetProperty("LootableTypes", out _));
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task UpdateLevelUpPreferencesAsync_AlreadyAppliedDoesNotCallWriter() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);
		await File.WriteAllTextAsync(Path.Combine(config, "bot1.json"), "{\"FarmingPreferences\":4}");
		int writeCount = 0;

		try {
			var service = new BotConfigService(
				new AsfConfigDirectory(home),
				(_, _, _, _) => {
					writeCount++;
					return Task.CompletedTask;
				});

			var result = await service.UpdateLevelUpPreferencesAsync(
				new UpdateBotConfigPreferencesRequest("bot1", 4, null, null, null));

			Assert.False(result.Changed);
			Assert.Equal(0, writeCount);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task UpdateLevelUpPreferencesAsync_MalformedConfigReturnsValidationFailure() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);
		await File.WriteAllTextAsync(Path.Combine(config, "bot1.json"), "not json");

		try {
			var exception = await Assert.ThrowsAsync<BotConfigServiceException>(
				() => new BotConfigService(new AsfConfigDirectory(home))
					.UpdateLevelUpPreferencesAsync(new UpdateBotConfigPreferencesRequest("bot1", 0, 1, null, null)));

			Assert.Equal("config-invalid", exception.ErrorCode);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task UpdateLevelUpPreferencesAsync_MissingConfigReturnsNotFound() {
		string home = CreateHomeDirectory();
		Directory.CreateDirectory(Path.Combine(home, "config"));

		try {
			var exception = await Assert.ThrowsAsync<BotConfigServiceException>(
				() => new BotConfigService(new AsfConfigDirectory(home))
					.UpdateLevelUpPreferencesAsync(new UpdateBotConfigPreferencesRequest("bot1", 0, 1, null, null)));

			Assert.Equal("config-not-found", exception.ErrorCode);
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}

	[Fact]
	public async Task UpdateLevelUpPreferencesAsync_WriteFailureReturnsSafeUnavailableFailure() {
		string home = CreateHomeDirectory();
		string config = Path.Combine(home, "config");
		Directory.CreateDirectory(config);
		string configPath = Path.Combine(config, "bot1.json");
		await File.WriteAllTextAsync(configPath, "{\"FarmingPreferences\":4}");

		try {
			var service = new BotConfigService(
				new AsfConfigDirectory(home),
				static (_, _, _, _) => Task.FromException(new IOException("private disk detail")));

			var exception = await Assert.ThrowsAsync<BotConfigServiceException>(
				() => service.UpdateLevelUpPreferencesAsync(new UpdateBotConfigPreferencesRequest("bot1", 0, 1, null, null)));

			Assert.Equal("config-unavailable", exception.ErrorCode);
			Assert.DoesNotContain("private disk detail", exception.Message, StringComparison.Ordinal);
			Assert.Equal("{\"FarmingPreferences\":4}", await File.ReadAllTextAsync(configPath));
		} finally {
			Directory.Delete(home, recursive: true);
		}
	}
	private static string CreateHomeDirectory() {
		string path = Path.Combine(Path.GetTempPath(), $"asfplus-config-{Guid.NewGuid():N}");
		Directory.CreateDirectory(path);
		return path;
	}
}
