using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Registrations;
using ConfHub.Application.Registrations.ApproveRegistrations;
using ConfHub.Application.Registrations.GetRegistrations;
using ConfHub.Application.Registrations.RejectRegistrations;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Manage;

[ApiController]
[Route("api/manage/conferences/{conferenceId:guid}/registrations")]
[MustHavePermission(Permissions.RegistrationManage)]
public sealed class ManageRegistrationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<RegistrationPageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRegistrations(
        Guid conferenceId,
        [FromQuery] string? status,
        [FromQuery] Guid? ticketTypeId,
        [FromQuery] string? q,
        [FromQuery] int? page,
        CancellationToken cancellationToken)
    {
        var query = new GetRegistrationsQuery(conferenceId, status, ticketTypeId, q, page ?? 1);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    [HttpPost("approve")]
    [ProducesResponseType<RegistrationBatchResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ApproveRegistrations(
        Guid conferenceId,
        RegistrationIdsRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ApproveRegistrationsCommand(conferenceId, request.RegistrationIds);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }

    [HttpPost("reject")]
    [ProducesResponseType<RegistrationBatchResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RejectRegistrations(
        Guid conferenceId,
        RegistrationIdsRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RejectRegistrationsCommand(conferenceId, request.RegistrationIds);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }
}
