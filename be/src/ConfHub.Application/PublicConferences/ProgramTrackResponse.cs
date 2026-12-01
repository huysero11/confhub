namespace ConfHub.Application.PublicConferences;

// ColorIndex: thứ tự tạo của track trong hội nghị (0–4), như TrackBadgeResponse của G3.
public sealed record ProgramTrackResponse(Guid Id, string NameVi, string NameEn, int ColorIndex);
