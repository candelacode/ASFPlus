using System.Text.Json;
using ArchiSteamFarm.Helpers.Json;

namespace ASFPlus.Tests;

public sealed class BadgeCraftingWebRequestTests {
	private static BadgeCraftingWebRequest.CraftBadgeResponse? Parse(string json) =>
		JsonSerializer.Deserialize<BadgeCraftingWebRequest.CraftBadgeResponse>(json, JsonUtilities.DefaultJsonSerializerOptions);

	[Fact]
	public void IsCraftSuccess_SuccessFieldOk_ReturnsTrue() {
		var response = Parse("""{"success":1}""");

		Assert.True(BadgeCraftingWebRequest.IsCraftSuccess(response));
	}

	[Fact]
	public void IsCraftSuccess_SuccessFieldNonOk_ReturnsFalse() {
		var response = Parse("""{"success":8}""");

		Assert.False(BadgeCraftingWebRequest.IsCraftSuccess(response));
	}

	[Fact]
	public void IsCraftSuccess_LegacyResultOk_ReturnsTrue() {
		var response = Parse("""{"result":1}""");

		Assert.True(BadgeCraftingWebRequest.IsCraftSuccess(response));
	}

	[Fact]
	public void IsCraftSuccess_MissingFields_ReturnsFalse() {
		var response = Parse("{}");

		Assert.False(BadgeCraftingWebRequest.IsCraftSuccess(response));
	}

	[Fact]
	public void IsCraftSuccess_SuccessFieldTakesPrecedenceOverLegacyResult() {
		var response = Parse("""{"success":8,"result":1}""");

		Assert.False(BadgeCraftingWebRequest.IsCraftSuccess(response));
	}

	[Fact]
	public void IsCraftSuccess_NullResponse_ReturnsFalse() {
		Assert.False(BadgeCraftingWebRequest.IsCraftSuccess(null));
	}

	[Fact]
	public void ClassifyContent_SuccessOk_ReturnsCrafted() {
		Assert.Equal(CraftAttemptOutcome.Crafted, BadgeCraftingWebRequest.ClassifyContent(Parse("""{"success":1}""")));
	}

	[Theory]
	[InlineData("""{"success":8}""")]
	[InlineData("""{}""")]
	[InlineData(null)]
	public void ClassifyContent_NotConfirmed_ReturnsRejected(string? json) {
		var response = json is null ? null : Parse(json);

		Assert.Equal(CraftAttemptOutcome.Rejected, BadgeCraftingWebRequest.ClassifyContent(response));
	}
}
