using ConfHub.Application.Equipment.ReviewEquipmentRequest;
using ConfHub.Application.Tests.ServiceItems;
using ConfHub.Domain.Common;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.ServiceItems;

namespace ConfHub.Application.Tests.Equipment;

public class SessionEquipmentRequestTests
{
    private readonly ServiceItem _microphone = ServiceItemTestData.Create(ServiceItemKind.Rental);

    // Diễn giả sửa được tới khi BTC xử lý; BTC đổi quyết định bao nhiêu lần cũng được.
    [Fact]
    public void SpeakerEditsUntilReviewed()
    {
        var equipmentRequest = SessionEquipmentRequest.CreatePending(Guid.NewGuid(), _microphone, 2);
        equipmentRequest.ChangeQuantity(3);
        Assert.Equal(3, equipmentRequest.Quantity);

        equipmentRequest.Review(isApproved: true, quantity: 1);
        Assert.Equal(EquipmentRequestStatus.Approved, equipmentRequest.Status);
        Assert.Equal(1, equipmentRequest.Quantity);
        var exception = Assert.Throws<DomainException>(() => equipmentRequest.ChangeQuantity(5));
        Assert.Equal(ServiceErrorCodes.RequestAlreadyReviewed, exception.Code);

        equipmentRequest.Review(isApproved: false, quantity: 1);
        Assert.Equal(EquipmentRequestStatus.Rejected, equipmentRequest.Status);
    }

    [Fact]
    public void OrganizerAdditionIsApprovedAtOnce()
    {
        var equipmentRequest = SessionEquipmentRequest.CreateApproved(Guid.NewGuid(), _microphone, 2);

        Assert.Equal(EquipmentRequestStatus.Approved, equipmentRequest.Status);
    }

    [Fact]
    public void ConsumableItemCannotBeRequested()
    {
        var lunch = ServiceItemTestData.Create(ServiceItemKind.Consumable);

        var exception = Assert.Throws<DomainException>(() => SessionEquipmentRequest.CreatePending(Guid.NewGuid(), lunch, 1));

        Assert.Equal(ServiceErrorCodes.ServiceItemKindMismatch, exception.Code);
    }

    // Số lượng khi duyệt bỏ trống được (giữ số cũ), có nhập thì phải từ 1 đến 20.
    [Theory]
    [InlineData(null, true)]
    [InlineData(20, true)]
    [InlineData(0, false)]
    [InlineData(21, false)]
    public void ReviewQuantityIsOptionalButLimited(int? quantity, bool isValid)
    {
        var command = new ReviewEquipmentRequestCommand(Guid.NewGuid(), Guid.NewGuid(), true, quantity);

        Assert.Equal(isValid, new ReviewEquipmentRequestCommandValidator().Validate(command).IsValid);
    }
}
