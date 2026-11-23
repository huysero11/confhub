namespace ConfHub.Application.Sessions.Messages;

// Message qua RabbitMQ chỉ mang Id (BR33): consumer đọc lại dữ liệu mới nhất trước khi gửi.
public sealed record SendSpeakerInvitationEmailMessage(Guid SessionId, Guid SpeakerId);
