using ConfHub.Application.Accounts.Messages;
using ConfHub.Application.Accounts.SendAccountCreatedEmail;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

public sealed class SendAccountCreatedEmailConsumer(ISender sender) : IConsumer<SendAccountCreatedEmailMessage>
{
    public Task Consume(ConsumeContext<SendAccountCreatedEmailMessage> context)
    {
        var message = context.Message;
        return sender.Send(new SendAccountCreatedEmailCommand(message.UserId), context.CancellationToken);
    }
}
