using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.IPC.Controllers.Api;
using ArchiSteamFarm.IPC.Responses;
using Microsoft.AspNetCore.Mvc;

namespace ASFPlus;

[Route("Api/BadgeCrafting")]
public sealed class BadgeCraftingController : ArchiController {
	private readonly IBadgeCraftingEndpointService _service;

	public BadgeCraftingController() : this(new BadgeCraftingEndpointService()) {
	}

	internal BadgeCraftingController(IBadgeCraftingEndpointService service) {
		_service = service ?? throw new ArgumentNullException(nameof(service));
	}

	[HttpPost("Craft")]
	[ProducesResponseType(typeof(GenericResponse<BadgeCraftingResult>), (int) HttpStatusCode.OK)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.NotFound)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.Conflict)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.ServiceUnavailable)]
	public async Task<ActionResult<GenericResponse<BadgeCraftingResult>>> CraftAsync(
		[FromBody] CraftBadgesRequest? request,
		CancellationToken cancellationToken = default) {
		if (request is null) {
			return BadRequest(new GenericResponse(false, "Badge craft request is required."));
		}

		string? validationError = BotConfigRequestValidator.ValidateCraftBadgesRequest(request);
		if (validationError is not null) {
			return BadRequest(new GenericResponse(false, validationError));
		}

		try {
			BadgeCraftingResult result = await _service.CraftAsync(request.BotName, request.Count, cancellationToken).ConfigureAwait(false);
			return Ok(new GenericResponse<BadgeCraftingResult>(true, result.Message, result));
		} catch (BadgeCraftingApiException exception) {
			return MapServiceException(exception);
		}
	}

	private ObjectResult MapServiceException(BadgeCraftingApiException exception)
		=> exception.ErrorCode switch {
			"bot-not-found" => NotFound(new GenericResponse(false, exception.Message)),
			"bot-not-connected" => Conflict(new GenericResponse(false, exception.Message)),
			"badges-fetch-failed" => StatusCode((int) HttpStatusCode.ServiceUnavailable, new GenericResponse(false, exception.Message)),
			_ => StatusCode((int) HttpStatusCode.InternalServerError, new GenericResponse(false, "Badge crafting failed."))
		};
}
