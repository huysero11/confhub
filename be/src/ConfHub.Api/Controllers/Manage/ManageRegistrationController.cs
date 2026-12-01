using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.CloseRegistration;
using ConfHub.Application.Conferences.OpenRegistration;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Manage;

// Mở / đóng đăng ký là đổi trạng thái hội nghị nên dùng quyền Conference.Manage (BR45, BR46).
[ApiController]
[Route("api/manage/conferences/{conferenceId:guid}/registration")]
[MustHavePermission(Permissions.ConferenceManage)]
public sealed class ManageRegistrationController(ISender sender) : ControllerBase
{
    [HttpPost("open")]
    [ProducesResponseType<RegistrationStateResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> OpenRegistration(
        Guid conferenceId,
        OpenRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        var command = new OpenRegistrationCommand(conferenceId, request.RegistrationCloseAt);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }

    [HttpPost("close")]
    [ProducesResponseType<RegistrationStateResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CloseRegistration(
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var command = new CloseRegistrationCommand(conferenceId);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }
}
