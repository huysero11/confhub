using ConfHub.Api.Controllers.Registrations.Requests;
using ConfHub.Application.Registrations;
using ConfHub.Application.Registrations.GetMyAgenda;
using ConfHub.Application.Registrations.GetMyRegistration;
using ConfHub.Application.Registrations.GetMyRegistrations;
using ConfHub.Application.Registrations.UpdateMyInterests;
using ConfHub.Application.Registrations.UpdateMyMeals;
using ConfHub.Application.Registrations.UpdateMyPreferences;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Registrations;

// Người tham dự không phải vai trò riêng: ai đăng nhập cũng dùng được, handler chỉ đọc đăng ký của chính người gọi.
[ApiController]
[Route("api/me/registrations")]
[Authorize]
public sealed class MeRegistrationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<MyRegistrationListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyRegistrations(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetMyRegistrationsQuery(), cancellationToken);
        return Ok(response);
    }

    [HttpGet("{conferenceId:guid}")]
    [ProducesResponseType<MyRegistrationResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyRegistration(Guid conferenceId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetMyRegistrationQuery(conferenceId), cancellationToken);
        return Ok(response);
    }

    [HttpGet("{conferenceId:guid}/agenda")]
    [ProducesResponseType<MyAgendaResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyAgenda(Guid conferenceId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetMyAgendaQuery(conferenceId), cancellationToken);
        return Ok(response);
    }

    [HttpPut("{conferenceId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateMyPreferences(
        Guid conferenceId,
        PreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateMyPreferencesCommand(conferenceId, request.DietType, request.Allergies ?? []);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpPut("{conferenceId:guid}/meals")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateMyMeals(
        Guid conferenceId,
        MealsRequest request,
        CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateMyMealsCommand(conferenceId, request.BreakIds), cancellationToken);
        return NoContent();
    }

    [HttpPut("{conferenceId:guid}/interests")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateMyInterests(
        Guid conferenceId,
        InterestsRequest request,
        CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateMyInterestsCommand(conferenceId, request.SessionIds), cancellationToken);
        return NoContent();
    }
}
