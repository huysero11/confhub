namespace ConfHub.Domain.Schedules;

public static class ScheduleErrorCodes
{
    public const string NoRooms = "NoRooms";
    public const string ScheduleRunInProgress = "ScheduleRunInProgress";
    public const string TooManyDrafts = "TooManyDrafts";
    public const string VersionNotDeletable = "VersionNotDeletable";
    public const string InvalidBaseVersion = "InvalidBaseVersion";
    public const string ScheduleNotEditable = "ScheduleNotEditable";
    public const string SessionNotPlaced = "SessionNotPlaced";
    public const string UnplacedSessions = "UnplacedSessions";
    public const string ScheduleHasViolations = "ScheduleHasViolations";
    public const string DayNotInConference = "DayNotInConference";
    public const string RoomNotInConference = "RoomNotInConference";
    public const string PlacementOutsideDay = "PlacementOutsideDay";
}
