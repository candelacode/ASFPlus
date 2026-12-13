using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.IPC.Controllers.Api;
using ArchiSteamFarm.IPC.Responses;
using Microsoft.AspNetCore.Mvc;

namespace ASFPlus;

[Route("Api/BotConfig")]
public sealed class BotConfigController : ArchiController {
	private readonly BotConfigService _service;

	public BotConfigController() : this(new BotConfigService()) {
	}

	internal BotConfigController(BotConfigService service) {
		_service = service ?? throw new System.ArgumentNullException(nameof(service));
	}

	[HttpGet("Templates")]
	[ProducesResponseType(typeof(GenericResponse<IReadOnlyList<BotConfigTemplateResponse>>), (int) HttpStatusCode.OK)]
	public async Task<ActionResult<GenericResponse<IReadOnlyList<BotConfigTemplateResponse>>>> GetTemplatesAsync(
		CancellationToken cancellationToken = default) {
		var templates = await _service.GetTemplatesAsync(cancellationToken).ConfigureAwait(false);
		return Ok(new GenericResponse<IReadOnlyList<BotConfigTemplateResponse>>(templates));
	}

	[HttpPost("Create")]
	[ProducesResponseType(typeof(GenericResponse<BotConfigOperationResponse>), (int) HttpStatusCode.OK)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.Conflict)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.ServiceUnavailable)]
	public async Task<ActionResult<GenericResponse<BotConfigOperationResponse>>> CreateConfigAsync(
		[FromBody] CreateBotConfigRequest? request,
		CancellationToken cancellationToken = default) {
		if (request is null) {
			return BadRequest(new GenericResponse(false, "Config creation request is required."));
		}

		try {
			var result = await _service.CreateConfigAsync(request, cancellationToken).ConfigureAwait(false);
			return Ok(new GenericResponse<BotConfigOperationResponse>(true, result.Message, result));
		} catch (BotConfigServiceException exception) {
			return MapServiceException(exception);
		}
	}

	[HttpPost("Status")]
	[ProducesResponseType(typeof(GenericResponse<BotConfigStatusResponse>), (int) HttpStatusCode.OK)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
	public ActionResult<GenericResponse<BotConfigStatusResponse>> GetStatuses([FromBody] BotConfigStatusRequest? request) {
		try {
			var result = _service.GetStatuses(request);
			return Ok(new GenericResponse<BotConfigStatusResponse>(result));
		} catch (BotConfigServiceException exception) {
			return MapServiceException(exception);
		}
	}

	[HttpPost("LevelUp/Inspect")]
	[ProducesResponseType(typeof(GenericResponse<LevelUpConfigInspectionResponse>), (int) HttpStatusCode.OK)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
	public async Task<ActionResult<GenericResponse<LevelUpConfigInspectionResponse>>> InspectLevelUpConfigAsync(
		[FromBody] LevelUpConfigInspectionRequest? request,
		CancellationToken cancellationToken = default) {
		try {
			var result = await _service.InspectLevelUpConfigAsync(request, cancellationToken).ConfigureAwait(false);
			return Ok(new GenericResponse<LevelUpConfigInspectionResponse>(result));
		} catch (BotConfigServiceException exception) {
			return MapServiceException(exception);
		}
	}

	[HttpPut("LevelUp/Preferences")]
	[ProducesResponseType(typeof(GenericResponse<BotConfigOperationResponse>), (int) HttpStatusCode.OK)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.UnprocessableEntity)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.ServiceUnavailable)]
	public async Task<ActionResult<GenericResponse<BotConfigOperationResponse>>> UpdateLevelUpPreferencesAsync(
		[FromBody] UpdateBotConfigPreferencesRequest? request,
		CancellationToken cancellationToken = default) {
		try {
			var result = await _service.UpdateLevelUpPreferencesAsync(request, cancellationToken).ConfigureAwait(false);
			return Ok(new GenericResponse<BotConfigOperationResponse>(true, result.Message, result));
		} catch (BotConfigServiceException exception) {
			return MapServiceException(exception);
		}
	}

	private ObjectResult MapServiceException(BotConfigServiceException exception)
		=> exception.ErrorCode switch {
			"invalid-request" or "unknown-template" or "invalid-template-json"
				=> BadRequest(new GenericResponse(false, exception.Message)),
			"config-not-found" or "config-invalid"
				=> UnprocessableEntity(new GenericResponse(false, exception.Message)),
			"config-conflict"
				=> Conflict(new GenericResponse(false, exception.Message)),
			"config-unavailable"
				=> StatusCode((int) HttpStatusCode.ServiceUnavailable, new GenericResponse(false, exception.Message)),
			_ => StatusCode((int) HttpStatusCode.InternalServerError, new GenericResponse(false, "Bot config operation failed."))
		};
}
