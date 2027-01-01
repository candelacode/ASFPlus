namespace ASFPlus.Tests;

public sealed class BotFarmingStatusServiceTests {
	private static readonly DateTime T0 = new(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);
	private static readonly DateTime T1 = T0.AddSeconds(30);
	private static readonly DateTime T2 = T0.AddSeconds(60);
	private static readonly DateTime T3 = T0.AddSeconds(90);

	[Fact]
	public void ResolveState_NotLoadedWinsOverEverything() {
		Assert.Equal("NotLoaded", FarmingStateResolver.ResolveState(loaded: false, connectedAndLoggedOn: true, paused: true, nowFarming: true));
	}

	[Fact]
	public void ResolveState_NotConnectedWhenLoadedButOffline() {
		Assert.Equal("NotConnected", FarmingStateResolver.ResolveState(loaded: true, connectedAndLoggedOn: false, paused: false, nowFarming: true));
	}

	[Fact]
	public void ResolveState_PausedWinsOverFarming() {
		Assert.Equal("Paused", FarmingStateResolver.ResolveState(loaded: true, connectedAndLoggedOn: true, paused: true, nowFarming: true));
	}

	[Fact]
	public void ResolveState_FarmingWhenNowFarming() {
		Assert.Equal("Farming", FarmingStateResolver.ResolveState(loaded: true, connectedAndLoggedOn: true, paused: false, nowFarming: true));
	}

	[Fact]
	public void ResolveState_IdleOtherwiseConnected() {
		Assert.Equal("Idle", FarmingStateResolver.ResolveState(loaded: true, connectedAndLoggedOn: true, paused: false, nowFarming: false));
	}

	[Fact]
	public void ResolveStateSince_NullRecordReturnsNull() {
		Assert.Null(FarmingStateResolver.ResolveStateSince("Farming", null));
		Assert.Null(FarmingStateResolver.ResolveStateSince("Idle", null));
	}

	[Fact]
	public void ResolveStateSince_EmptyRecordReturnsNull() {
		Assert.Null(FarmingStateResolver.ResolveStateSince("Idle", new BotFarmingRecord()));
	}

	[Fact]
	public void ResolveStateSince_FarmingUsesStartedThenLoggedOnThenLoaded() {
		BotFarmingRecord record = new() { LoadedAtUtc = T0, LastLoggedOnUtc = T1 };

		Assert.Equal(T1, FarmingStateResolver.ResolveStateSince("Farming", record));

		record.LastFarmingStartedUtc = T2;

		Assert.Equal(T2, FarmingStateResolver.ResolveStateSince("Farming", record));

		BotFarmingRecord loadedOnly = new() { LoadedAtUtc = T0 };

		Assert.Equal(T0, FarmingStateResolver.ResolveStateSince("Farming", loadedOnly));
	}

	[Fact]
	public void ResolveStateSince_IdleUsesLatestOfFinishedStoppedLoggedOn() {
		BotFarmingRecord record = new() {
			LoadedAtUtc = T0,
			LastLoggedOnUtc = T1,
			LastFarmingStoppedUtc = T2,
			LastFarmingFinishedUtc = T3
		};

		Assert.Equal(T3, FarmingStateResolver.ResolveStateSince("Idle", record));

		record.LastFarmingFinishedUtc = null;

		Assert.Equal(T2, FarmingStateResolver.ResolveStateSince("Idle", record));
	}

	[Fact]
	public void ResolveStateSince_NotConnectedUsesLatestTransition() {
		BotFarmingRecord record = new() {
			LoadedAtUtc = T0,
			LastLoggedOnUtc = T1,
			LastDisconnectedUtc = T2
		};

		Assert.Equal(T2, FarmingStateResolver.ResolveStateSince("NotConnected", record));
	}

	[Fact]
	public void GetFarmingStates_NoLoadedBot_ReturnsNotLoadedEntry() {
		IReadOnlyDictionary<string, BotFarmingStateResponse> result = BotFarmingStatusService.GetFarmingStates(["farming-svc-missing"], static _ => null);

		BotFarmingStateResponse entry = Assert.Single(result).Value;
		Assert.False(entry.Loaded);
		Assert.Equal("NotLoaded", entry.FarmingState);
		Assert.Null(entry.QueueSize);
		Assert.Empty(entry.CurrentGames);
		Assert.Null(entry.StateSinceUtc);
	}

	[Fact]
	public void GetFarmingStates_UnloadedBotWithRecord_CarriesLastFinish() {
		FarmingStateTracker.RecordLoaded("farming-svc-finished", T0);
		FarmingStateTracker.RecordLoggedOn("farming-svc-finished", T1);
		FarmingStateTracker.RecordFarmingFinished("farming-svc-finished", farmedSomething: false, T2);

		IReadOnlyDictionary<string, BotFarmingStateResponse> result = BotFarmingStatusService.GetFarmingStates(["farming-svc-finished"], static _ => null);

		BotFarmingStateResponse entry = result["farming-svc-finished"];
		Assert.False(entry.Loaded);
		Assert.Equal(T0, entry.LoadedAtUtc);
		Assert.Equal(T2, entry.LastFarmingFinishedUtc);
		Assert.False(entry.LastFinishedFarmedSomething);
		Assert.Equal(T2, entry.StateSinceUtc);
	}
}
