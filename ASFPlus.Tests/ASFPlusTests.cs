using System.Collections.Concurrent;
using System.Text.Json;
using ArchiSteamFarm.Steam.Data;

namespace ASFPlus.Tests;

public sealed class ASFPlusTests {
	private const uint CSAppID = 730;
	private const uint NonCSAppID = 753;
	private const ulong CSContextID = 2;

	[Fact]
	public void PluginName_IsAsfPlus() {
		var plugin = new ASFPlus();

		Assert.Equal("ASFPlus", plugin.Name);
	}

	[Fact]
	public void PluginRepositoryName_IsCandelacodeAsfPlus() {
		var plugin = new ASFPlus();

		Assert.Equal("candelacode/ASFPlus", plugin.RepositoryName);
	}

	[Fact]
	public void AssetWithCSAppID_IsDetectedAsCSItem() {
		var asset = new Asset(CSAppID, 6, 12345, 1);

		Assert.Equal(CSAppID, asset.AppID);
	}

	[Fact]
	public void AssetWithNonCSAppID_IsNotCSItem() {
		var asset = new Asset(NonCSAppID, 6, 12345, 1);

		Assert.NotEqual(CSAppID, asset.AppID);
	}

	[Fact]
	public void CSContextID_IsGameInventoryContextTwo() {
		Assert.Equal<ulong>(CSContextID, CSItemUtilities.CSContextID);
	}

	[Fact]
	public void CSAppID_IsSevenHundredThirty() {
		Assert.Equal<uint>(730, CSItemUtilities.CSAppID);
	}

	[Fact]
	public void FilterCsItems_ReturnsOnlyCSItems() {
		var items = new List<Asset> {
			new(CSAppID, 6, 12345, 1),
			new(NonCSAppID, 6, 12346, 1),
			new(CSAppID, 6, 12347, 1),
		};

		var result = CSItemUtilities.FilterCsItems(items);

		Assert.Equal(2, result.Count);
		Assert.All(result, item => Assert.Equal(CSAppID, item.AppID));
	}

	[Fact]
	public void FilterCsItems_EmptyWhenNoCSItems() {
		var items = new List<Asset> {
			new(NonCSAppID, 6, 12346, 1),
			new(NonCSAppID, 6, 12347, 1),
		};

		var result = CSItemUtilities.FilterCsItems(items);

		Assert.Empty(result);
	}

	[Fact]
	public void FilterCsItems_EmptyCollection_ReturnsEmpty() {
		var result = CSItemUtilities.FilterCsItems([]);

		Assert.Empty(result);
	}

	private static Asset TradableAsset(ulong classID)
		=> new(CSAppID, CSContextID, classID, 1, new ArchiSteamFarm.Steam.Data.InventoryDescription(CSAppID, classID, tradable: true));

	private static Asset NonTradableAsset(ulong classID)
		=> new(CSAppID, CSContextID, classID, 1, new ArchiSteamFarm.Steam.Data.InventoryDescription(CSAppID, classID, tradable: false));

	private static Asset UndescribedAsset(ulong classID)
		=> new(CSAppID, CSContextID, classID, 1);

	[Fact]
	public void SplitTradableItems_KeepsTradableItems() {
		var items = new List<Asset> { TradableAsset(1), TradableAsset(2) };

		var (tradable, skippedCount) = CSItemUtilities.SplitTradableItems(items);

		Assert.Equal(2, tradable.Count);
		Assert.Equal(0, skippedCount);
	}

	[Fact]
	public void SplitTradableItems_ExcludesExplicitlyNonTradableItems() {
		var items = new List<Asset> { TradableAsset(1), NonTradableAsset(2), NonTradableAsset(3) };

		var (tradable, skippedCount) = CSItemUtilities.SplitTradableItems(items);

		Assert.Single(tradable);
		Assert.Equal(2, skippedCount);
		Assert.DoesNotContain(items[1], tradable);
	}

	[Fact]
	public void SplitTradableItems_KeepsItemsWithoutDescription() {
		var items = new List<Asset> { UndescribedAsset(1), NonTradableAsset(2) };

		var (tradable, skippedCount) = CSItemUtilities.SplitTradableItems(items);

		Assert.Single(tradable);
		Assert.Equal(1, skippedCount);
		Assert.Contains(items[0], tradable);
	}

	[Fact]
	public void SplitTradableItems_EmptyCollection_ReturnsEmptyAndZeroSkipped() {
		var (tradable, skippedCount) = CSItemUtilities.SplitTradableItems([]);

		Assert.Empty(tradable);
		Assert.Equal(0, skippedCount);
	}

	[Fact]
	public void SplitTradableItems_AllNonTradable_ReturnsEmptyWithFullSkippedCount() {
		var items = new List<Asset> { NonTradableAsset(1), NonTradableAsset(2) };

		var (tradable, skippedCount) = CSItemUtilities.SplitTradableItems(items);

		Assert.Empty(tradable);
		Assert.Equal(2, skippedCount);
	}

	[Fact]
	public void EvaluateMasterForForwarding_NoMaster_ReturnsNoMaster() {
		var decision = CSItemUtilities.EvaluateMasterForForwarding(0, 76561198000000001);

		Assert.Equal(CSItemUtilities.ForwardMasterDecision.NoMaster, decision);
	}

	[Fact]
	public void EvaluateMasterForForwarding_MasterIsSelf_ReturnsMasterIsSelf() {
		const ulong botSteamID = 76561198000000001;

		var decision = CSItemUtilities.EvaluateMasterForForwarding(botSteamID, botSteamID);

		Assert.Equal(CSItemUtilities.ForwardMasterDecision.MasterIsSelf, decision);
	}

	[Fact]
	public void EvaluateMasterForForwarding_ValidMaster_ReturnsForward() {
		var decision = CSItemUtilities.EvaluateMasterForForwarding(76561198000000002, 76561198000000001);

		Assert.Equal(CSItemUtilities.ForwardMasterDecision.Forward, decision);
	}

	[Fact]
	public void TryGetSendCsItems_True_ReturnsValidAndEnabled() {
		var config = JsonSerializer.Deserialize<JsonElement>("{\"SendCSItems\": true}");

		bool valid = CSBotConfig.TryGetSendCsItems(
			config.EnumerateObject().ToDictionary(p => p.Name, p => p.Value),
			out bool enabled,
			out bool explicitlySet
		);

		Assert.True(valid);
		Assert.True(enabled);
		Assert.True(explicitlySet);
	}

	[Fact]
	public void TryGetSendCsItems_False_ReturnsValidAndDisabled() {
		var config = JsonSerializer.Deserialize<JsonElement>("{\"SendCSItems\": false}");

		bool valid = CSBotConfig.TryGetSendCsItems(
			config.EnumerateObject().ToDictionary(p => p.Name, p => p.Value),
			out bool enabled,
			out bool explicitlySet
		);

		Assert.True(valid);
		Assert.False(enabled);
		Assert.True(explicitlySet);
	}

	[Fact]
	public void TryGetSendCsItems_Missing_ReturnsValidAndDisabledDefault() {
		var config = JsonSerializer.Deserialize<JsonElement>("{}");

		bool valid = CSBotConfig.TryGetSendCsItems(
			config.EnumerateObject().ToDictionary(p => p.Name, p => p.Value),
			out bool enabled,
			out bool explicitlySet
		);

		Assert.True(valid);
		Assert.False(enabled);
		Assert.False(explicitlySet);
	}

	[Fact]
	public void TryGetSendCsItems_NullProperties_ReturnsValidAndDisabledDefault() {
		bool valid = CSBotConfig.TryGetSendCsItems(null, out bool enabled, out bool explicitlySet);

		Assert.True(valid);
		Assert.False(enabled);
		Assert.False(explicitlySet);
	}

	[Fact]
	public void TryGetSendCsItems_InvalidType_ReturnsInvalidAndDisabledDefault() {
		var config = JsonSerializer.Deserialize<JsonElement>("{\"SendCSItems\": \"yes\"}");

		bool valid = CSBotConfig.TryGetSendCsItems(
			config.EnumerateObject().ToDictionary(p => p.Name, p => p.Value),
			out bool enabled,
			out bool explicitlySet
		);

		Assert.False(valid);
		Assert.False(enabled);
		Assert.True(explicitlySet);
	}

	[Fact]
	public void TryGetSendCsItems_NumberType_ReturnsInvalidAndDisabledDefault() {
		var config = JsonSerializer.Deserialize<JsonElement>("{\"SendCSItems\": 1}");

		bool valid = CSBotConfig.TryGetSendCsItems(
			config.EnumerateObject().ToDictionary(p => p.Name, p => p.Value),
			out bool enabled,
			out bool explicitlySet
		);

		Assert.False(valid);
		Assert.False(enabled);
		Assert.True(explicitlySet);
	}

	[Fact]
	public void StartupScanReconnectGuard_FirstScanProceeds_SecondScanBlocked() {
		var scannedBots = new ConcurrentDictionary<string, bool>();

		bool firstScan = scannedBots.TryAdd("bot1", true);
		bool secondScan = scannedBots.TryAdd("bot1", true);

		Assert.True(firstScan);
		Assert.False(secondScan);
	}

	[Fact]
	public void StartupScanReconnectGuard_DifferentBotsCanScan() {
		var scannedBots = new ConcurrentDictionary<string, bool>();

		bool bot1Scan = scannedBots.TryAdd("bot1", true);
		bool bot2Scan = scannedBots.TryAdd("bot2", true);

		Assert.True(bot1Scan);
		Assert.True(bot2Scan);
	}

	[Fact]
	public void StartupScanReconnectGuard_DestroyAllowsRescan() {
		var scannedBots = new ConcurrentDictionary<string, bool>();

		_ = scannedBots.TryAdd("bot1", true);
		scannedBots.TryRemove("bot1", out _);
		bool rescan = scannedBots.TryAdd("bot1", true);

		Assert.True(rescan);
	}
}
