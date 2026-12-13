using System.Reflection;
using ArchiSteamFarm.IPC.Controllers.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace ASFPlus.Tests;

public sealed class BotConfigControllerSecurityTests {
	[Fact]
	public void ConfigActionsRemainUnderASFIPCApiAuthentication() {
		Type controllerType = typeof(BotConfigController);
		var route = controllerType.GetCustomAttribute<RouteAttribute>(inherit: false);
		MethodInfo[] actions = controllerType
			.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
			.Where(method => method.GetCustomAttribute<HttpMethodAttribute>() is not null)
			.ToArray();

		Assert.True(typeof(ArchiController).IsAssignableFrom(controllerType));
		Assert.Equal("Api/BotConfig", route?.Template);
		Assert.Equal(5, actions.Length);
		Assert.Null(controllerType.GetCustomAttribute<AllowAnonymousAttribute>());
		Assert.All(actions, action => Assert.Null(action.GetCustomAttribute<AllowAnonymousAttribute>()));
	}
}
