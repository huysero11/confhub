using ConfHub.Application.Accounts.Specifications;
using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.ServiceItems;
using FluentValidation;
using FluentValidation.Results;

namespace ConfHub.Application.ServiceItems;

public static class ServiceItemAccess
{
    // Mã mặt hàng nằm trên đường dẫn: của hội nghị khác trả cùng 404 như không tồn tại (BR16).
    public static ServiceItem EnsureInConference(ServiceItem? serviceItem, Guid conferenceId, Guid serviceItemId)
    {
        if (serviceItem is null || serviceItem.ConferenceId != conferenceId)
        {
            throw new NotFoundException(nameof(ServiceItem), serviceItemId);
        }

        return serviceItem;
    }

    // Mã mặt hàng nằm trong dữ liệu gửi lên (gắn suất, xin thiết bị): sai là lỗi nhập 400, không phải 404.
    public static async Task<ServiceItem> LoadChosenAsync(
        IReadRepository<ServiceItem> serviceItemRepository,
        Guid conferenceId,
        Guid serviceItemId,
        CancellationToken cancellationToken)
    {
        var serviceItem = await serviceItemRepository.GetByIdAsync(serviceItemId, cancellationToken);
        if (serviceItem is null || serviceItem.ConferenceId != conferenceId)
        {
            throw CreateValidationException(
                "ServiceItemId", ServiceErrorCodes.ServiceItemNotInConference, "The item does not belong to this conference.");
        }

        return serviceItem;
    }

    public static async Task EnsureSupplierAsync(
        IReadRepository<User> userRepository,
        Guid supplierId,
        CancellationToken cancellationToken)
    {
        var isActiveSupplier = await userRepository.AnyAsync(new ActiveSupplierByIdSpec(supplierId), cancellationToken);
        if (!isActiveSupplier)
        {
            throw CreateValidationException(
                "SupplierId", ServiceErrorCodes.SupplierNotFound, "The supplier must be an active supplier account.");
        }
    }

    private static ValidationException CreateValidationException(string propertyName, string errorCode, string message)
    {
        var failures = new List<ValidationFailure>
        {
            new(propertyName, message) { ErrorCode = errorCode }
        };
        return new ValidationException(failures);
    }
}
