using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Tests.Conferences;

public class ConferenceRegistrationTests
{
    // Hạn hợp lệ: trước giờ bắt đầu ngày đầu (08:00 03/12/2026 giờ Việt Nam = 01:00 UTC).
    private static readonly DateTime _validDeadline = new(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);

    // ---------- TRẠNG THÁI HIỆU LỰC (BR42) ----------

    // Đang mở mà tới / qua hạn thì coi là đã đóng; các trạng thái khác giữ nguyên.
    [Theory]
    [InlineData(ConferenceStatus.RegistrationOpen, -1, ConferenceStatus.RegistrationOpen)]
    [InlineData(ConferenceStatus.RegistrationOpen, 0, ConferenceStatus.RegistrationClosed)]
    [InlineData(ConferenceStatus.RegistrationOpen, 1, ConferenceStatus.RegistrationClosed)]
    [InlineData(ConferenceStatus.Draft, 1, ConferenceStatus.Draft)]
    [InlineData(ConferenceStatus.RegistrationClosed, -1, ConferenceStatus.RegistrationClosed)]
    [InlineData(ConferenceStatus.Scheduled, 1, ConferenceStatus.Scheduled)]
    public void EffectiveStatusClosesOpenConferenceAtDeadline(
        ConferenceStatus stored,
        int minutesAfterDeadline,
        ConferenceStatus expected)
    {
        var nowUtc = _validDeadline.AddMinutes(minutesAfterDeadline);
        Assert.Equal(expected, Conference.EffectiveStatus(stored, _validDeadline, nowUtc));
    }

    // ---------- MỞ ĐĂNG KÝ (BR45, BR46) ----------

    // Mở từ Nháp: đổi trạng thái và lưu hạn mới.
    [Fact]
    public void OpenFromDraftSetsStatusAndDeadline()
    {
        var conference = ConferenceTestData.Create();

        Open(conference, _validDeadline);

        Assert.Equal(ConferenceStatus.RegistrationOpen, conference.Status);
        Assert.Equal(_validDeadline, conference.RegistrationCloseAt);
        Assert.True(conference.IsAcceptingRegistrations(ConferenceTestData.NowUtc));
    }

    // Thiếu loại vé hoặc thiếu phiên thì không mở được.
    [Theory]
    [InlineData(0, 3, RegistrationErrorCodes.NoTicketTypes)]
    [InlineData(2, 0, RegistrationErrorCodes.NoSessions)]
    public void OpenRequiresTicketTypesAndSessions(int ticketTypeCount, int sessionCount, string expectedCode)
    {
        var conference = ConferenceTestData.Create();

        var exception = Assert.Throws<DomainException>(() => conference.OpenRegistration(
            _validDeadline, ticketTypeCount, sessionCount, ConferenceTestData.NowUtc, ConferenceTestData.TimeZone));

        Assert.Equal(expectedCode, exception.Code);
        Assert.Equal(ConferenceStatus.Draft, conference.Status);
    }

    // Hạn ở quá khứ hoặc sau giờ bắt đầu ngày đầu bị chặn như BR22.
    [Fact]
    public void OpenRejectsInvalidDeadlines()
    {
        var conference = ConferenceTestData.Create();

        var past = Assert.Throws<DomainException>(() => Open(conference, ConferenceTestData.NowUtc.AddMinutes(-1)));
        Assert.Equal(ConferenceErrorCodes.RegistrationCloseInPast, past.Code);

        var afterStart = new DateTime(2026, 12, 3, 1, 1, 0, DateTimeKind.Utc);
        var late = Assert.Throws<DomainException>(() => Open(conference, afterStart));
        Assert.Equal(ConferenceErrorCodes.RegistrationCloseAfterStart, late.Code);
    }

    // Đang mở: gọi lại là gia hạn (đổi hạn, vẫn mở).
    [Fact]
    public void OpenAgainWhileOpenExtendsDeadline()
    {
        var conference = ConferenceTestData.Create();
        Open(conference, _validDeadline.AddDays(-1));

        Open(conference, _validDeadline);

        Assert.Equal(ConferenceStatus.RegistrationOpen, conference.Status);
        Assert.Equal(_validDeadline, conference.RegistrationCloseAt);
    }

    // Đã đóng (đóng ngay, hoặc lưu vẫn Open nhưng quá hạn) thì mở lại được với hạn mới.
    [Fact]
    public void OpenAfterClosingReopens()
    {
        var conference = ConferenceTestData.Create();
        Open(conference, _validDeadline);
        conference.CloseRegistration(ConferenceTestData.NowUtc);

        Open(conference, _validDeadline);
        Assert.Equal(ConferenceStatus.RegistrationOpen, conference.Status);

        var afterDeadline = _validDeadline.AddMinutes(5);
        Assert.Equal(ConferenceStatus.RegistrationClosed, conference.GetStatus(afterDeadline));
        var newDeadline = new DateTime(2026, 12, 2, 23, 0, 0, DateTimeKind.Utc);
        conference.OpenRegistration(newDeadline, 1, 1, afterDeadline, ConferenceTestData.TimeZone);
        Assert.Equal(ConferenceStatus.RegistrationOpen, conference.GetStatus(afterDeadline));
    }

    // ---------- ĐÓNG NGAY ----------

    // Đóng ngay: hạn = thời điểm đóng cắt xuống tròn phút.
    [Fact]
    public void CloseSetsDeadlineToCurrentMinute()
    {
        var conference = ConferenceTestData.Create();
        Open(conference, _validDeadline);
        var nowUtc = new DateTime(2026, 11, 6, 2, 15, 42, 500, DateTimeKind.Utc);

        conference.CloseRegistration(nowUtc);

        Assert.Equal(ConferenceStatus.RegistrationClosed, conference.Status);
        Assert.Equal(new DateTime(2026, 11, 6, 2, 15, 0, DateTimeKind.Utc), conference.RegistrationCloseAt);
        Assert.Equal(DateTimeKind.Utc, conference.RegistrationCloseAt.Kind);
    }

    // Không đang nhận đăng ký (Nháp, đã quá hạn) thì không đóng được.
    [Fact]
    public void CloseRequiresOpenRegistration()
    {
        var draft = ConferenceTestData.Create();
        var fromDraft = Assert.Throws<DomainException>(() => draft.CloseRegistration(ConferenceTestData.NowUtc));
        Assert.Equal(RegistrationErrorCodes.InvalidConferenceStatus, fromDraft.Code);

        var open = ConferenceTestData.Create();
        Open(open, _validDeadline);
        var afterDeadline = Assert.Throws<DomainException>(() => open.CloseRegistration(_validDeadline.AddMinutes(1)));
        Assert.Equal(RegistrationErrorCodes.InvalidConferenceStatus, afterDeadline.Code);
    }

    // ---------- SỬA THÔNG TIN, XÓA ----------

    // Đã mở thì hạn chỉ đổi qua mở / đóng; giữ nguyên hạn thì sửa thông tin khác được.
    [Fact]
    public void UpdateDetailsLocksDeadlineAfterOpening()
    {
        var conference = ConferenceTestData.Create();
        Open(conference, _validDeadline);

        var locked = Assert.Throws<DomainException>(() => conference.UpdateDetails(
            ConferenceTestData.Details with { RegistrationCloseAt = _validDeadline.AddHours(1) },
            ConferenceTestData.NowUtc,
            ConferenceTestData.TimeZone));
        Assert.Equal(RegistrationErrorCodes.RegistrationCloseLocked, locked.Code);

        conference.UpdateDetails(
            ConferenceTestData.Details with { NameVi = "Tên mới", RegistrationCloseAt = _validDeadline },
            ConferenceTestData.NowUtc,
            ConferenceTestData.TimeZone);
        Assert.Equal("Tên mới", conference.NameVi);
    }

    // Nháp vẫn đổi hạn ở sửa thông tin như G3.
    [Fact]
    public void UpdateDetailsChangesDeadlineWhileDraft()
    {
        var conference = ConferenceTestData.Create();

        conference.UpdateDetails(
            ConferenceTestData.Details with { RegistrationCloseAt = _validDeadline },
            ConferenceTestData.NowUtc,
            ConferenceTestData.TimeZone);

        Assert.Equal(_validDeadline, conference.RegistrationCloseAt);
    }

    // Chỉ hội nghị Nháp mới xóa được (BR24).
    [Fact]
    public void OnlyDraftCanBeDeleted()
    {
        var conference = ConferenceTestData.Create();
        conference.EnsureCanDelete();

        Open(conference, _validDeadline);
        var exception = Assert.Throws<DomainException>(conference.EnsureCanDelete);
        Assert.Equal(ConferenceErrorCodes.ConferenceNotDraft, exception.Code);
    }

    // Helper của các test mở đăng ký (cùng lớp): Mở với đủ loại vé và phiên, đồng hồ cố định.
    private static void Open(Conference conference, DateTime deadline)
    {
        conference.OpenRegistration(deadline, 1, 1, ConferenceTestData.NowUtc, ConferenceTestData.TimeZone);
    }
}
