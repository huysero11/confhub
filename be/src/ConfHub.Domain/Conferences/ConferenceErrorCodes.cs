namespace ConfHub.Domain.Conferences;

public static class ConferenceErrorCodes
{
    public const string InvalidTimeRange = "InvalidTimeRange";
    public const string DayDateTaken = "DayDateTaken";
    public const string TooManyDays = "TooManyDays";
    public const string DayInPast = "DayInPast";
    public const string LastDayRequired = "LastDayRequired";
    public const string RegistrationCloseAfterStart = "RegistrationCloseAfterStart";
    public const string RegistrationCloseInPast = "RegistrationCloseInPast";
    public const string ConferenceNotDraft = "ConferenceNotDraft";
    public const string ConferenceFinished = "ConferenceFinished";
    public const string BreakOutsideDay = "BreakOutsideDay";
    public const string BreakOverlap = "BreakOverlap";
    public const string TooManyTracks = "TooManyTracks";
    public const string RoomNameTaken = "RoomNameTaken";
    public const string TrackNameTaken = "TrackNameTaken";
    public const string TrackInUse = "TrackInUse";
    public const string TrackNotInConference = "TrackNotInConference";
    public const string SpeakerAccountNotFound = "SpeakerAccountNotFound";
    public const string SpeakerAlreadyInvited = "SpeakerAlreadyInvited";
    public const string TooManySpeakers = "TooManySpeakers";
    public const string InvalidInvitationStatus = "InvalidInvitationStatus";
    public const string AvailabilityOverlap = "AvailabilityOverlap";
    public const string NoAvailability = "NoAvailability";
    public const string DaysMismatch = "DaysMismatch";
    public const string RangeOutsideDay = "RangeOutsideDay";
}
