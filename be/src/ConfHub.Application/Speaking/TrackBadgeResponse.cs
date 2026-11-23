namespace ConfHub.Application.Speaking;

// ColorIndex: thứ tự tạo của track trong hội nghị (0–4) — giao diện chọn màu track theo số này.
public sealed record TrackBadgeResponse(string NameVi, string NameEn, int ColorIndex);
