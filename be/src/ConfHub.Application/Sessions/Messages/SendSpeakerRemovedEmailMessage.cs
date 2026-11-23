namespace ConfHub.Application.Sessions.Messages;

// Như email mời: chỉ mang Id, consumer đọc lại dữ liệu mới nhất trước khi gửi.
public sealed record SendSpeakerRemovedEmailMessage(Guid SessionId, Guid SpeakerId);
