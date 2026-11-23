using ConfHub.Application.Sessions.Messages;
using MassTransit;

namespace ConfHub.Infrastructure.IntegrationTests.Messaging;

// Consumer rỗng chỉ để test harness ghi nhận message mời diễn giả đã tới (như VerificationMessageConsumer).
public sealed class SpeakerInvitationMessageConsumer : IConsumer<SendSpeakerInvitationEmailMessage>
{
    public Task Consume(ConsumeContext<SendSpeakerInvitationEmailMessage> context) => Task.CompletedTask;
}
