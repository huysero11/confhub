using ConfHub.Application.Accounts.CreateAccount;
using ConfHub.Application.Accounts.GetAccounts;
using ConfHub.Application.Accounts.RejectAccount;
using FluentValidation.Results;

namespace ConfHub.Application.Tests.Accounts;

public class AccountManagementValidatorTests
{
    private readonly GetAccountsQueryValidator _listValidator = new();
    private readonly CreateAccountCommandValidator _createValidator = new();
    private readonly RejectAccountCommandValidator _rejectValidator = new();

    [Fact]
    public void ValidInputPasses()
    {
        Assert.True(_listValidator.Validate(new GetAccountsQuery(null, null, null, 1)).IsValid);
        Assert.True(_listValidator.Validate(new GetAccountsQuery("PendingApproval", "Supplier", "sen", 2)).IsValid);
        Assert.True(_createValidator.Validate(new CreateAccountCommand("Đỗ Nam", "nam@confhub.local", "Staff")).IsValid);
        Assert.True(_rejectValidator.Validate(new RejectAccountCommand(Guid.NewGuid(), "Thiếu thông tin")).IsValid);
    }

    [Fact]
    public void ListFiltersMustBeKnown()
    {
        AssertError(_listValidator.Validate(new GetAccountsQuery("Pending", null, null, 1)), "InvalidStatus");
        AssertError(_listValidator.Validate(new GetAccountsQuery(null, "Speaker", null, 1)), "InvalidRole");
        AssertError(_listValidator.Validate(new GetAccountsQuery(null, null, new string('a', 101), 1)), "SearchLength");
        AssertError(_listValidator.Validate(new GetAccountsQuery(null, null, null, 0)), "PageRange");
    }

    [Theory]
    [InlineData("Attendee")]
    [InlineData("Organizer")]
    [InlineData("Supplier")]
    [InlineData("staff")]
    [InlineData("")]
    public void OnlyStaffAndAdminCanBeCreated(string role)
    {
        AssertError(_createValidator.Validate(new CreateAccountCommand("Đỗ Nam", "nam@confhub.local", role)), "RoleNotAllowed");
    }

    [Fact]
    public void CreateChecksNameAndEmail()
    {
        AssertError(_createValidator.Validate(new CreateAccountCommand(" N ", "nam@confhub.local", "Staff")), "FullNameLength");
        AssertError(_createValidator.Validate(new CreateAccountCommand("Đỗ Nam", "nam", "Staff")), "EmailValidator");
    }

    [Fact]
    public void RejectNeedsReason()
    {
        AssertError(_rejectValidator.Validate(new RejectAccountCommand(Guid.NewGuid(), "   ")), "ReasonLength");
        AssertError(_rejectValidator.Validate(new RejectAccountCommand(Guid.NewGuid(), null!)), "ReasonLength");
        AssertError(_rejectValidator.Validate(new RejectAccountCommand(Guid.NewGuid(), new string('a', 501))), "ReasonLength");
    }

    private static void AssertError(ValidationResult validationResult, string errorCode)
    {
        Assert.Contains(validationResult.Errors, failure => failure.ErrorCode == errorCode);
    }
}
