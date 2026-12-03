using ConfHub.Application.Registrations.Messages;
using ConfHub.Application.Registrations.SendRegistrationRejectedEmail;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

public sealed class SendRegistrationRejectedEmailConsumer(ISender sender) : IConsumer<SendRegistrationRejectedEmailMessage>
{
    public Task Consume(ConsumeContext<SendRegistrationRejectedEmailMessage> context)
    {
        var command = new SendRegistrationRejectedEmailCommand(context.Message.RegistrationId);
        return sender.Send(command, context.CancellationToken);
    }
}
