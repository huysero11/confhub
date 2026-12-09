using ConfHub.Application.Schedules.Messages;
using ConfHub.Application.Schedules.SendScheduleEmail;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

public sealed class SendScheduleEmailConsumer(ISender sender) : IConsumer<SendScheduleEmailMessage>
{
    public Task Consume(ConsumeContext<SendScheduleEmailMessage> context)
    {
        var message = context.Message;
        var command = new SendScheduleEmailCommand(message.VersionId, message.PreviousVersionId, message.UserId);
        return sender.Send(command, context.CancellationToken);
    }
}
