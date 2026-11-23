using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Api.Controllers.Speaking.Requests;
using ConfHub.Application.Speakers;
using ConfHub.Application.Speaking;
using ConfHub.Application.Speaking.GetMyAvailability;
using ConfHub.Application.Speaking.GetMyInvitations;
using ConfHub.Application.Speaking.RespondInvitation;
using ConfHub.Application.Speaking.SetMyAvailability;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Speaking;

// Diễn giả không phải vai trò: ai đăng nhập cũng vào được, handler chỉ trả lời mời của chính người gọi.
[ApiController]
[Route("api/me/speaking")]
[Authorize]
public sealed class MeSpeakingController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<MyConferenceInvitationsResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyInvitations(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetMyInvitationsQuery(), cancellationToken);
        return Ok(response);
    }

    [HttpPut("sessions/{sessionId:guid}")]
    [ProducesResponseType<RespondInvitationResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RespondInvitation(
        Guid sessionId,
        RespondInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RespondInvitationCommand(sessionId, request.Response);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }

    [HttpGet("conferences/{conferenceId:guid}/availability")]
    [ProducesResponseType<AvailabilityResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyAvailability(
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetMyAvailabilityQuery(conferenceId), cancellationToken);
        return Ok(response);
    }

    [HttpPut("conferences/{conferenceId:guid}/availability")]
    [ProducesResponseType<AvailabilityResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetMyAvailability(
        Guid conferenceId,
        AvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SetMyAvailabilityCommand(conferenceId, request.Days);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }
}
