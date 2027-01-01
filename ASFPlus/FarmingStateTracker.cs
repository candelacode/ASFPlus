using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace ASFPlus;

/// <summary>
/// Plugin-observed lifecycle and farming transition timestamps for one bot.
/// Mutated only through <see cref="FarmingStateTracker"/> under
/// <see cref="SyncRoot"/>; readers use <see cref="Snapshot"/> copies.
/// </summary>
internal sealed class BotFarmingRecord {
	internal object SyncRoot { get; } = new();

	internal DateTime? LoadedAtUtc { get; set; }

	internal DateTime? LastLoggedOnUtc { get; set; }

	internal DateTime? LastDisconnectedUtc { get; set; }

	internal DateTime? LastFarmingStartedUtc { get; set; }

	internal DateTime? LastFarmingStoppedUtc { get; set; }

	internal DateTime? LastFarmingFinishedUtc { get; set; }

	internal bool? LastFinishedFarmedSomething { get; set; }

	internal BotFarmingRecord Snapshot() {
		lock (SyncRoot) {
			return new BotFarmingRecord {
				LoadedAtUtc = LoadedAtUtc,
				LastLoggedOnUtc = LastLoggedOnUtc,
				LastDisconnectedUtc = LastDisconnectedUtc,
				LastFarmingStartedUtc = LastFarmingStartedUtc,
				LastFarmingStoppedUtc = LastFarmingStoppedUtc,
				LastFarmingFinishedUtc = LastFarmingFinishedUtc,
				LastFinishedFarmedSomething = LastFinishedFarmedSomething
			};
		}
	}
}

/// <summary>
/// Records per-bot lifecycle/farming transitions observed by the plugin
/// (bot init, logged on/off, farming started/stopped/finished) so the
/// farming-status API can report when each state began. Records are keyed
/// by bot name and retained after a bot unloads: the timestamps describe
/// the last observed episode and readers must not treat them as live state.
/// </summary>
internal static class FarmingStateTracker {
	private static readonly ConcurrentDictionary<string, BotFarmingRecord> Records = new(StringComparer.OrdinalIgnoreCase);

	internal static BotFarmingRecord? GetSnapshot(string botName) {
		ArgumentException.ThrowIfNullOrEmpty(botName);

		return Records.TryGetValue(botName, out BotFarmingRecord? record) ? record.Snapshot() : null;
	}

	internal static void RecordLoaded(string botName, DateTime utcNow)
		=> Update(botName, record => record.LoadedAtUtc = utcNow);

	internal static void RecordLoggedOn(string botName, DateTime utcNow)
		=> Update(botName, record => record.LastLoggedOnUtc = utcNow);

	internal static void RecordDisconnected(string botName, DateTime utcNow)
		=> Update(botName, record => record.LastDisconnectedUtc = utcNow);

	internal static void RecordFarmingStarted(string botName, DateTime utcNow)
		=> Update(botName, record => record.LastFarmingStartedUtc = utcNow);

	internal static void RecordFarmingStopped(string botName, DateTime utcNow)
		=> Update(botName, record => record.LastFarmingStoppedUtc = utcNow);

	internal static void RecordFarmingFinished(string botName, bool farmedSomething, DateTime utcNow)
		=> Update(botName, record => {
			record.LastFarmingFinishedUtc = utcNow;
			record.LastFinishedFarmedSomething = farmedSomething;
		});

	internal static void Reset() => Records.Clear();

	private static void Update(string botName, Action<BotFarmingRecord> update) {
		ArgumentException.ThrowIfNullOrEmpty(botName);
		ArgumentNullException.ThrowIfNull(update);

		BotFarmingRecord record = Records.GetOrAdd(botName, static _ => new BotFarmingRecord());

		lock (record.SyncRoot) {
			update(record);
		}
	}
}
