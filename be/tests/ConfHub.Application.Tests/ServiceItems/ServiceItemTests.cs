using ConfHub.Application.ServiceItems.CreateServiceItem;
using ConfHub.Domain.Common;
using ConfHub.Domain.ServiceItems;

namespace ConfHub.Application.Tests.ServiceItems;

public class ServiceItemTests
{
    // Hàng tiêu hao bỏ hai số của hàng cho thuê; hàng cho thuê không nhập thì coi như 0.
    [Fact]
    public void RentalNumbersOnlyApplyToRentalItems()
    {
        var consumable = ServiceItemTestData.Create(ServiceItemKind.Consumable, 2, 5);
        var rental = ServiceItemTestData.Create(ServiceItemKind.Rental, 2, 5);
        var rentalWithoutNumbers = ServiceItemTestData.Create(ServiceItemKind.Rental);

        Assert.Equal("Micro", consumable.NameVi);
        Assert.Null(consumable.QuantityPerRoom);
        Assert.Null(consumable.AvailableQuantity);
        Assert.Equal(2, rental.QuantityPerRoom);
        Assert.Equal(5, rental.AvailableQuantity);
        Assert.Equal(0, rentalWithoutNumbers.QuantityPerRoom);
        Assert.Equal(0, rentalWithoutNumbers.AvailableQuantity);
    }

    [Fact]
    public void EnsureKindRejectsOtherKind()
    {
        var rental = ServiceItemTestData.Create(ServiceItemKind.Rental);

        rental.EnsureKind(ServiceItemKind.Rental);
        var exception = Assert.Throws<DomainException>(() => rental.EnsureKind(ServiceItemKind.Consumable));
        Assert.Equal(ServiceErrorCodes.ServiceItemKindMismatch, exception.Code);
    }

    [Theory]
    [InlineData("Food", "Micro", 0, null, "InvalidKind")]
    [InlineData("Rental", " ", 0, null, "NameViLength")]
    [InlineData("Rental", "Micro", -1, null, "PriceRange")]
    [InlineData("Rental", "Micro", 0, 51, "QuantityPerRoomRange")]
    public void CreateInputIsChecked(string kind, string nameVi, int unitPrice, int? quantityPerRoom, string errorCode)
    {
        var command = new CreateServiceItemCommand(
            Guid.NewGuid(), kind, nameVi, "Microphone", unitPrice, quantityPerRoom, null, Guid.NewGuid());

        var validationResult = new CreateServiceItemCommandValidator().Validate(command);

        Assert.Contains(validationResult.Errors, failure => failure.ErrorCode == errorCode);
    }
}
