using ConfHub.Application.Sessions.Messages;
using ConfHub.Application.Sessions.SendSpeakerInvitationEmail;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

public sealed class SendSpeakerInvitationEmailConsumer(ISender sender) : IConsumer<SendSpeakerInvitationEmailMessage>
{
    public Task Consume(ConsumeContext<SendSpeakerInvitationEmailMessage> context)
    {
        var command = new SendSpeakerInvitationEmailCommand(context.Message.SessionId, context.Message.SpeakerId);
        return sender.Send(command, context.CancellationToken);
    }
}
