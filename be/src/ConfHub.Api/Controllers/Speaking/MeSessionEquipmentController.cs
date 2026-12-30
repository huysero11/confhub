using ConfHub.Api.Controllers.Speaking.Requests;
using ConfHub.Application.Common;
using ConfHub.Application.Equipment;
using ConfHub.Application.Equipment.GetSessionEquipment;
using ConfHub.Application.Equipment.RequestEquipment;
using ConfHub.Application.Equipment.UpdateEquipmentRequest;
using ConfHub.Application.Equipment.WithdrawEquipmentRequest;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Speaking;

// Thiết bị của phiên mình trình bày: ai đăng nhập cũng gọi được, handler chỉ nhận diễn giả đã nhận lời.
[ApiController]
[Route("api/me/speaking/sessions/{sessionId:guid}/equipment")]
[Authorize]
public sealed class MeSessionEquipmentController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<SessionEquipmentResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessionEquipment(Guid sessionId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetSessionEquipmentQuery(sessionId), cancellationToken);
        return Ok(response);
    }

    [HttpPost]
    [ProducesResponseType<CreatedIdResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> RequestEquipment(
        Guid sessionId,
        EquipmentRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RequestEquipmentCommand(sessionId, request.ServiceItemId, request.Quantity);
        var response = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetSessionEquipment), new { sessionId }, response);
    }

    [HttpPut("{equipmentRequestId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateEquipmentRequest(
        Guid sessionId,
        Guid equipmentRequestId,
        EquipmentQuantityRequest request,
        CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateEquipmentRequestCommand(sessionId, equipmentRequestId, request.Quantity), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{equipmentRequestId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> WithdrawEquipmentRequest(
        Guid sessionId,
        Guid equipmentRequestId,
        CancellationToken cancellationToken)
    {
        await sender.Send(new WithdrawEquipmentRequestCommand(sessionId, equipmentRequestId), cancellationToken);
        return NoContent();
    }
}
