using ConfHub.Application.ServiceItems;

namespace ConfHub.Application.Registrations;

// Meals: mọi suất của hội nghị; SelectedBreakIds: khung "tự chọn" người này đã chọn (suất gồm trong vé không liệt kê lại).
public sealed record MyRegistrationResponse(
    Guid ConferenceId,
    string NameVi,
    string NameEn,
    string Venue,
    DateOnly FirstDate,
    DateOnly LastDate,
    string ConferenceStatus,
    string Status,
    MyTicketTypeResponse TicketType,
    int? WaitlistPosition,
    string DietType,
    List<string> Allergies,
    List<Guid> InterestSessionIds,
    List<MealResponse> Meals,
    List<Guid> SelectedBreakIds,
    bool CanEdit,
    bool CanEditInterests,
    DateTime RegisteredAt);
