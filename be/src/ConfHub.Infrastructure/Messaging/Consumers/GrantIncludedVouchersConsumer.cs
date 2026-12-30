using ConfHub.Application.Registrations.GrantIncludedVouchers;
using ConfHub.Application.Registrations.Messages;
using MassTransit;
using MediatR;

namespace ConfHub.Infrastructure.Messaging.Consumers;

// Bên nghe thứ hai của RegistrationApprovedMessage (bên kia gửi email): mỗi bên một hàng đợi riêng,
// gửi email lỗi thì voucher vẫn được cấp và ngược lại.
public sealed class GrantIncludedVouchersConsumer(ISender sender) : IConsumer<RegistrationApprovedMessage>
{
    public Task Consume(ConsumeContext<RegistrationApprovedMessage> context)
    {
        var command = new GrantIncludedVouchersCommand(context.Message.RegistrationId);
        return sender.Send(command, context.CancellationToken);
    }
}
