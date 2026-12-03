namespace ConfHub.Application.TicketTypes;

// RegistrationCount, WaitlistCount: spec để 0, handler điền từ bảng đăng ký (đếm theo lô).
public sealed record TicketTypeResponse(
    Guid Id,
    string NameVi,
    string NameEn,
    decimal Price,
    int Quota,
    int HeldCount,
    int RegistrationCount,
    int WaitlistCount);
