using System;
using System.Collections.Generic;
using System.Linq;
using ArchiSteamFarm.Steam.Data;

namespace ASFPlus;

internal static class CSItemUtilities {
	internal const uint CSAppID = 730;
	internal const ulong CSContextID = 2;

	internal enum ForwardMasterDecision {
		Forward,
		NoMaster,
		MasterIsSelf
	}

	internal static ForwardMasterDecision EvaluateMasterForForwarding(ulong masterSteamID, ulong botSteamID) {
		if (masterSteamID == 0) {
			return ForwardMasterDecision.NoMaster;
		}

		if (masterSteamID == botSteamID) {
			return ForwardMasterDecision.MasterIsSelf;
		}

		return ForwardMasterDecision.Forward;
	}

	internal static HashSet<Asset> FilterCsItems(IEnumerable<Asset> items) {
		ArgumentNullException.ThrowIfNull(items);

		return items.Where(item => item.AppID == CSAppID).ToHashSet();
	}

	internal static (HashSet<Asset> Tradable, int SkippedCount) SplitTradableItems(IEnumerable<Asset> items) {
		ArgumentNullException.ThrowIfNull(items);

		var tradable = new HashSet<Asset>();
		int skippedCount = 0;

		foreach (Asset item in items) {
			if (item.Description is { Tradable: false }) {
				skippedCount++;
				continue;
			}

			tradable.Add(item);
		}

		return (tradable, skippedCount);
	}
}
