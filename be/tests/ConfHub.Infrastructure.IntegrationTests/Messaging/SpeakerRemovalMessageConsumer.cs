using ConfHub.Application.Sessions.Messages;
using MassTransit;

namespace ConfHub.Infrastructure.IntegrationTests.Messaging;

// Consumer rỗng chỉ để test harness ghi nhận message báo gỡ diễn giả đã tới.
public sealed class SpeakerRemovalMessageConsumer : IConsumer<SendSpeakerRemovedEmailMessage>
{
    public Task Consume(ConsumeContext<SendSpeakerRemovedEmailMessage> context) => Task.CompletedTask;
}
