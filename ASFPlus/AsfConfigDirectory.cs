using System;
using System.IO;
using ArchiSteamFarm;

namespace ASFPlus;

internal sealed class AsfConfigDirectory {
	internal string ConfigDirectoryPath { get; }

	internal AsfConfigDirectory() : this(Directory.GetCurrentDirectory()) {
	}

	internal AsfConfigDirectory(string asfHomeDirectory) {
		ArgumentException.ThrowIfNullOrWhiteSpace(asfHomeDirectory);
		ConfigDirectoryPath = Path.GetFullPath(Path.Combine(asfHomeDirectory, SharedInfo.ConfigDirectory));
	}
}
