namespace ASFPlus.Tests;

public sealed class FarmingStateTrackerTests {
	private static readonly DateTime T0 = new(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);
	private static readonly DateTime T1 = T0.AddSeconds(30);
	private static readonly DateTime T2 = T0.AddSeconds(60);

	[Fact]
	public void RecordLoaded_SetsLoadedAt_AndLatestWriteWins() {
		FarmingStateTracker.RecordLoaded("tracker-loaded", T0);
		FarmingStateTracker.RecordLoaded("tracker-loaded", T1);

		BotFarmingRecord? snapshot = FarmingStateTracker.GetSnapshot("tracker-loaded");

		Assert.NotNull(snapshot);
		Assert.Equal(T1, snapshot!.LoadedAtUtc);
	}

	[Fact]
	public void RecordLoggedOnAndDisconnected_SetBothTimestamps() {
		FarmingStateTracker.RecordLoggedOn("tracker-conn", T0);
		FarmingStateTracker.RecordDisconnected("tracker-conn", T2);

		BotFarmingRecord? snapshot = FarmingStateTracker.GetSnapshot("tracker-conn");

		Assert.Equal(T0, snapshot!.LastLoggedOnUtc);
		Assert.Equal(T2, snapshot.LastDisconnectedUtc);
	}

	[Fact]
	public void RecordFarmingTransitions_SetStartedStoppedFinished() {
		FarmingStateTracker.RecordFarmingStarted("tracker-farm", T0);
		FarmingStateTracker.RecordFarmingStopped("tracker-farm", T1);
		FarmingStateTracker.RecordFarmingFinished("tracker-farm", farmedSomething: true, T2);

		BotFarmingRecord? snapshot = FarmingStateTracker.GetSnapshot("tracker-farm");

		Assert.Equal(T0, snapshot!.LastFarmingStartedUtc);
		Assert.Equal(T1, snapshot.LastFarmingStoppedUtc);
		Assert.Equal(T2, snapshot.LastFarmingFinishedUtc);
		Assert.True(snapshot.LastFinishedFarmedSomething);
	}

	[Fact]
	public void RecordFarmingFinished_SecondFinishOverwritesFarmedSomething() {
		FarmingStateTracker.RecordFarmingFinished("tracker-fin", farmedSomething: true, T0);
		FarmingStateTracker.RecordFarmingFinished("tracker-fin", farmedSomething: false, T1);

		BotFarmingRecord? snapshot = FarmingStateTracker.GetSnapshot("tracker-fin");

		Assert.Equal(T1, snapshot!.LastFarmingFinishedUtc);
		Assert.False(snapshot.LastFinishedFarmedSomething);
	}

	[Fact]
	public void GetSnapshot_UnknownBot_ReturnsNull() {
		Assert.Null(FarmingStateTracker.GetSnapshot("tracker-unknown-bot"));
	}

	[Fact]
	public void Records_ArePerBotAndCaseInsensitive() {
		FarmingStateTracker.RecordLoggedOn("Tracker-Case", T0);
		FarmingStateTracker.RecordLoggedOn("tracker-other", T1);

		Assert.Equal(T0, FarmingStateTracker.GetSnapshot("tracker-case")!.LastLoggedOnUtc);
		Assert.Equal(T1, FarmingStateTracker.GetSnapshot("TRACKER-OTHER")!.LastLoggedOnUtc);
		Assert.Null(FarmingStateTracker.GetSnapshot("tracker-case")!.LoadedAtUtc);
	}
}
