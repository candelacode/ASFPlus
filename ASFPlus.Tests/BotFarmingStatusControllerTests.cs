using ArchiSteamFarm.IPC.Controllers.Api;
using ArchiSteamFarm.IPC.Responses;
using Microsoft.AspNetCore.Mvc;

namespace ASFPlus.Tests;

public sealed class BotFarmingStatusControllerTests {
	private static BotManagerController CreateController()
		=> new(static _ => null);

	[Fact]
	public void GetFarmingStatus_NullRequestReturnsBadRequest() {
		var controller = CreateController();

		var action = controller.GetFarmingStatus(null);

		Assert.IsType<BadRequestObjectResult>(action.Result);
	}

	[Fact]
	public void GetFarmingStatus_EmptyBotNamesReturnsBadRequest() {
		var controller = CreateController();

		var action = controller.GetFarmingStatus(new BotFarmingStatusRequest([]));

		Assert.IsType<BadRequestObjectResult>(action.Result);
	}

	[Fact]
	public void GetFarmingStatus_InvalidBotNameReturnsBadRequest() {
		var controller = CreateController();

		var action = controller.GetFarmingStatus(new BotFarmingStatusRequest(["../outside"]));

		Assert.IsType<BadRequestObjectResult>(action.Result);
	}

	[Fact]
	public void GetFarmingStatus_ValidBatchReturnsNotLoadedEntries() {
		var controller = CreateController();

		var action = controller.GetFarmingStatus(new BotFarmingStatusRequest(["farming-ctrl-a", "farming-ctrl-b"]));

		var result = Assert.IsType<OkObjectResult>(action.Result);
		var response = Assert.IsType<GenericResponse<IReadOnlyDictionary<string, BotFarmingStateResponse>>>(result.Value);
		Assert.True(response.Success);
		Assert.Equal(2, response.Result!.Count);
		Assert.All(response.Result.Values, entry => {
			Assert.False(entry.Loaded);
			Assert.Equal("NotLoaded", entry.FarmingState);
		});
	}

	[Fact]
	public void GetFarmingStatus_DoesNotMutateConfigDirectory() {
		var controller = CreateController();
		string configDirectory = new AsfConfigDirectory().ConfigDirectoryPath;
		string?[] before = Directory.Exists(configDirectory)
			? Directory.GetFiles(configDirectory).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray()
			: [];

		var action = controller.GetFarmingStatus(new BotFarmingStatusRequest(["farming-ctrl-readonly"]));

		Assert.IsType<OkObjectResult>(action.Result);
		string?[] after = Directory.Exists(configDirectory)
			? Directory.GetFiles(configDirectory).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray()
			: [];
		Assert.Equal(before, after);
	}

	[Fact]
	public void BotManagerController_InheritsArchiControllerAuthentication() {
		Assert.True(typeof(ArchiController).IsAssignableFrom(typeof(BotManagerController)));
	}
}
