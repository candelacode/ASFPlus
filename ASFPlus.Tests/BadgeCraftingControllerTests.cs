using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.IPC.Responses;
using Microsoft.AspNetCore.Mvc;

namespace ASFPlus.Tests;

public sealed class BadgeCraftingControllerTests {
	[Fact]
	public async Task CraftAsync_NullRequest_ReturnsBadRequestWithoutCallingService() {
		var service = new FakeBadgeCraftingEndpointService((_, _, _) => Task.FromResult(new BadgeCraftingResult(0, 0, 0, "unused")));
		var controller = new BadgeCraftingController(service);

		var action = await controller.CraftAsync(null, CancellationToken.None);

		var result = Assert.IsType<BadRequestObjectResult>(action.Result);
		var response = Assert.IsType<GenericResponse>(result.Value);
		Assert.False(response.Success);
		Assert.Equal(0, service.Calls);
	}

	[Fact]
	public async Task CraftAsync_InvalidCount_ReturnsBadRequestWithoutCallingService() {
		var service = new FakeBadgeCraftingEndpointService((_, _, _) => Task.FromResult(new BadgeCraftingResult(0, 0, 0, "unused")));
		var controller = new BadgeCraftingController(service);

		var action = await controller.CraftAsync(new CraftBadgesRequest("bot1", 0), CancellationToken.None);

		Assert.IsType<BadRequestObjectResult>(action.Result);
		Assert.Equal(0, service.Calls);
	}

	[Fact]
	public async Task CraftAsync_ValidRequest_ReturnsStructuredCounts() {
		using var cts = new CancellationTokenSource();
		var expected = new BadgeCraftingResult(30, 32, 2, "<bot1> Crafted 30/32 badge(s) successfully.");
		var service = new FakeBadgeCraftingEndpointService((_, _, _) => Task.FromResult(expected));
		var controller = new BadgeCraftingController(service);

		var action = await controller.CraftAsync(new CraftBadgesRequest("bot1", 30), cts.Token);

		var result = Assert.IsType<OkObjectResult>(action.Result);
		var response = Assert.IsType<GenericResponse<BadgeCraftingResult>>(result.Value);
		Assert.True(response.Success);
		Assert.Equal(expected, response.Result);
		Assert.Equal(expected.Message, response.Message);
		Assert.Equal(1, service.Calls);
		Assert.Equal("bot1", service.LastBotName);
		Assert.Equal(30, service.LastCount);
		Assert.Equal(cts.Token, service.LastToken);
	}

	[Theory]
	[InlineData("bot-not-found", (int) HttpStatusCode.NotFound)]
	[InlineData("bot-not-connected", (int) HttpStatusCode.Conflict)]
	[InlineData("badges-fetch-failed", (int) HttpStatusCode.ServiceUnavailable)]
	public async Task CraftAsync_ServiceFailure_MapsStatusCode(string errorCode, int expectedStatus) {
		var service = new FakeBadgeCraftingEndpointService((_, _, _) => Task.FromException<BadgeCraftingResult>(new BadgeCraftingApiException(errorCode, "safe failure")));
		var controller = new BadgeCraftingController(service);

		var action = await controller.CraftAsync(new CraftBadgesRequest("bot1"), CancellationToken.None);

		var result = Assert.IsAssignableFrom<ObjectResult>(action.Result);
		Assert.Equal(expectedStatus, result.StatusCode);
		var response = Assert.IsType<GenericResponse>(result.Value);
		Assert.False(response.Success);
		Assert.Equal("safe failure", response.Message);
	}

	[Fact]
	public async Task CraftAsync_CancellationPropagates() {
		CancellationToken canceledToken = new(canceled: true);
		var service = new FakeBadgeCraftingEndpointService((_, _, _) => Task.FromCanceled<BadgeCraftingResult>(canceledToken));
		var controller = new BadgeCraftingController(service);

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.CraftAsync(new CraftBadgesRequest("bot1"), canceledToken));
		Assert.Equal(canceledToken, service.LastToken);
	}

	private sealed class FakeBadgeCraftingEndpointService : IBadgeCraftingEndpointService {
		private readonly Func<string, int?, CancellationToken, Task<BadgeCraftingResult>> _handler;

		public FakeBadgeCraftingEndpointService(Func<string, int?, CancellationToken, Task<BadgeCraftingResult>> handler) {
			_handler = handler;
		}

		public int Calls { get; private set; }
		public string? LastBotName { get; private set; }
		public int? LastCount { get; private set; }
		public CancellationToken LastToken { get; private set; }

		public Task<BadgeCraftingResult> CraftAsync(string botName, int? count, CancellationToken cancellationToken) {
			Calls++;
			LastBotName = botName;
			LastCount = count;
			LastToken = cancellationToken;

			return _handler(botName, count, cancellationToken);
		}
	}
}
