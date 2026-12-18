using System.Reflection;
using ArchiSteamFarm.IPC.Controllers.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace ASFPlus.Tests;

public sealed class BadgeCraftingControllerSecurityTests {
	[Fact]
	public void CraftActionRemainsUnderASFIPCApiAuthentication() {
		Type controllerType = typeof(BadgeCraftingController);
		var route = controllerType.GetCustomAttribute<RouteAttribute>(inherit: false);
		MethodInfo[] actions = controllerType
			.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
			.Where(method => method.GetCustomAttribute<HttpMethodAttribute>() is not null)
			.ToArray();

		Assert.True(typeof(ArchiController).IsAssignableFrom(controllerType));
		Assert.Equal("Api/BadgeCrafting", route?.Template);
		Assert.Single(actions);
		Assert.Null(controllerType.GetCustomAttribute<AllowAnonymousAttribute>());
		Assert.All(actions, action => Assert.Null(action.GetCustomAttribute<AllowAnonymousAttribute>()));
	}
}
