using System.Text.Json;
using ArchiSteamFarm.Plugins.Interfaces;
using ArchiSteamFarm.Web.GitHub.Data;
using Plugin = ASFPlus.ASFPlus;

namespace ASFPlus.Tests;

public sealed class ASFPlusUpdateTests {
	[Fact]
	public void ParseTagAsVersion_LowercaseVPrefix_StripsAndParses() {
		Version version = Plugin.ParseTagAsVersion("v1.2.3.4");

		Assert.Equal(1, version.Major);
		Assert.Equal(2, version.Minor);
		Assert.Equal(3, version.Build);
		Assert.Equal(4, version.Revision);
	}

	[Fact]
	public void ParseTagAsVersion_UppercaseVPrefix_StripsAndParses() {
		Version version = Plugin.ParseTagAsVersion("V1.2.3.4");

		Assert.Equal(1, version.Major);
		Assert.Equal(2, version.Minor);
		Assert.Equal(3, version.Build);
		Assert.Equal(4, version.Revision);
	}

	[Fact]
	public void ParseTagAsVersion_SingleSegmentWithVPrefix_PadsToFourSegments() {
		Version version = Plugin.ParseTagAsVersion("v1");

		Assert.Equal(1, version.Major);
		Assert.Equal(0, version.Minor);
		Assert.Equal(0, version.Build);
		Assert.Equal(0, version.Revision);
	}

	[Fact]
	public void ParseTagAsVersion_TwoSegmentWithVPrefix_PadsToFourSegments() {
		Version version = Plugin.ParseTagAsVersion("v1.0");

		Assert.Equal(1, version.Major);
		Assert.Equal(0, version.Minor);
		Assert.Equal(0, version.Build);
		Assert.Equal(0, version.Revision);
	}

	[Fact]
	public void ParseTagAsVersion_ThreeSegmentWithVPrefix_PadsToFourSegments() {
		Version version = Plugin.ParseTagAsVersion("v1.0.0");

		Assert.Equal(1, version.Major);
		Assert.Equal(0, version.Minor);
		Assert.Equal(0, version.Build);
		Assert.Equal(0, version.Revision);
	}

	[Fact]
	public void ParseTagAsVersion_NoPrefix_ParsesVerbatim() {
		Version version = Plugin.ParseTagAsVersion("1.2.3.4");

		Assert.Equal(1, version.Major);
		Assert.Equal(2, version.Minor);
		Assert.Equal(3, version.Build);
		Assert.Equal(4, version.Revision);
	}

	[Fact]
	public void ParseTagAsVersion_PreReleaseSuffix_StripsSuffixAndParses() {
		Version version = Plugin.ParseTagAsVersion("v1.2.3.4-beta");

		Assert.Equal(1, version.Major);
		Assert.Equal(2, version.Minor);
		Assert.Equal(3, version.Build);
		Assert.Equal(4, version.Revision);
	}

	[Fact]
	public void ParseTagAsVersion_PreReleaseSuffixWithShortTag_StripsAndPads() {
		Version version = Plugin.ParseTagAsVersion("v1-beta");

		Assert.Equal(1, version.Major);
		Assert.Equal(0, version.Minor);
		Assert.Equal(0, version.Build);
		Assert.Equal(0, version.Revision);
	}

	[Fact]
	public void ParseTagAsVersion_UnparseableTag_ThrowsFormatException() {
		Assert.Throws<FormatException>(() => Plugin.ParseTagAsVersion("latest"));
	}

	[Fact]
	public async Task GetTargetReleaseAsset_Asf7_ResolvesV7Zip() {
		IGitHubPluginUpdates plugin = new Plugin();

		IReadOnlyCollection<ReleaseAsset> assets = [
			CreateAsset("ASFPlus-V6.zip"),
			CreateAsset("ASFPlus-V7.zip"),
		];

		ReleaseAsset? asset = await plugin.GetTargetReleaseAsset(new Version(7, 0, 0, 9), "generic", new Version(1, 2, 0, 0), assets).ConfigureAwait(true);

		Assert.NotNull(asset);
		Assert.Equal("ASFPlus-V7.zip", asset.Name);
	}

	[Fact]
	public async Task GetTargetReleaseAsset_Asf6_ResolvesV6Zip() {
		IGitHubPluginUpdates plugin = new Plugin();

		IReadOnlyCollection<ReleaseAsset> assets = [
			CreateAsset("ASFPlus-V6.zip"),
			CreateAsset("ASFPlus-V7.zip"),
		];

		ReleaseAsset? asset = await plugin.GetTargetReleaseAsset(new Version(6, 3, 11, 7), "generic", new Version(1, 2, 0, 0), assets).ConfigureAwait(true);

		Assert.NotNull(asset);
		Assert.Equal("ASFPlus-V6.zip", asset.Name);
	}

	private static ReleaseAsset CreateAsset(string name)
		=> JsonSerializer.Deserialize<ReleaseAsset>($"{{\"browser_download_url\":\"https://example.com/{name}\",\"name\":\"{name}\",\"size\":1}}")
			?? throw new InvalidOperationException($"Could not deserialize test asset {name}.");
}
