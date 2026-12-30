using ConfHub.Application.ServiceItems;

namespace ConfHub.Application.PublicConferences;

// MyRegistration: chỉ có khi người xem gửi token và đã đăng ký hội nghị này.
public sealed record PublicConferenceDetailResponse(
    Guid Id,
    string NameVi,
    string NameEn,
    string? DescriptionVi,
    string? DescriptionEn,
    string Venue,
    string Status,
    DateTime RegistrationCloseAt,
    bool RequireApproval,
    List<PublicConferenceDayResponse> Days,
    List<PublicTicketTypeResponse> TicketTypes,
    List<MealResponse> Meals,
    PublicMyRegistrationResponse? MyRegistration);
