using System.Collections.Generic;

namespace ASFPlus;

public sealed record BotConfigTemplateResponse(string BotName, string Json);

public sealed record CreateBotConfigRequest(string BotName, string TemplateBotName, string SteamPassword);

public sealed record BotConfigStatusRequest(IReadOnlyList<string> BotNames);

public sealed record BotConfigStatusResponse(
	IReadOnlyDictionary<string, string> Statuses,
	string ConfigDirectoryPath);

public enum BotConfigState {
	Configured,
	Zipped,
	NotConfigured
}

public sealed record LevelUpConfigInspectionRequest(string BotName);

public sealed record LevelUpConfigInspectionResponse(
	bool Exists,
	bool IsValidJson,
	bool HasSendCSItems,
	bool? SendCSItems,
	string? ErrorCode = null,
	string? Message = null);

public sealed record UpdateBotConfigPreferencesRequest(
	string BotName,
	int FarmingPreferences,
	int? TradingPreferences,
	bool? SendCSItems,
	IReadOnlyList<int>? LootableTypes);

public sealed record BotConfigOperationResponse(bool Changed, string Message, string? Json = null);
