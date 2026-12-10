using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Manage.Requests;
using ConfHub.Application.Schedules;
using ConfHub.Application.Schedules.DeleteScheduleVersion;
using ConfHub.Application.Schedules.GetPlacementOptions;
using ConfHub.Application.Schedules.GetScheduleVersion;
using ConfHub.Application.Schedules.GetScheduleVersions;
using ConfHub.Application.Schedules.PlaceSession;
using ConfHub.Application.Schedules.PublishScheduleVersion;
using ConfHub.Application.Schedules.RescheduleScheduleVersion;
using ConfHub.Application.Schedules.RunSchedule;
using ConfHub.Application.Schedules.SetSessionLock;
using ConfHub.Application.Schedules.UnplaceSession;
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

    // ---------- XẾP LẠI (UC19) ----------
    // 202 như chạy mới: bộ xếp lại chạy nền, giao diện hỏi trạng thái bản mới qua GET chi tiết.
    [HttpPost("{versionId:guid}/reschedule")]
    [ProducesResponseType<RunScheduleResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Reschedule(
        Guid conferenceId,
        Guid versionId,
        RescheduleRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RescheduleScheduleVersionCommand(conferenceId, versionId, request.LockedSessionIds);
        var response = await sender.Send(command, cancellationToken);
        return AcceptedAtAction(nameof(GetVersion), new { conferenceId, versionId = response.Id }, response);
    }

    // ---------- CHỈNH TAY (UC16) ----------
    // Giao diện gọi lúc bắt đầu kéo một phiên: ô hợp lệ tô xanh, ô vi phạm tô đỏ (BR71).
    [HttpGet("{versionId:guid}/items/{sessionId:guid}/options")]
    [ProducesResponseType<PlacementOptionsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPlacementOptions(
        Guid conferenceId,
        Guid versionId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var query = new GetPlacementOptionsQuery(conferenceId, versionId, sessionId);
        var response = await sender.Send(query, cancellationToken);
        return Ok(response);
    }

    // Trả lại chi tiết bản (cùng dạng GET) để giao diện thay dữ liệu trong cache, không phải gọi GET lại.
    [HttpPut("{versionId:guid}/items/{sessionId:guid}/placement")]
    [ProducesResponseType<ScheduleVersionDetailResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PlaceSession(
        Guid conferenceId,
        Guid versionId,
        Guid sessionId,
        PlaceSessionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new PlaceSessionCommand(conferenceId, versionId, sessionId, request.DayId, request.StartTime, request.RoomId);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }

    [HttpDelete("{versionId:guid}/items/{sessionId:guid}/placement")]
    [ProducesResponseType<ScheduleVersionDetailResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UnplaceSession(
        Guid conferenceId,
        Guid versionId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var command = new UnplaceSessionCommand(conferenceId, versionId, sessionId);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }

    [HttpPut("{versionId:guid}/items/{sessionId:guid}/lock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetSessionLock(
        Guid conferenceId,
        Guid versionId,
        Guid sessionId,
        SetSessionLockRequest request,
        CancellationToken cancellationToken)
    {
        var command = new SetSessionLockCommand(conferenceId, versionId, sessionId, request.IsLocked);
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    // ---------- CÔNG BỐ (UC17) ----------
    [HttpPost("{versionId:guid}/publish")]
    [ProducesResponseType<PublishScheduleVersionResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Publish(
        Guid conferenceId,
        Guid versionId,
        CancellationToken cancellationToken)
    {
        var command = new PublishScheduleVersionCommand(conferenceId, versionId);
        var response = await sender.Send(command, cancellationToken);
        return Ok(response);
    }
}
