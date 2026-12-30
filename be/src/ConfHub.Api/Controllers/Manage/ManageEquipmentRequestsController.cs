using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Common;
using ConfHub.Application.Equipment;
using ConfHub.Application.Equipment.AddSessionEquipment;
using ConfHub.Application.Equipment.GetEquipmentRequests;
using ConfHub.Application.Equipment.ReviewEquipmentRequest;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Manage;

[ApiController]
[Route("api/manage/conferences/{conferenceId:guid}/equipment-requests")]
[MustHavePermission(Permissions.ServiceManage)]
public sealed class ManageEquipmentRequestsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<EquipmentRequestResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEquipmentRequests(Guid conferenceId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetEquipmentRequestsQuery(conferenceId), cancellationToken);
        return Ok(response);
    }

    [HttpPost]
    [ProducesResponseType<CreatedIdResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddSessionEquipment(
        Guid conferenceId,
        AddSessionEquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var command = new AddSessionEquipmentCommand(conferenceId, request.SessionId, request.ServiceItemId, request.Quantity);
        var response = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetEquipmentRequests), new { conferenceId }, response);
    }

    [HttpPut("{equipmentRequestId:guid}/review")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReviewEquipmentRequest(
        Guid conferenceId,
        Guid equipmentRequestId,
        EquipmentReviewRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ReviewEquipmentRequestCommand(
            conferenceId, equipmentRequestId, request.IsApproved, request.Quantity);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }
}
