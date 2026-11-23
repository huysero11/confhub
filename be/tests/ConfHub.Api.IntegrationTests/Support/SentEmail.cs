namespace ConfHub.Api.IntegrationTests.Support;

// Kind: "VerifyEmail", "ResetPassword", "SpeakerInvitation" hoặc "SpeakerRemoved".
// Token: token gốc trong link; với email mời / báo gỡ là tiêu đề phiên (tiếng Anh).
public sealed record SentEmail(string Kind, string Email, string Token);
