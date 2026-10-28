using ArchiSteamFarm;

namespace ASFPlus.Tests;

public sealed class AsfConfigDirectoryTests {
	[Fact]
	public void ConfigDirectoryPath_UsesASFHomeDirectory() {
		string asfHomeDirectory = Path.Combine(Path.GetTempPath(), $"asf-home-{Guid.NewGuid():N}");
		var resolver = new AsfConfigDirectory(asfHomeDirectory);

		Assert.Equal(
			Path.GetFullPath(Path.Combine(asfHomeDirectory, SharedInfo.ConfigDirectory)),
			resolver.ConfigDirectoryPath);
	}

	[Fact]
	public void ConfigDirectoryPath_DefaultsToCurrentWorkingDirectory() {
		var resolver = new AsfConfigDirectory();

		Assert.Equal(
			Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), SharedInfo.ConfigDirectory)),
			resolver.ConfigDirectoryPath);
	}

	[Fact]
	public void Constructor_RejectsEmptyASFHomeDirectory() {
		Assert.Throws<ArgumentException>(() => new AsfConfigDirectory(" "));
	}
}
