using ConfHub.Domain.Accounts;
using ConfHub.Domain.Accounts.Events;
using ConfHub.Domain.Common;

namespace ConfHub.Application.Tests.Accounts;

// T6.1: quản trị viên duyệt, từ chối, khóa, mở khóa, tạo tài khoản (BR86–BR88).
public class UserReviewTests
{
    // Duyệt → Active + sự kiện gửi email; duyệt lần hai bị chặn.
    [Fact]
    public void ApproveActivatesPendingAccountOnce()
    {
        var user = CreatePendingUser();

        user.Approve();

        Assert.Equal(UserStatus.Active, user.Status);
        var approved = Assert.IsType<AccountApproved>(Assert.Single(user.DomainEvents));
        Assert.Equal(user.Id, approved.UserId);
        AssertInvalidStatus(user.Approve);
    }

    // Từ chối → Locked, lý do (đã cắt khoảng trắng) đi theo sự kiện.
    [Fact]
    public void RejectLocksPendingAccountAndCarriesReason()
    {
        var user = CreatePendingUser();

        user.Reject("  Thiếu thông tin đơn vị ");

        Assert.Equal(UserStatus.Locked, user.Status);
        var rejected = Assert.IsType<AccountRejected>(Assert.Single(user.DomainEvents));
        Assert.Equal("Thiếu thông tin đơn vị", rejected.Reason);
        AssertInvalidStatus(() => user.Reject("lần hai"));
    }

    // Chưa xác thực email thì chưa duyệt / khóa được; tài khoản đang hoạt động không duyệt lại.
    [Fact]
    public void ReviewActionsNeedMatchingStatus()
    {
        var unverified = User.Register("a@b.com", "hash", "Lan", TestRoles.Create(RoleCodes.Organizer), "Org");
        AssertInvalidStatus(unverified.Approve);
        AssertInvalidStatus(unverified.Lock);
        AssertInvalidStatus(unverified.Unlock);

        var active = User.CreateActive("c@d.com", "hash", "Minh", TestRoles.Create(RoleCodes.Attendee), null);
        AssertInvalidStatus(active.Approve);
        AssertInvalidStatus(active.Unlock);
    }

    // Khóa rồi mở lại; không gửi email nên không có sự kiện.
    [Fact]
    public void LockAndUnlockRaiseNoEvent()
    {
        var user = User.CreateActive("c@d.com", "hash", "Minh", TestRoles.Create(RoleCodes.Attendee), null);

        user.Lock();
        Assert.Equal(UserStatus.Locked, user.Status);
        AssertInvalidStatus(user.Lock);

        user.Unlock();
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Empty(user.DomainEvents);
    }

    // Tài khoản từng bị từ chối mở lại được (BR87).
    [Fact]
    public void RejectedAccountCanBeUnlocked()
    {
        var user = CreatePendingUser();
        user.Reject("Thiếu thông tin");

        user.Unlock();

        Assert.Equal(UserStatus.Active, user.Status);
    }

    [Theory]
    [InlineData(RoleCodes.Staff)]
    [InlineData(RoleCodes.Admin)]
    public void AdministratorCreatesActiveAccountWithEvent(string roleCode)
    {
        var user = User.CreateByAdministrator(" Nam@ConfHub.Local ", "hash", " Đỗ Nam ", TestRoles.Create(roleCode));

        Assert.Equal("nam@confhub.local", user.Email);
        Assert.Equal("Đỗ Nam", user.FullName);
        Assert.Equal(UserStatus.Active, user.Status);
        var created = Assert.IsType<AccountCreatedByAdministrator>(Assert.Single(user.DomainEvents));
        Assert.Same(user, created.User);
    }

    // Vai trò tự đăng ký được thì không tạo hộ.
    [Fact]
    public void AdministratorCannotCreateSelfRegisterRoles()
    {
        var exception = Assert.Throws<DomainException>(
            () => User.CreateByAdministrator("a@b.com", "hash", "Lan", TestRoles.Create(RoleCodes.Organizer)));

        Assert.Equal(AccountErrorCodes.RoleNotAllowed, exception.Code);
    }

    private static User CreatePendingUser()
    {
        var user = User.Register("a@b.com", "hash", "Lan", TestRoles.Create(RoleCodes.Organizer), "Org");
        user.VerifyEmail();
        user.ClearDomainEvents();
        return user;
    }

    private static void AssertInvalidStatus(Action action)
    {
        var exception = Assert.Throws<DomainException>(action);
        Assert.Equal(AccountErrorCodes.InvalidAccountStatus, exception.Code);
    }
}
