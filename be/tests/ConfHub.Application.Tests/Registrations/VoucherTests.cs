using ConfHub.Domain.Common;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Tests.Registrations;

// T6.2: voucher suất ăn trong aggregate Registration (BR95, BR96).
public class VoucherTests
{
    private static readonly Guid _lunch = Guid.NewGuid();
    private static readonly Guid _dinner = Guid.NewGuid();
    private static readonly Guid _teaBreak = Guid.NewGuid();

    // Mỗi khung tối đa một voucher; mã không trùng nhau.
    [Fact]
    public void GrantVoucherSkipsExistingOne()
    {
        var registration = Create();

        registration.GrantVoucher(_lunch);
        registration.GrantVoucher(_lunch);
        registration.GrantVoucher(_dinner);

        Assert.Equal(2, registration.Vouchers.Count);
        Assert.Equal(2, registration.Vouchers.Select(voucher => voucher.Code).Distinct().Count());
    }

    // Đổi lựa chọn chỉ đụng khung tự chọn: voucher bữa trưa (gồm trong vé) còn nguyên, suất vẫn chọn giữ đúng mã cũ.
    [Fact]
    public void ReplacingOptionalMealsKeepsIncludedVouchers()
    {
        var registration = Create();
        registration.GrantVoucher(_lunch);
        registration.ReplaceOptionalMeals([_dinner, _teaBreak], [_dinner, _teaBreak]);
        var dinnerCode = FindCode(registration, _dinner);

        registration.ReplaceOptionalMeals([_dinner, _teaBreak], [_dinner]);

        Assert.Equal(2, registration.Vouchers.Count);
        Assert.Equal(dinnerCode, FindCode(registration, _dinner));
        Assert.NotNull(FindCode(registration, _lunch));
        Assert.Null(FindCode(registration, _teaBreak));
    }

    [Fact]
    public void RemoveVoucherOnlyAffectsItsBreak()
    {
        var registration = Create();
        registration.GrantVoucher(_lunch);
        registration.GrantVoucher(_dinner);

        registration.RemoveVoucher(_lunch);
        registration.RemoveVoucher(_teaBreak);

        Assert.Equal(_dinner, Assert.Single(registration.Vouchers).BreakSlotId);
    }

    // Từ chối đăng ký → mất voucher và không chọn suất được nữa.
    [Fact]
    public void RejectedRegistrationLosesVouchers()
    {
        var registration = Create();
        registration.ReplaceOptionalMeals([_dinner], [_dinner]);

        registration.Reject();

        Assert.Empty(registration.Vouchers);
        var exception = Assert.Throws<DomainException>(() => registration.ReplaceOptionalMeals([_dinner], [_dinner]));
        Assert.Equal(RegistrationErrorCodes.RegistrationNotEditable, exception.Code);
    }

    private static string? FindCode(Registration registration, Guid breakSlotId)
    {
        return registration.Vouchers.FirstOrDefault(voucher => voucher.BreakSlotId == breakSlotId)?.Code;
    }

    private static Registration Create()
    {
        return Registration.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DietType.Regular,
            Allergies.None,
            [],
            seatHeld: true,
            requireApproval: true);
    }
}
