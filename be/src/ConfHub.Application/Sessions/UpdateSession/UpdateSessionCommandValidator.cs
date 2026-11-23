using ConfHub.Application.Conferences;
using ConfHub.Domain.Sessions;
using FluentValidation;

namespace ConfHub.Application.Sessions.UpdateSession;

public sealed class UpdateSessionCommandValidator : AbstractValidator<UpdateSessionCommand>
{
    public UpdateSessionCommandValidator()
    {
        RuleFor(command => command.TitleVi)
            .Must(text => !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= 200)
            .WithErrorCode("TitleViLength")
            .WithMessage("TitleVi must satisfy the required length (maximum 200).");

        RuleFor(command => command.TitleEn)
            .Must(text => !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= 200)
            .WithErrorCode("TitleEnLength")
            .WithMessage("TitleEn must satisfy the required length (maximum 200).");

        RuleFor(command => command.AbstractVi)
            .TranslationOf(command => command.AbstractEn)
            .Must(text => text is null || text.Trim().Length <= 4000)
            .WithErrorCode("AbstractViLength")
            .WithMessage("AbstractVi must satisfy the required length (maximum 4000).");

        RuleFor(command => command.AbstractEn)
            .TranslationOf(command => command.AbstractVi)
            .Must(text => text is null || text.Trim().Length <= 4000)
            .WithErrorCode("AbstractEnLength")
            .WithMessage("AbstractEn must satisfy the required length (maximum 4000).");

        RuleFor(command => command.DurationMinutes)
            .InclusiveBetween(Session.MinDurationMinutes, Session.MaxDurationMinutes)
            .WithErrorCode("DurationRange")
            .WithMessage("Duration must be between 15 and 240 minutes.")
            .Must(minutes => minutes % 15 == 0)
            .WithErrorCode("DurationStep")
            .WithMessage("Duration must be a multiple of 15 minutes.");

        RuleFor(command => command.ExpectedSize)
            .Must(size => size is null || size is >= 1 and <= 10000)
            .WithErrorCode("ExpectedSizeRange")
            .WithMessage("Expected size must be between 1 and 10000.");
    }
}
