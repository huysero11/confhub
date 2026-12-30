using ConfHub.Api.Controllers.Registrations.Requests;
using ConfHub.Application.Registrations.Register;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Registrations;

// Tách khỏi ConferencesController: lớp đó có [AllowAnonymous], mà AllowAnonymous thắng [Authorize] đặt ở action.
[ApiController]
[Route("api/conferences/{conferenceId:guid}/registrations")]
[Authorize]
public sealed class ConferenceRegistrationController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(
        Guid conferenceId,
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RegisterCommand(
            conferenceId,
            request.TicketTypeId,
            request.DietType,
            request.Allergies ?? [],
            request.SessionIds ?? [],
            request.OptionalBreakIds ?? []);
        var response = await sender.Send(command, cancellationToken);
        return Created($"/api/me/registrations/{conferenceId}", response);
    }
}
