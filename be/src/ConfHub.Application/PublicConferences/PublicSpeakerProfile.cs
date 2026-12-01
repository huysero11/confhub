namespace ConfHub.Application.PublicConferences;

// Phần hồ sơ được hiện công khai — không có email (BR48).
public sealed record PublicSpeakerProfile(Guid Id, string FullName, string? Organization, string? Bio);
