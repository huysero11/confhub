using ConfHub.Application.Registrations.ApproveRegistrations;
using ConfHub.Application.Registrations.GetRegistrations;
using ConfHub.Application.Registrations.Register;
using ConfHub.Application.Registrations.RejectRegistrations;
using ConfHub.Application.Registrations.UpdateMyInterests;
using ConfHub.Application.Registrations.UpdateMyPreferences;
using FluentValidation.Results;

namespace ConfHub.Application.Tests.Registrations;

public class RegistrationValidatorTests
{
    private readonly RegisterCommandValidator _registerValidator = new();
    private readonly UpdateMyPreferencesCommandValidator _preferencesValidator = new();
    private readonly UpdateMyInterestsCommandValidator _interestsValidator = new();
    private readonly ApproveRegistrationsCommandValidator _approveValidator = new();
    private readonly RejectRegistrationsCommandValidator _rejectValidator = new();
    private readonly GetRegistrationsQueryValidator _listValidator = new();

    // ---------- ĐĂNG KÝ, CHẾ ĐỘ ĂN (BR54) ----------

    // Dữ liệu hợp lệ đi qua; danh sách dị ứng rỗng là "không dị ứng".
    [Fact]
    public void ValidRegistrationPasses()
    {
        Assert.True(_registerValidator.Validate(ValidRegister()).IsValid);
        Assert.True(_preferencesValidator.Validate(new UpdateMyPreferencesCommand(Guid.NewGuid(), "Regular", [])).IsValid);
    }

    // Tên phải khớp đúng (phân biệt hoa thường), không nhận chuỗi số.
    [Theory]
    [InlineData("vegetarian")]
    [InlineData("1")]
    [InlineData("")]
    public void DietTypeMustBeKnownName(string dietType)
    {
        AssertError(_registerValidator.Validate(ValidRegister() with { DietType = dietType }), "DietType", "InvalidDiet");
        AssertError(_preferencesValidator.Validate(new UpdateMyPreferencesCommand(Guid.NewGuid(), dietType, [])), "DietType", "InvalidDiet");
    }

    // "None" là giá trị nội bộ của cờ bit, không phải một dị ứng.
    [Theory]
    [InlineData("None")]
    [InlineData("Milk")]
    [InlineData("2")]
    public void AllergiesMustBeKnownNames(string allergy)
    {
        AssertError(_registerValidator.Validate(ValidRegister() with { Allergies = ["Peanut", allergy] }), "Allergies", "InvalidAllergy");
    }

    // Loại vé bắt buộc; tối đa 100 phiên quan tâm, danh sách rỗng được (bỏ hết sao).
    [Fact]
    public void TicketTypeAndSessionLimitsAreChecked()
    {
        AssertError(_registerValidator.Validate(ValidRegister() with { TicketTypeId = Guid.Empty }), "TicketTypeId", "NotEmptyValidator");
        var tooMany = new List<Guid>();
        for (var i = 0; i < 101; i++)
        {
            tooMany.Add(Guid.NewGuid());
        }

        AssertError(_registerValidator.Validate(ValidRegister() with { SessionIds = tooMany }), "SessionIds", "SessionIdsRange");
        AssertError(_interestsValidator.Validate(new UpdateMyInterestsCommand(Guid.NewGuid(), tooMany)), "SessionIds", "SessionIdsRange");
        Assert.True(_interestsValidator.Validate(new UpdateMyInterestsCommand(Guid.NewGuid(), [])).IsValid);
    }

    // ---------- BTC: DUYỆT / TỪ CHỐI / DANH SÁCH (BR57) ----------

    // Mỗi lần duyệt / từ chối 1–100 dòng.
    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void BatchMustHaveOneToHundredIds(int count)
    {
        var registrationIds = new List<Guid>();
        for (var i = 0; i < count; i++)
        {
            registrationIds.Add(Guid.NewGuid());
        }

        AssertError(_approveValidator.Validate(new ApproveRegistrationsCommand(Guid.NewGuid(), registrationIds)), "RegistrationIds", "RegistrationIdsRange");
        AssertError(_rejectValidator.Validate(new RejectRegistrationsCommand(Guid.NewGuid(), registrationIds)), "RegistrationIds", "RegistrationIdsRange");
    }

    // Lọc theo một trạng thái, "All", hoặc không gửi (= Pending).
    [Theory]
    [InlineData(null)]
    [InlineData("All")]
    [InlineData("Waitlisted")]
    public void KnownStatusFilterPasses(string? status)
    {
        Assert.True(_listValidator.Validate(new GetRegistrationsQuery(Guid.NewGuid(), status, null, null, 1)).IsValid);
    }

    // Tên trạng thái phân biệt hoa thường; ô tìm ≤ 100 ký tự; trang từ 1.
    [Fact]
    public void ListFiltersAreChecked()
    {
        AssertError(_listValidator.Validate(new GetRegistrationsQuery(Guid.NewGuid(), "pending", null, null, 1)), "Status", "InvalidStatus");
        AssertError(_listValidator.Validate(new GetRegistrationsQuery(Guid.NewGuid(), null, null, new string('a', 101), 1)), "Q", "SearchLength");
        AssertError(_listValidator.Validate(new GetRegistrationsQuery(Guid.NewGuid(), null, null, null, 0)), "Page", "PageRange");
    }

    // ---------- HELPER ----------
    private static void AssertError(ValidationResult result, string propertyName, string errorCode)
    {
        Assert.Contains(result.Errors, error => error.PropertyName == propertyName && error.ErrorCode == errorCode);
    }

    private static RegisterCommand ValidRegister()
    {
        return new RegisterCommand(Guid.NewGuid(), Guid.NewGuid(), "Vegetarian", ["Seafood", "Gluten"], [Guid.NewGuid()], []);
    }
}
