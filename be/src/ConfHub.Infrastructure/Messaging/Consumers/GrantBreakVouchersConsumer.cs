using ConfHub.Application.Conferences.Messages;
using ConfHub.Application.Registrations.GrantBreakVouchers;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

public sealed class GrantBreakVouchersConsumer(ISender sender) : IConsumer<BreakServiceIncludedMessage>
{
    public Task Consume(ConsumeContext<BreakServiceIncludedMessage> context)
    {
        var message = context.Message;
        var command = new GrantBreakVouchersCommand(message.ConferenceId, message.BreakSlotId);
        return sender.Send(command, context.CancellationToken);
    }
}
