using ConfHub.Domain.Common;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.Registrations.Events;

namespace ConfHub.Application.Tests.Registrations;

public class RegistrationTests
{
    private static readonly Guid _sessionA = Guid.NewGuid();
    private static readonly Guid _sessionB = Guid.NewGuid();

    // ---------- TẠO (BR50, BR51, BR58) ----------

    // Không giữ được chỗ → chờ; không mã vé, không sự kiện.
    [Fact]
    public void CreateWithoutSeatIsWaitlisted()
    {
        var registration = Create(seatHeld: false, requireApproval: false);

        Assert.Equal(RegistrationStatus.Waitlisted, registration.Status);
        Assert.False(registration.HoldsSeat);
        Assert.Null(registration.TicketCode);
        Assert.Empty(registration.DomainEvents);
    }

    // Giữ được chỗ + hội nghị cần duyệt → chờ duyệt, vẫn giữ chỗ, chưa có mã vé.
    [Fact]
    public void CreateWithSeatAndApprovalIsPending()
    {
        var registration = Create(seatHeld: true, requireApproval: true);

        Assert.Equal(RegistrationStatus.Pending, registration.Status);
        Assert.True(registration.HoldsSeat);
        Assert.Null(registration.TicketCode);
        Assert.Empty(registration.DomainEvents);
    }

    // Giữ được chỗ + không cần duyệt → duyệt ngay: có mã vé 20 ký tự hex và sự kiện RegistrationApproved.
    [Fact]
    public void CreateWithSeatWithoutApprovalIsApproved()
    {
        var registration = Create(seatHeld: true, requireApproval: false);

        Assert.Equal(RegistrationStatus.Approved, registration.Status);
        Assert.NotNull(registration.TicketCode);
        Assert.Equal(20, registration.TicketCode.Length);
        var approved = Assert.IsType<RegistrationApproved>(Assert.Single(registration.DomainEvents));
        Assert.Equal(registration.Id, approved.RegistrationId);
    }

    // Phiên quan tâm bỏ trùng và gắn đúng Id đăng ký (Id sinh sẵn trong Domain).
    [Fact]
    public void CreateKeepsDistinctInterests()
    {
        var registration = Create(seatHeld: true, requireApproval: true, [_sessionA, _sessionB, _sessionA]);

        Assert.NotEqual(Guid.Empty, registration.Id);
        Assert.Equal(2, registration.SessionInterests.Count);
        foreach (var sessionInterest in registration.SessionInterests)
        {
            Assert.Equal(registration.Id, sessionInterest.RegistrationId);
        }
    }

    // ---------- DUYỆT / TỪ CHỐI / ĐÔN (BR57) ----------

    // Chỉ Pending được duyệt; duyệt sinh mã vé mỗi lần khác nhau.
    [Fact]
    public void ApproveOnlyFromPending()
    {
        var first = Create(seatHeld: true, requireApproval: true);
        var second = Create(seatHeld: true, requireApproval: true);

        first.Approve();
        second.Approve();

        Assert.Equal(RegistrationStatus.Approved, first.Status);
        Assert.NotEqual(first.TicketCode, second.TicketCode);
        Assert.Throws<InvalidOperationException>(first.Approve);
        Assert.Throws<InvalidOperationException>(Create(seatHeld: false, requireApproval: true).Approve);
    }

    // Từ chối Pending → báo nhả chỗ; từ chối Waitlisted → không nhả; cả hai xóa dấu quan tâm và có sự kiện.
    [Fact]
    public void RejectReportsReleasedSeatAndClearsInterests()
    {
        var pending = Create(seatHeld: true, requireApproval: true, [_sessionA]);
        var waitlisted = Create(seatHeld: false, requireApproval: true, [_sessionA]);

        Assert.True(pending.Reject());
        Assert.False(waitlisted.Reject());

        Assert.Equal(RegistrationStatus.Rejected, pending.Status);
        Assert.Empty(pending.SessionInterests);
        Assert.Empty(waitlisted.SessionInterests);
        Assert.IsType<RegistrationRejected>(Assert.Single(pending.DomainEvents));
    }

    // Approved / Rejected không từ chối được nữa.
    [Fact]
    public void RejectFromOtherStatusesThrows()
    {
        var approved = Create(seatHeld: true, requireApproval: false);
        var rejected = Create(seatHeld: true, requireApproval: true);
        rejected.Reject();

        Assert.Throws<InvalidOperationException>(() => approved.Reject());
        Assert.Throws<InvalidOperationException>(() => rejected.Reject());
    }

    // Người chờ được đôn theo cài đặt duyệt của hội nghị lúc đôn; người không chờ thì không đôn được.
    [Fact]
    public void PromoteFromWaitlistFollowsApprovalSetting()
    {
        var needsApproval = Create(seatHeld: false, requireApproval: false);
        var autoApproved = Create(seatHeld: false, requireApproval: true);

        needsApproval.PromoteFromWaitlist(requireApproval: true);
        autoApproved.PromoteFromWaitlist(requireApproval: false);

        Assert.Equal(RegistrationStatus.Pending, needsApproval.Status);
        Assert.Equal(RegistrationStatus.Approved, autoApproved.Status);
        Assert.NotNull(autoApproved.TicketCode);
        Assert.Throws<InvalidOperationException>(() => needsApproval.PromoteFromWaitlist(requireApproval: true));
    }

    // ---------- NGƯỜI THAM DỰ SỬA (UC12, UC13) ----------

    // Sửa chế độ ăn và thay bộ phiên quan tâm (giữ phiên còn chọn, bỏ phiên không chọn).
    [Fact]
    public void PreferencesAndInterestsCanBeChanged()
    {
        var registration = Create(seatHeld: false, requireApproval: true, [_sessionA]);
        var keptInterest = Assert.Single(registration.SessionInterests);

        registration.UpdatePreferences(DietType.Vegetarian, Allergies.Peanut | Allergies.Dairy);
        registration.ReplaceInterests([_sessionA, _sessionB]);
        Assert.Contains(keptInterest, registration.SessionInterests);
        registration.ReplaceInterests([_sessionB]);

        Assert.Equal(DietType.Vegetarian, registration.DietType);
        Assert.Equal(Allergies.Peanut | Allergies.Dairy, registration.Allergies);
        Assert.Equal(_sessionB, Assert.Single(registration.SessionInterests).SessionId);
    }

    // Đăng ký đã bị từ chối không sửa được nữa.
    [Fact]
    public void RejectedRegistrationIsNotEditable()
    {
        var registration = Create(seatHeld: true, requireApproval: true);
        registration.Reject();

        var preferencesError = Assert.Throws<DomainException>(() => registration.UpdatePreferences(DietType.Regular, Allergies.None));
        var interestsError = Assert.Throws<DomainException>(() => registration.ReplaceInterests([_sessionA]));
        Assert.Equal(RegistrationErrorCodes.RegistrationNotEditable, preferencesError.Code);
        Assert.Equal(RegistrationErrorCodes.RegistrationNotEditable, interestsError.Code);
    }

    // ---------- HELPER ----------
    private static Registration Create(bool seatHeld, bool requireApproval, List<Guid>? sessionIds = null)
    {
        return Registration.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DietType.Regular,
            Allergies.None,
            sessionIds ?? [],
            seatHeld,
            requireApproval);
    }
}
