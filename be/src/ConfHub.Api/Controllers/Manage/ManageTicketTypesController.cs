using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Common;
using ConfHub.Application.TicketTypes;
using ConfHub.Application.TicketTypes.CreateTicketType;
using ConfHub.Application.TicketTypes.DeleteTicketType;
using ConfHub.Application.TicketTypes.GetTicketTypes;
using ConfHub.Application.TicketTypes.UpdateTicketType;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Manage;

[ApiController]
[Route("api/manage/conferences/{conferenceId:guid}/ticket-types")]
[MustHavePermission(Permissions.TicketManage)]
public sealed class ManageTicketTypesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<TicketTypeResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTicketTypes(
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var query = new GetTicketTypesQuery(conferenceId);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    [HttpPost]
    [ProducesResponseType<CreatedIdResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateTicketType(
        Guid conferenceId,
        TicketTypeRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateTicketTypeCommand(conferenceId, request.NameVi, request.NameEn, request.Price, request.Quota);
        var response = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetTicketTypes), new { conferenceId }, response);
    }

    [HttpPut("{ticketTypeId:guid}")]
    [ProducesResponseType<TicketTypeUpdateResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateTicketType(
        Guid conferenceId,
        Guid ticketTypeId,
        TicketTypeRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTicketTypeCommand(
            conferenceId,
            ticketTypeId,
            request.NameVi,
            request.NameEn,
            request.Price,
            request.Quota);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }

    [HttpDelete("{ticketTypeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteTicketType(
        Guid conferenceId,
        Guid ticketTypeId,
        CancellationToken cancellationToken)
    {
        var command = new DeleteTicketTypeCommand(conferenceId, ticketTypeId);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }
}
