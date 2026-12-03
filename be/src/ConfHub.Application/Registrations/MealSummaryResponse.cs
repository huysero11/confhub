namespace ConfHub.Application.Registrations;

// Đếm trên người đang giữ chỗ (Pending + Approved) để BTC ước lượng sớm; G6 tổng hợp chính thức.
public sealed record MealSummaryResponse(int Regular, int Vegetarian, int Seafood, int Peanut, int Dairy, int Gluten);
