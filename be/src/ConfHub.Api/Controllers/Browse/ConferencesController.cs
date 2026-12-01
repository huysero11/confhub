using ConfHub.Application.PublicConferences;
using ConfHub.Application.PublicConferences.GetProgram;
using ConfHub.Application.PublicConferences.GetPublicConference;
using ConfHub.Application.PublicConferences.GetPublicConferences;
using ConfHub.Application.PublicConferences.GetPublicSession;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Browse;

// Trang công khai: khách chưa đăng nhập cũng xem được (UC10, UC11). FallbackPolicy bắt đăng nhập mọi endpoint
// nên phải ghi rõ AllowAnonymous. Handler chỉ trả dữ liệu công khai (không email, không dữ liệu nội bộ — BR48).
[ApiController]
[Route("api/conferences")]
[AllowAnonymous]
public sealed class ConferencesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PublicConferencePageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConferences(
        [FromQuery] string? q,
        [FromQuery] string? filter,
        [FromQuery] int? page,
        CancellationToken cancellationToken)
    {
        var query = new GetPublicConferencesQuery(q, filter, page ?? 1);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    [HttpGet("{conferenceId:guid}")]
    [ProducesResponseType<PublicConferenceDetailResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConference(
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetPublicConferenceQuery(conferenceId), cancellationToken);
        return Ok(response);
    }

    [HttpGet("{conferenceId:guid}/program")]
    [ProducesResponseType<ProgramResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProgram(
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetProgramQuery(conferenceId), cancellationToken);
        return Ok(response);
    }

    [HttpGet("{conferenceId:guid}/sessions/{sessionId:guid}")]
    [ProducesResponseType<PublicSessionResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSession(
        Guid conferenceId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetPublicSessionQuery(conferenceId, sessionId), cancellationToken);
        return Ok(response);
    }
}
