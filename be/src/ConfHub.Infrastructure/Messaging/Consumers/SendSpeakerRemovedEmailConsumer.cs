using ConfHub.Application.Sessions.Messages;
using ConfHub.Application.Sessions.SendSpeakerRemovedEmail;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

public sealed class SendSpeakerRemovedEmailConsumer(ISender sender) : IConsumer<SendSpeakerRemovedEmailMessage>
{
    public Task Consume(ConsumeContext<SendSpeakerRemovedEmailMessage> context)
    {
        var command = new SendSpeakerRemovedEmailCommand(context.Message.SessionId, context.Message.SpeakerId);
        return sender.Send(command, context.CancellationToken);
    }
}
