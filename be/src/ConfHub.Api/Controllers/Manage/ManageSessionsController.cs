using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Common;
using ConfHub.Application.Sessions;
using ConfHub.Application.Sessions.CreateSession;
using ConfHub.Application.Sessions.DeleteSession;
using ConfHub.Application.Sessions.GetSession;
using ConfHub.Application.Sessions.GetSessions;
using ConfHub.Application.Sessions.UpdateSession;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Manage;

[ApiController]
[Route("api/manage/conferences/{conferenceId:guid}/sessions")]
[MustHavePermission(Permissions.SessionManage)]
public sealed class ManageSessionsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<SessionListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var query = new GetSessionsQuery(conferenceId);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    [HttpPost]
    [ProducesResponseType<CreatedIdResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateSession(
        Guid conferenceId,
        SessionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateSessionCommand(
            conferenceId,
            request.TitleVi,
            request.TitleEn,
            request.AbstractVi,
            request.AbstractEn,
            request.TrackId,
            request.DurationMinutes,
            request.ExpectedSize);
        var response = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetSession), new { conferenceId, sessionId = response.Id }, response);
    }

    [HttpGet("{sessionId:guid}")]
    [ProducesResponseType<SessionDetailResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSession(
        Guid conferenceId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var query = new GetSessionQuery(conferenceId, sessionId);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    [HttpPut("{sessionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateSession(
        Guid conferenceId,
        Guid sessionId,
        SessionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateSessionCommand(
            conferenceId,
            sessionId,
            request.TitleVi,
            request.TitleEn,
            request.AbstractVi,
            request.AbstractEn,
            request.TrackId,
            request.DurationMinutes,
            request.ExpectedSize);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{sessionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSession(
        Guid conferenceId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var command = new DeleteSessionCommand(conferenceId, sessionId);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }
}
