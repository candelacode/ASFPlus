using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

#pragma warning disable CA3003 // File names are validated as ASF bot names

namespace ASFPlus;

public sealed class BotConfigService {
	private readonly string _configDirectory;
	private readonly Func<string, string, bool, CancellationToken, Task> _writeConfig;

	public BotConfigService() : this(new AsfConfigDirectory(), WriteConfigAtomicallyAsync) {
	}

	internal BotConfigService(
		AsfConfigDirectory asfConfigDirectory,
		Func<string, string, bool, CancellationToken, Task>? writeConfig = null) {
		ArgumentNullException.ThrowIfNull(asfConfigDirectory);
		_configDirectory = asfConfigDirectory.ConfigDirectoryPath;
		_writeConfig = writeConfig ?? WriteConfigAtomicallyAsync;
	}

	public async Task<IReadOnlyList<BotConfigTemplateResponse>> GetTemplatesAsync(CancellationToken cancellationToken = default) {
		try {
			var templatePaths = Directory.EnumerateFiles(_configDirectory)
				.Where(path => Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase))
				.Where(path => !Path.GetFileName(path).Equals("ASF.json", StringComparison.OrdinalIgnoreCase))
				.Where(path => BotConfigRequestValidator.IsValidBotName(Path.GetFileNameWithoutExtension(path)))
				.OrderBy(path => Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase)
				.ToArray();

			var templates = new List<BotConfigTemplateResponse>(templatePaths.Length);
			foreach (var path in templatePaths) {
				cancellationToken.ThrowIfCancellationRequested();
				string json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
				templates.Add(new BotConfigTemplateResponse(Path.GetFileNameWithoutExtension(path), json));
			}

			return templates;
		} catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
			return [];
		}
	}

	public async Task<BotConfigOperationResponse> CreateConfigAsync(
		CreateBotConfigRequest request,
		CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(request);
		cancellationToken.ThrowIfCancellationRequested();

		string? validationError = BotConfigRequestValidator.ValidateCreateRequest(request);
		if (validationError is not null) {
			throw new BotConfigServiceException("invalid-request", validationError);
		}

		if (!Directory.Exists(_configDirectory)) {
			throw new BotConfigServiceException("config-unavailable", "The ASF config directory is not accessible.");
		}

		try {
			if (FindFilePath(_configDirectory, $"{request.BotName}.json") is not null
				|| FindFilePath(_configDirectory, $"{request.BotName}.zip") is not null) {
				throw new BotConfigServiceException(
					"config-conflict",
					$"A config already exists for bot '{request.BotName}'.");
			}

			string? templatePath = FindFilePath(_configDirectory, $"{request.TemplateBotName}.json");
			if (templatePath is null) {
				throw new BotConfigServiceException(
					"unknown-template",
					$"Template bot '{request.TemplateBotName}' is not configured.");
			}

			string templateJson = await File.ReadAllTextAsync(templatePath, cancellationToken).ConfigureAwait(false);
			string outputJson = BuildConfigJson(templateJson, request.BotName, request.SteamPassword);
			string targetPath = Path.Combine(_configDirectory, $"{request.BotName}.json");
			await _writeConfig(targetPath, outputJson, false, cancellationToken).ConfigureAwait(false);

			return new BotConfigOperationResponse(true, $"Config created for bot '{request.BotName}'.", outputJson);
		} catch (BotConfigServiceException) {
			throw;
		} catch (JsonException) {
			throw new BotConfigServiceException(
				"invalid-template-json",
				$"Template bot '{request.TemplateBotName}' has invalid JSON.");
		} catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
			throw new BotConfigServiceException("config-unavailable", "The ASF config directory is not accessible.");
		}
	}

	public async Task<LevelUpConfigInspectionResponse> InspectLevelUpConfigAsync(
		LevelUpConfigInspectionRequest? request,
		CancellationToken cancellationToken = default) {
		string? validationError = BotConfigRequestValidator.ValidateInspectionRequest(request);
		if (validationError is not null) {
			throw new BotConfigServiceException("invalid-request", validationError);
		}

		if (request is null) {
			throw new BotConfigServiceException("invalid-request", "Bot name is required and must be a valid ASF bot name.");
		}

		string botName = request.BotName;
		string? configPath;
		try {
			configPath = FindFilePath(_configDirectory, $"{botName}.json");
		} catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
			return new LevelUpConfigInspectionResponse(
				false,
				false,
				false,
				null,
				"config-unavailable",
				"The ASF config directory is not accessible.");
		}

		if (configPath is null) {
			return new LevelUpConfigInspectionResponse(
				false,
				false,
				false,
				null,
				"config-not-found",
				$"ASF config for bot '{botName}' is not available.");
		}

		string configJson;
		try {
			configJson = await File.ReadAllTextAsync(configPath, cancellationToken).ConfigureAwait(false);
		} catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
			return new LevelUpConfigInspectionResponse(
				true,
				false,
				false,
				null,
				"config-unavailable",
				$"Could not read ASF config for bot '{botName}'.");
		}

		JsonDocument document;
		try {
			document = JsonDocument.Parse(configJson);
		} catch (JsonException) {
			return new LevelUpConfigInspectionResponse(
				true,
				false,
				false,
				null,
				"config-invalid",
				$"ASF config for bot '{botName}' is not valid JSON.");
		}

		using (document) {
			if (document.RootElement.ValueKind != JsonValueKind.Object) {
				return new LevelUpConfigInspectionResponse(
					true,
					false,
					false,
					null,
					"config-invalid",
					$"ASF config for bot '{botName}' is not a JSON object.");
			}

			bool hasSendCSItems = document.RootElement.TryGetProperty("SendCSItems", out JsonElement sendCSItems);
			bool? sendCSItemsValue = sendCSItems.ValueKind switch {
				JsonValueKind.True => true,
				JsonValueKind.False => false,
				_ => null
			};

			return new LevelUpConfigInspectionResponse(true, true, hasSendCSItems, sendCSItemsValue);
		}
	}
	public async Task<BotConfigOperationResponse> UpdateLevelUpPreferencesAsync(
		UpdateBotConfigPreferencesRequest? request,
		CancellationToken cancellationToken = default) {
		string? validationError = BotConfigRequestValidator.ValidatePreferencesRequest(request);
		if (validationError is not null) {
			throw new BotConfigServiceException("invalid-request", validationError);
		}

		if (request is null) {
			throw new BotConfigServiceException("invalid-request", "Bot name is required and must be a valid ASF bot name.");
		}

		cancellationToken.ThrowIfCancellationRequested();

		string? configPath;
		string currentJson;
		try {
			configPath = FindFilePath(_configDirectory, $"{request.BotName}.json");
			if (configPath is null) {
				throw new BotConfigServiceException(
					"config-not-found",
					$"ASF config for bot '{request.BotName}' is not available.");
			}

			currentJson = await File.ReadAllTextAsync(configPath, cancellationToken).ConfigureAwait(false);
		} catch (BotConfigServiceException) {
			throw;
		} catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
			throw new BotConfigServiceException(
				"config-unavailable",
				$"Could not read ASF config for bot '{request.BotName}'.");
		}

		JsonObject config;
		try {
			config = JsonNode.Parse(currentJson) as JsonObject
				?? throw new JsonException("Bot config is not a JSON object.");
		} catch (JsonException) {
			throw new BotConfigServiceException(
				"config-invalid",
				$"ASF config for bot '{request.BotName}' is not valid JSON.");
		}

		if (PreferencesMatch(config, request)) {
			return new BotConfigOperationResponse(false, "Requested preferences are already set.");
		}

		config["FarmingPreferences"] = request.FarmingPreferences;
		if (request.TradingPreferences is { } tradingPreferences) {
			config["TradingPreferences"] = tradingPreferences;
		} else {
			config.Remove("TradingPreferences");
		}

		if (request.SendCSItems is { } sendCSItems) {
			config["SendCSItems"] = sendCSItems;
		}

		if (request.LootableTypes is { } lootableTypes) {
			var lootableArray = new JsonArray();
			foreach (int lootableType in lootableTypes) {
				lootableArray.Add(lootableType);
			}

			config["LootableTypes"] = lootableArray;
		}

		try {
			await _writeConfig(
				configPath!,
				config.ToJsonString(new JsonSerializerOptions { WriteIndented = true }),
				true,
				cancellationToken).ConfigureAwait(false);
		} catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
			throw new BotConfigServiceException(
				"config-unavailable",
				$"Could not write ASF config for bot '{request.BotName}'.");
		}

		return new BotConfigOperationResponse(true, "Bot config preferences updated.");
	}

	private static bool PreferencesMatch(JsonObject config, UpdateBotConfigPreferencesRequest request) {
		bool farmingMatches = config.TryGetPropertyValue("FarmingPreferences", out var farmingNode)
			&& farmingNode is JsonValue farmingValue
			&& farmingValue.TryGetValue<int>(out int farmingPreferences)
			&& farmingPreferences == request.FarmingPreferences;

		bool tradingMatches = request.TradingPreferences is { } tradingPreferences
			? config.TryGetPropertyValue("TradingPreferences", out var tradingNode)
				&& tradingNode is JsonValue tradingValue
				&& tradingValue.TryGetValue<int>(out int currentTradingPreferences)
				&& currentTradingPreferences == tradingPreferences
			: !config.ContainsKey("TradingPreferences");

		bool sendCSItemsMatches = request.SendCSItems is not { } sendCSItems
			|| config.TryGetPropertyValue("SendCSItems", out var sendNode)
				&& sendNode is JsonValue sendValue
				&& sendValue.TryGetValue<bool>(out bool currentSendCSItems)
				&& currentSendCSItems == sendCSItems;

		bool lootableTypesMatch = request.LootableTypes is not { } lootableTypes
			|| config.TryGetPropertyValue("LootableTypes", out var lootableNode)
				&& lootableNode is JsonArray lootableArray
				&& lootableArray.Count == lootableTypes.Count
				&& lootableArray.Select(node => node is JsonValue value && value.TryGetValue<int>(out int item) ? item : (int?) null)
					.SequenceEqual(lootableTypes.Select(static item => (int?) item));

		return farmingMatches && tradingMatches && sendCSItemsMatches && lootableTypesMatch;
	}

	private static async Task WriteConfigAtomicallyAsync(
		string targetPath,
		string configJson,
		bool overwrite,
		CancellationToken cancellationToken) {
		string directory = Path.GetDirectoryName(targetPath)
			?? throw new IOException("The config directory could not be resolved.");
		string temporaryPath = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");

		try {
			await File.WriteAllTextAsync(temporaryPath, configJson, cancellationToken).ConfigureAwait(false);
			File.Move(temporaryPath, targetPath, overwrite);
		} finally {
			if (File.Exists(temporaryPath)) {
				try {
					File.Delete(temporaryPath);
				} catch (IOException) {
				} catch (UnauthorizedAccessException) {
				}
			}
		}
	}
	public BotConfigStatusResponse GetStatuses(BotConfigStatusRequest? request) {
		string? validationError = BotConfigRequestValidator.ValidateStatusRequest(request);
		if (validationError is not null) {
			throw new BotConfigServiceException("invalid-request", validationError);
		}

		var statuses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		try {
			var fileNames = Directory.Exists(_configDirectory)
				? Directory.EnumerateFiles(_configDirectory)
					.Select(path => Path.GetFileName(path)!)
					.ToHashSet(StringComparer.OrdinalIgnoreCase)
				: new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (string botName in request!.BotNames) {
				bool hasJson = fileNames.Contains($"{botName}.json");
				bool hasZip = fileNames.Contains($"{botName}.zip");
				statuses[botName] = (hasJson
					? BotConfigState.Configured
					: hasZip
						? BotConfigState.Zipped
						: BotConfigState.NotConfigured).ToString();
			}
		} catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
			foreach (string botName in request!.BotNames) {
				statuses[botName] = BotConfigState.NotConfigured.ToString();
			}
		}

		return new BotConfigStatusResponse(statuses, _configDirectory);
	}

	private static string? FindFilePath(string directory, string expectedFileName)
		=> Directory.EnumerateFiles(directory)
			.FirstOrDefault(path => Path.GetFileName(path).Equals(expectedFileName, StringComparison.OrdinalIgnoreCase));

	private static string BuildConfigJson(string templateJson, string botName, string steamPassword) {
		var template = JsonNode.Parse(templateJson) as JsonObject
			?? throw new JsonException("Template is not a JSON object.");

		var output = new JsonObject {
			["AcceptGifts"] = GetBool(template, "AcceptGifts", true),
			["Enabled"] = GetBool(template, "Enabled", true),
			["FarmingPreferences"] = GetNumber(template, "FarmingPreferences", 4),
			["SteamLogin"] = botName,
			["SteamPassword"] = steamPassword
		};

		return output.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
	}

	private static bool GetBool(JsonObject json, string property, bool defaultValue) {
		if (json.TryGetPropertyValue(property, out var node)
			&& node is JsonValue value
			&& value.TryGetValue<bool>(out bool parsed)) {
			return parsed;
		}

		return defaultValue;
	}

	private static int GetNumber(JsonObject json, string property, int defaultValue) {
		if (json.TryGetPropertyValue(property, out var node)
			&& node is JsonValue value
			&& value.TryGetValue<int>(out int parsed)) {
			return parsed;
		}

		return defaultValue;
	}
}

public sealed class BotConfigServiceException : Exception {
	public string ErrorCode { get; }

	public BotConfigServiceException()
		: this("config-error", "Bot config operation failed.") {
	}

	public BotConfigServiceException(string message)
		: this("config-error", message) {
	}

	public BotConfigServiceException(string message, Exception innerException)
		: this("config-error", message, innerException) {
	}

	internal BotConfigServiceException(string errorCode, string message)
		: base(message) {
		ErrorCode = errorCode;
	}

	internal BotConfigServiceException(string errorCode, string message, Exception? innerException)
		: base(message, innerException) {
		ErrorCode = errorCode;
	}
}
