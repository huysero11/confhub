using ConfHub.Application.Registrations.Messages;
using ConfHub.Application.Registrations.SendRegistrationApprovedEmail;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

// Một trong các bên nghe RegistrationApprovedMessage (G6 thêm consumer tạo voucher) → tên theo việc nó làm.
public sealed class RegistrationApprovedEmailConsumer(ISender sender) : IConsumer<RegistrationApprovedMessage>
{
    public Task Consume(ConsumeContext<RegistrationApprovedMessage> context)
    {
        var command = new SendRegistrationApprovedEmailCommand(context.Message.RegistrationId);
        return sender.Send(command, context.CancellationToken);
    }
}
