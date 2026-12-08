using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Schedules;
using ConfHub.Application.Schedules.DeleteScheduleVersion;
using ConfHub.Application.Schedules.GetScheduleVersion;
using ConfHub.Application.Schedules.GetScheduleVersions;
using ConfHub.Application.Schedules.RunSchedule;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Schedules;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Manage;

[ApiController]
[Route("api/manage/conferences/{conferenceId:guid}/schedule-versions")]
[MustHavePermission(Permissions.ScheduleManage)]
public sealed class ManageScheduleVersionsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ScheduleVersionListResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVersions(
        Guid conferenceId,
        CancellationToken cancellationToken)
    {
        var query = new GetScheduleVersionsQuery(conferenceId);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    // 202: thuật toán chạy nền (BR65); giao diện hỏi trạng thái bản qua GET chi tiết.
    [HttpPost]
    [ProducesResponseType<RunScheduleResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RunSchedule(
        Guid conferenceId,
        RunScheduleRequest request,
        CancellationToken cancellationToken)
    {
        ScheduleWeights? weights = null;
        if (request.Weights is not null)
        {
            weights = new ScheduleWeights(request.Weights.Conflict, request.Weights.Load, request.Weights.Waste);
        }

        var command = new RunScheduleCommand(conferenceId, request.Method, weights);
        var response = await sender.Send(command, cancellationToken);
        return AcceptedAtAction(nameof(GetVersion), new { conferenceId, versionId = response.Id }, response);
    }

    [HttpGet("{versionId:guid}")]
    [ProducesResponseType<ScheduleVersionDetailResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVersion(
        Guid conferenceId,
        Guid versionId,
        CancellationToken cancellationToken)
    {
        var query = new GetScheduleVersionQuery(conferenceId, versionId);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    [HttpDelete("{versionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteVersion(
        Guid conferenceId,
        Guid versionId,
        CancellationToken cancellationToken)
    {
        var command = new DeleteScheduleVersionCommand(conferenceId, versionId);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }
}
