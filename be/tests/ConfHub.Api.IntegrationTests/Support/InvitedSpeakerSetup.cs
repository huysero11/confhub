namespace ConfHub.Api.IntegrationTests.Support;

public sealed record InvitedSpeakerSetup(
    TestAccount Owner,
    TestAccount Speaker,
    Guid ConferenceId,
    Guid SessionId,
    List<Guid> DayIds);
