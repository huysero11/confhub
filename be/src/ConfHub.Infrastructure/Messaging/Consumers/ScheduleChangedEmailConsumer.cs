using ConfHub.Application.Schedules.GetScheduleEmailRecipients;
using ConfHub.Application.Schedules.Messages;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

// Một trong các bên nghe ScheduleChangedMessage (G6 thêm consumer tính lại đơn hàng) → tên theo việc nó làm.
// Không gửi mail trực tiếp: phát một message mỗi người nhận (qua outbox của consumer) để một email lỗi chỉ thử lại
// email đó.
public sealed class ScheduleChangedEmailConsumer(ISender sender) : IConsumer<ScheduleChangedMessage>
{
    public async Task Consume(ConsumeContext<ScheduleChangedMessage> context)
    {
        var message = context.Message;
        var query = new GetScheduleEmailRecipientsQuery(message.VersionId, message.PreviousVersionId);
        var recipientUserIds = await sender.Send(query, context.CancellationToken);

        foreach (var userId in recipientUserIds)
        {
            var emailMessage = new SendScheduleEmailMessage(message.VersionId, message.PreviousVersionId, userId);
            await context.Publish(emailMessage, context.CancellationToken);
        }
    }
}
