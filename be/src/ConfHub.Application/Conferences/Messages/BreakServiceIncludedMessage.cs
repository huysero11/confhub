namespace ConfHub.Application.Conferences.Messages;

public sealed record BreakServiceIncludedMessage(Guid ConferenceId, Guid BreakSlotId);
