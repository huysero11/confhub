using ConfHub.Application.Accounts.Messages;
using ConfHub.Application.Accounts.SendAccountReviewResultEmail;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

public sealed class SendAccountReviewResultEmailConsumer(ISender sender) : IConsumer<SendAccountReviewResultEmailMessage>
{
    public Task Consume(ConsumeContext<SendAccountReviewResultEmailMessage> context)
    {
        var message = context.Message;
        return sender.Send(new SendAccountReviewResultEmailCommand(message.UserId, message.IsApproved, message.Reason), context.CancellationToken);
    }
}
