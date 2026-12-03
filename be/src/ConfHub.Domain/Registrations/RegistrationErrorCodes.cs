namespace ConfHub.Domain.Registrations;

public static class RegistrationErrorCodes
{
    public const string TicketTypeNameTaken = "TicketTypeNameTaken";
    public const string TooManyTicketTypes = "TooManyTicketTypes";
    public const string QuotaBelowHeld = "QuotaBelowHeld";
    public const string NoTicketTypes = "NoTicketTypes";
    public const string NoSessions = "NoSessions";
    public const string InvalidConferenceStatus = "InvalidConferenceStatus";
    public const string RegistrationCloseLocked = "RegistrationCloseLocked";
    public const string RegistrationNotOpen = "RegistrationNotOpen";
    public const string AlreadyRegistered = "AlreadyRegistered";
    public const string CannotRegisterOwnConference = "CannotRegisterOwnConference";
    public const string RegistrationNotEditable = "RegistrationNotEditable";
    public const string TicketTypeInUse = "TicketTypeInUse";
    public const string ConcurrencyConflict = "ConcurrencyConflict";
    public const string TicketTypeNotInConference = "TicketTypeNotInConference";
    public const string SessionNotInConference = "SessionNotInConference";
}
