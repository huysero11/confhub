using System.Collections.Concurrent;
using ConfHub.Application.Common.Email;

namespace ConfHub.Api.IntegrationTests.Support;

// Thay SMTP thật: ghi lại email đã "gửi" (kèm token gốc) để test đọc lại.
// FailNext(n): n lần gửi tiếp theo ném lỗi, giả lập máy chủ mail chết.
public sealed class FakeEmailSender : IEmailSender
{
    public const string VerifyEmailKind = "VerifyEmail";
    public const string ResetPasswordKind = "ResetPassword";
    public const string AccountCreatedKind = "AccountCreated";
    public const string AccountReviewResultKind = "AccountReviewResult";
    public const string SpeakerInvitationKind = "SpeakerInvitation";
    public const string SpeakerRemovedKind = "SpeakerRemoved";
    public const string RegistrationApprovedKind = "RegistrationApproved";
    public const string RegistrationRejectedKind = "RegistrationRejected";
    public const string ScheduleKind = "Schedule";

    private readonly ConcurrentQueue<SentEmail> _sent = new();
    private int _failuresLeft;

    public void FailNext(int count)
    {
        Interlocked.Exchange(ref _failuresLeft, count);
    }

    public IReadOnlyList<SentEmail> SentTo(string email, string kind)
    {
        var result = new List<SentEmail>();
        foreach (var sent in _sent)
        {
            if (string.Equals(sent.Email, email, StringComparison.OrdinalIgnoreCase) && sent.Kind == kind)
            {
                result.Add(sent);
            }
        }

        return result;
    }

    // Chờ tới khi có đủ `count` email (outbox + consumer chạy nền nên cần chờ), tối đa 10 giây.
    public async Task<IReadOnlyList<SentEmail>> WaitForAsync(string email, string kind, int count = 1)
    {
        var stopAt = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < stopAt)
        {
            var sent = SentTo(email, kind);
            if (sent.Count >= count)
            {
                return sent;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        return SentTo(email, kind);
    }

    public Task SendVerificationEmailAsync(string email, string fullName, string rawToken, CancellationToken cancellationToken)
    {
        return RecordAsync(VerifyEmailKind, email, rawToken);
    }

    public Task SendPasswordResetEmailAsync(string email, string fullName, string rawToken, CancellationToken cancellationToken)
    {
        return RecordAsync(ResetPasswordKind, email, rawToken);
    }

    public Task SendAccountCreatedEmailAsync(string email, string fullName, string rawToken, CancellationToken cancellationToken)
    {
        return RecordAsync(AccountCreatedKind, email, rawToken);
    }

    // Email kết quả duyệt: "Approved" hoặc "Rejected:<lý do>".
    public Task SendAccountReviewResultEmailAsync(AccountReviewResultEmail reviewResult, CancellationToken cancellationToken)
    {
        return RecordAsync(AccountReviewResultKind, reviewResult.Email, reviewResult.IsApproved ? "Approved" : "Rejected:" + reviewResult.Reason);
    }

    // Email mời không có token: ghi tiêu đề phiên (tiếng Anh) để test biết email mời cho phiên nào.
    public Task SendSpeakerInvitationEmailAsync(SpeakerInvitationEmail invitation, CancellationToken cancellationToken)
    {
        return RecordAsync(SpeakerInvitationKind, invitation.Email, invitation.SessionTitleEn);
    }

    public Task SendSpeakerRemovedEmailAsync(SpeakerRemovedEmail removal, CancellationToken cancellationToken)
    {
        return RecordAsync(SpeakerRemovedKind, removal.Email, removal.SessionTitleEn);
    }

    // Email đăng ký không có token: ghi tên hội nghị (tiếng Anh).
    public Task SendRegistrationApprovedEmailAsync(RegistrationApprovedEmail approval, CancellationToken cancellationToken)
    {
        return RecordAsync(RegistrationApprovedKind, approval.Email, approval.ConferenceNameEn);
    }

    public Task SendRegistrationRejectedEmailAsync(RegistrationRejectedEmail rejection, CancellationToken cancellationToken)
    {
        return RecordAsync(RegistrationRejectedKind, rejection.Email, rejection.ConferenceNameEn);
    }

    // Email lịch: "First:" hoặc "Changed:" + tiêu đề (tiếng Anh) các phiên trong email, vd "Changed:A,C".
    public Task SendScheduleEmailAsync(ScheduleEmail schedule, CancellationToken cancellationToken)
    {
        var titles = new List<string>();
        foreach (var session in schedule.Sessions)
        {
            titles.Add(session.TitleEn);
        }

        var prefix = schedule.IsFirstPublish ? "First:" : "Changed:";
        return RecordAsync(ScheduleKind, schedule.Email, prefix + string.Join(",", titles));
    }

    private Task RecordAsync(string kind, string email, string token)
    {
        if (Interlocked.Decrement(ref _failuresLeft) >= 0)
        {
            throw new InvalidOperationException("Simulated SMTP failure.");
        }

        _sent.Enqueue(new SentEmail(kind, email, token));
        return Task.CompletedTask;
    }
}
