using ConfHub.Application.Tests.Conferences;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Tests.Schedules;

// BR81: job ghi RegistrationClosed khi qua hạn, Finished khi qua ngày cuối; BR62: điều kiện chạy xếp lịch;
// BR82: Finished chỉ xem.
public class ConferenceStatusRefreshTests
{
    private static readonly DateTime _deadline = new(2026, 12, 1, 16, 59, 0, DateTimeKind.Utc);

    [Fact]
    public void OpenConferenceClosesWhenDeadlinePasses()
    {
        var conference = CreateOpenConference();

        conference.RefreshStatus(_deadline.AddMinutes(-1), new DateOnly(2026, 12, 1));
        Assert.Equal(ConferenceStatus.RegistrationOpen, conference.Status);

        conference.RefreshStatus(_deadline, new DateOnly(2026, 12, 1));
        Assert.Equal(ConferenceStatus.RegistrationClosed, conference.Status);
    }

    // Ngày cuối là 04/12: hôm đó vẫn đang diễn ra, sang 05/12 mới kết thúc.
    [Fact]
    public void ClosedConferenceFinishesAfterLastDay()
    {
        var conference = CreateOpenConference();
        conference.CloseRegistration(ConferenceTestData.NowUtc);
        var afterDeadline = _deadline.AddDays(4);

        conference.RefreshStatus(afterDeadline, new DateOnly(2026, 12, 4));
        Assert.Equal(ConferenceStatus.RegistrationClosed, conference.Status);

        conference.RefreshStatus(afterDeadline, new DateOnly(2026, 12, 5));
        Assert.Equal(ConferenceStatus.Finished, conference.Status);
    }

    // Đang mở mà đã qua cả ngày cuối (job không chạy nhiều ngày) → một lần làm mới đi thẳng tới Finished.
    [Fact]
    public void OpenConferencePastLastDayFinishesInOneRefresh()
    {
        var conference = CreateOpenConference();

        conference.RefreshStatus(_deadline.AddDays(10), new DateOnly(2026, 12, 11));
        Assert.Equal(ConferenceStatus.Finished, conference.Status);
    }

    [Fact]
    public void DraftConferenceNeverChangesByTime()
    {
        var conference = ConferenceTestData.Create();

        conference.RefreshStatus(_deadline.AddDays(10), new DateOnly(2026, 12, 11));
        Assert.Equal(ConferenceStatus.Draft, conference.Status);
    }

    [Fact]
    public void SchedulingNeedsClosedRegistration()
    {
        var conference = CreateOpenConference();
        var error = Assert.Throws<DomainException>(() => conference.EnsureCanSchedule(ConferenceTestData.NowUtc));
        Assert.Equal(RegistrationErrorCodes.InvalidConferenceStatus, error.Code);

        // Quá hạn đăng ký tính khi đọc (BR42) → chạy được dù job chưa ghi trạng thái.
        conference.EnsureCanSchedule(_deadline);
    }

    // BR82: đã kết thúc thì chỉ xem; các trạng thái khác vẫn sửa được.
    [Fact]
    public void FinishedConferenceIsReadOnly()
    {
        var conference = CreateOpenConference();
        conference.EnsureNotFinished();

        conference.RefreshStatus(_deadline.AddDays(10), new DateOnly(2026, 12, 11));

        var error = Assert.Throws<DomainException>(conference.EnsureNotFinished);
        Assert.Equal(ConferenceErrorCodes.ConferenceFinished, error.Code);
    }

    private static Conference CreateOpenConference()
    {
        var conference = ConferenceTestData.Create();
        conference.OpenRegistration(_deadline, 1, 1, ConferenceTestData.NowUtc, ConferenceTestData.TimeZone);
        return conference;
    }
}
