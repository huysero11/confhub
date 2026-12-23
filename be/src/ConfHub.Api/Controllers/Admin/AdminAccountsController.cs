using ConfHub.Api.Authorization;
using ConfHub.Api.Controllers.Admin.Requests;
using ConfHub.Application.Accounts;
using ConfHub.Application.Accounts.ApproveAccount;
using ConfHub.Application.Accounts.CreateAccount;
using ConfHub.Application.Accounts.GetAccounts;
using ConfHub.Application.Accounts.LockAccount;
using ConfHub.Application.Accounts.RejectAccount;
using ConfHub.Application.Accounts.UnlockAccount;
using ConfHub.Application.Common;
using ConfHub.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ConfHub.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/accounts")]
[MustHavePermission(Permissions.AccountManage)]
public sealed class AdminAccountsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<AccountPageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAccounts(
        [FromQuery] string? status,
        [FromQuery] string? role,
        [FromQuery] string? q,
        [FromQuery] int? page,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetAccountsQuery(status, role, q, page ?? 1), cancellationToken);
        return Ok(response);
    }

    [HttpPost]
    [ProducesResponseType<CreatedIdResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAccount(CreateAccountCommand command, CancellationToken cancellationToken)
    {
        var response = await sender.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    // ---------- DUYỆT ----------
    [HttpPost("{userId:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ApproveAccount(Guid userId, CancellationToken cancellationToken)
    {
        await sender.Send(new ApproveAccountCommand(userId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{userId:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RejectAccount(
        Guid userId,
        RejectAccountRequest request,
        CancellationToken cancellationToken)
    {
        await sender.Send(new RejectAccountCommand(userId, request.Reason), cancellationToken);
        return NoContent();
    }

    // ---------- KHÓA, MỞ KHÓA ----------
    [HttpPost("{userId:guid}/lock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LockAccount(Guid userId, CancellationToken cancellationToken)
    {
        await sender.Send(new LockAccountCommand(userId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{userId:guid}/unlock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UnlockAccount(Guid userId, CancellationToken cancellationToken)
    {
        await sender.Send(new UnlockAccountCommand(userId), cancellationToken);
        return NoContent();
    }
}
