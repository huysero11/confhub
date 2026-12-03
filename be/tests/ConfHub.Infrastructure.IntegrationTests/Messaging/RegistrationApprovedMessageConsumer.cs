using ConfHub.Application.Registrations.Messages;
using MassTransit;

namespace ConfHub.Infrastructure.IntegrationTests.Messaging;

// Consumer rỗng chỉ để test harness ghi nhận message duyệt đăng ký đã tới (như SpeakerInvitationMessageConsumer).
public sealed class RegistrationApprovedMessageConsumer : IConsumer<RegistrationApprovedMessage>
{
    public Task Consume(ConsumeContext<RegistrationApprovedMessage> context) => Task.CompletedTask;
}
