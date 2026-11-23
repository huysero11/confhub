using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Common;
using ConfHub.Application.Sessions.InviteSpeaker;
using ConfHub.Application.Sessions.ReinviteSpeaker;
using ConfHub.Application.Sessions.RemoveSpeaker;
using ConfHub.Application.Speakers;
using ConfHub.Application.Speakers.GetConferenceSpeakers;
using ConfHub.Application.Speakers.GetSpeakerAvailability;
using ConfHub.Application.Speakers.SetSpeakerAvailability;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Manage;

[ApiController]
[Route("api/manage/conferences/{conferenceId:guid}")]
[MustHavePermission(Permissions.SpeakerManage)]
public sealed class ManageSpeakersController(ISender sender) : ControllerBase
{
    // ---------- LỜI MỜI ----------
    [HttpPost("sessions/{sessionId:guid}/speakers")]
    [ProducesResponseType<CreatedIdResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> InviteSpeaker(
        Guid conferenceId,
        Guid sessionId,
        InviteSpeakerRequest request,
        CancellationToken cancellationToken)
    {
        var command = new InviteSpeakerCommand(conferenceId, sessionId, request.Email);
        var response = await sender.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPost("sessions/{sessionId:guid}/speakers/{speakerId:guid}/reinvite")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReinviteSpeaker(
        Guid conferenceId,
        Guid sessionId,
        Guid speakerId,
        CancellationToken cancellationToken)
    {
        var command = new ReinviteSpeakerCommand(conferenceId, sessionId, speakerId);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("sessions/{sessionId:guid}/speakers/{speakerId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveSpeaker(
        Guid conferenceId,
        Guid sessionId,
        Guid speakerId,
        CancellationToken cancellationToken)
    {
        var command = new RemoveSpeakerCommand(conferenceId, sessionId, speakerId);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    // ---------- DIỄN GIẢ VÀ GIỜ RẢNH ----------
    [HttpGet("speakers")]
    [ProducesResponseType<List<ConferenceSpeakerResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConferenceSpeakers(
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var query = new GetConferenceSpeakersQuery(conferenceId);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    [HttpGet("speakers/{speakerId:guid}/availability")]
    [ProducesResponseType<AvailabilityResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSpeakerAvailability(
        Guid conferenceId,
        Guid speakerId,
        CancellationToken cancellationToken)
    {
        var query = new GetSpeakerAvailabilityQuery(conferenceId, speakerId);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    [HttpPut("speakers/{speakerId:guid}/availability")]
    [ProducesResponseType<AvailabilityResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetSpeakerAvailability(
        Guid conferenceId,
        Guid speakerId,
        AvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SetSpeakerAvailabilityCommand(conferenceId, speakerId, request.Days);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }
}
