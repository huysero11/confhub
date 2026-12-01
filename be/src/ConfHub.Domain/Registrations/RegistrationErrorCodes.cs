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
}
