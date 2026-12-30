using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Common;
using ConfHub.Application.ServiceItems;
using ConfHub.Application.ServiceItems.CreateServiceItem;
using ConfHub.Application.ServiceItems.DeleteServiceItem;
using ConfHub.Application.ServiceItems.GetServiceItems;
using ConfHub.Application.ServiceItems.GetSuppliers;
using ConfHub.Application.ServiceItems.UpdateServiceItem;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Manage;

[ApiController]
[Route("api/manage/conferences/{conferenceId:guid}")]
[MustHavePermission(Permissions.ServiceManage)]
public sealed class ManageServiceItemsController(ISender sender) : ControllerBase
{
    [HttpGet("suppliers")]
    [ProducesResponseType<List<SupplierResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSuppliers(Guid conferenceId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetSuppliersQuery(conferenceId), cancellationToken);
        return Ok(response);
    }

    [HttpGet("service-items")]
    [ProducesResponseType<List<ServiceItemResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetServiceItems(Guid conferenceId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetServiceItemsQuery(conferenceId), cancellationToken);
        return Ok(response);
    }

    [HttpPost("service-items")]
    [ProducesResponseType<CreatedIdResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateServiceItem(
        Guid conferenceId,
        CreateServiceItemRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateServiceItemCommand(
            conferenceId,
            request.Kind,
            request.NameVi,
            request.NameEn,
            request.UnitPrice,
            request.QuantityPerRoom,
            request.AvailableQuantity,
            request.SupplierId);
        var response = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetServiceItems), new { conferenceId }, response);
    }

    [HttpPut("service-items/{serviceItemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateServiceItem(
        Guid conferenceId,
        Guid serviceItemId,
        UpdateServiceItemRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateServiceItemCommand(
            conferenceId,
            serviceItemId,
            request.NameVi,
            request.NameEn,
            request.UnitPrice,
            request.QuantityPerRoom,
            request.AvailableQuantity,
            request.SupplierId);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("service-items/{serviceItemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteServiceItem(
        Guid conferenceId,
        Guid serviceItemId,
        CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteServiceItemCommand(conferenceId, serviceItemId), cancellationToken);
        return NoContent();
    }
}
