using ConfHub.Domain.Accounts;
using FluentValidation;

namespace ConfHub.Application.Accounts.GetAccounts;

public sealed class GetAccountsQueryValidator : AbstractValidator<GetAccountsQuery>
{
    private static readonly string[] _roleCodes =
        [RoleCodes.Attendee, RoleCodes.Organizer, RoleCodes.Supplier, RoleCodes.Staff, RoleCodes.Admin];

    public GetAccountsQueryValidator()
    {
        RuleFor(query => query.Status)
            .Must(status => status is null || Array.IndexOf(Enum.GetNames<UserStatus>(), status) >= 0)
            .WithErrorCode("InvalidStatus")
            .WithMessage("Status must be an account status.");

        RuleFor(query => query.Role)
            .Must(role => role is null || Array.IndexOf(_roleCodes, role) >= 0)
            .WithErrorCode("InvalidRole")
            .WithMessage("Role must be an existing role code.");

        RuleFor(query => query.Q)
            .MaximumLength(100)
            .WithErrorCode("SearchLength")
            .WithMessage("Search text must be at most 100 characters.");

        // Chặn trên để (Page - 1) * PageSize không tràn số.
        RuleFor(query => query.Page)
            .InclusiveBetween(1, 10_000)
            .WithErrorCode("PageRange")
            .WithMessage("Page must be between 1 and 10000.");
    }
}
