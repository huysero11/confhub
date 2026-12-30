using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Conferences.RemoveBreakService;
using ConfHub.Application.Conferences.SetBreakService;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Manage;

// Tách khỏi ManageConferenceDaysController vì cần quyền khác (Service.Manage thay cho Conference.Manage).
[ApiController]
[Route("api/manage/conferences/{conferenceId:guid}/days/{dayId:guid}/breaks/{breakId:guid}/service")]
[MustHavePermission(Permissions.ServiceManage)]
public sealed class ManageBreakServiceController(ISender sender) : ControllerBase
{
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetBreakService(
        Guid conferenceId,
        Guid dayId,
        Guid breakId,
        BreakServiceRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SetBreakServiceCommand(conferenceId, dayId, breakId, request.ServiceItemId, request.IsServiceOptional);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveBreakService(
        Guid conferenceId,
        Guid dayId,
        Guid breakId,
        CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveBreakServiceCommand(conferenceId, dayId, breakId), cancellationToken);
        return NoContent();
    }
}
