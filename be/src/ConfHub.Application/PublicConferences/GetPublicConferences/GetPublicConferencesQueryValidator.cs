using FluentValidation;

namespace ConfHub.Application.PublicConferences.GetPublicConferences;

public sealed class GetPublicConferencesQueryValidator : AbstractValidator<GetPublicConferencesQuery>
{
    public GetPublicConferencesQueryValidator()
    {
        RuleFor(query => query.Q)
            .MaximumLength(100)
            .WithErrorCode("SearchLength")
            .WithMessage("Search text must be at most 100 characters.");

        RuleFor(query => query.Filter)
            .Must(filter => filter is null
                || filter == PublicConferenceFilters.Upcoming
                || filter == PublicConferenceFilters.Open
                || filter == PublicConferenceFilters.Past)
            .WithErrorCode("InvalidFilter")
            .WithMessage("Filter must be upcoming, open or past.");

        // Chặn trên để (Page - 1) * PageSize không tràn số.
        RuleFor(query => query.Page)
            .InclusiveBetween(1, 10_000)
            .WithErrorCode("PageRange")
            .WithMessage("Page must be between 1 and 10000.");
    }
}
