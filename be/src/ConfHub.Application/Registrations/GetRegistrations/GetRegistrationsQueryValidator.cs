using ConfHub.Domain.Registrations;
using FluentValidation;

namespace ConfHub.Application.Registrations.GetRegistrations;

public sealed class GetRegistrationsQueryValidator : AbstractValidator<GetRegistrationsQuery>
{
    public const string AllStatuses = "All";

    public GetRegistrationsQueryValidator()
    {
        RuleFor(query => query.Status)
            .Must(status => status is null
                || status == AllStatuses
                || Array.IndexOf(Enum.GetNames<RegistrationStatus>(), status) >= 0)
            .WithErrorCode("InvalidStatus")
            .WithMessage("Status must be a registration status or All.");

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
