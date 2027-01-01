using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ArchiSteamFarm.IPC.Controllers.Api;
using ArchiSteamFarm.IPC.Responses;
using ArchiSteamFarm.Steam;
using Microsoft.AspNetCore.Mvc;

namespace ASFPlus;

[Route("Api/BotManager")]
public sealed class BotManagerController : ArchiController {
	private readonly BotManagementService service;
	private readonly Func<string, Bot?>? farmingBotResolver;

	public BotManagerController() : this(null) {
	}

	internal BotManagerController(Func<string, Bot?>? farmingBotResolver) {
		service = new BotManagementService();
		this.farmingBotResolver = farmingBotResolver;
	}

	[HttpPost("Enable")]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.OK)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
	public async Task<ActionResult<GenericResponse>> EnableBot([FromQuery] string botName, CancellationToken cancellationToken = default) {
		if (string.IsNullOrWhiteSpace(botName)) {
			return BadRequest(new GenericResponse(false, "Bot name is required."));
		}

		try {
			await service.EnableBotAsync(botName, cancellationToken).ConfigureAwait(false);
			return Ok(new GenericResponse(true));
		} catch (Exception e) {
			return StatusCode((int) HttpStatusCode.InternalServerError, new GenericResponse(false, e.Message));
		}
	}

	[HttpPost("Disable")]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.OK)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
	public async Task<ActionResult<GenericResponse>> DisableBot([FromQuery] string botName, CancellationToken cancellationToken = default) {
		if (string.IsNullOrWhiteSpace(botName)) {
			return BadRequest(new GenericResponse(false, "Bot name is required."));
		}

		try {
			await service.DisableBotAsync(botName, cancellationToken).ConfigureAwait(false);
			return Ok(new GenericResponse(true));
		} catch (Exception e) {
			return StatusCode((int) HttpStatusCode.InternalServerError, new GenericResponse(false, e.Message));
		}
	}

	[HttpGet("IsEnabled/{botName}")]
	[ProducesResponseType(typeof(GenericResponse<bool>), (int) HttpStatusCode.OK)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.NotFound)]
	public async Task<ActionResult<GenericResponse<bool>>> IsBotEnabled(string botName, CancellationToken cancellationToken = default) {
		if (string.IsNullOrWhiteSpace(botName)) {
			return BadRequest(new GenericResponse(false, "Bot name is required."));
		}

		try {
			var result = await service.IsBotEnabledAsync(botName, cancellationToken).ConfigureAwait(false);

			if (result is null) {
				return NotFound(new GenericResponse(false, $"Bot '{botName}' not found."));
			}

			return Ok(new GenericResponse<bool>(result.Value));
		} catch (Exception e) {
			return StatusCode((int) HttpStatusCode.InternalServerError, new GenericResponse(false, e.Message));
		}
	}

	[HttpGet("Status")]
	[ProducesResponseType(typeof(GenericResponse<BotStatusResponse>), (int) HttpStatusCode.OK)]
	public async Task<ActionResult<GenericResponse<BotStatusResponse>>> GetBotStatus(CancellationToken cancellationToken = default) {
		try {
			var enabled = await service.GetEnabledBotsAsync(cancellationToken).ConfigureAwait(false);
			var disabled = await service.GetDisabledBotsAsync(cancellationToken).ConfigureAwait(false);

			var response = new BotStatusResponse {
				Enabled = enabled,
				Disabled = disabled
			};

			return Ok(new GenericResponse<BotStatusResponse>(response));
		} catch (Exception e) {
			return StatusCode((int) HttpStatusCode.InternalServerError, new GenericResponse(false, e.Message));
		}
	}

	[HttpPost("FarmingStatus")]
	[ProducesResponseType(typeof(GenericResponse<IReadOnlyDictionary<string, BotFarmingStateResponse>>), (int) HttpStatusCode.OK)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.BadRequest)]
	[ProducesResponseType(typeof(GenericResponse), (int) HttpStatusCode.InternalServerError)]
	public ActionResult<GenericResponse<IReadOnlyDictionary<string, BotFarmingStateResponse>>> GetFarmingStatus([FromBody] BotFarmingStatusRequest? request) {
		if (request is null) {
			return BadRequest(new GenericResponse(false, "Bot names are required."));
		}

		string? validationError = BotConfigRequestValidator.ValidateFarmingStatusRequest(request);
		if (validationError is not null) {
			return BadRequest(new GenericResponse(false, validationError));
		}

		try {
			IReadOnlyDictionary<string, BotFarmingStateResponse> result = BotFarmingStatusService.GetFarmingStates(request.BotNames, farmingBotResolver);
			return Ok(new GenericResponse<IReadOnlyDictionary<string, BotFarmingStateResponse>>(result));
		} catch (Exception e) {
			return StatusCode((int) HttpStatusCode.InternalServerError, new GenericResponse(false, e.Message));
		}
	}
}

public sealed class BotStatusResponse {
	public IReadOnlyList<string> Enabled { get; set; } = Array.Empty<string>();
	public IReadOnlyList<string> Disabled { get; set; } = Array.Empty<string>();
}
