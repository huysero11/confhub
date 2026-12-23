using System.Globalization;
using System.Net;
using System.Text;
using ConfHub.Application.Common.Email;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Text;

namespace ConfHub.Infrastructure.Email;

// Gửi email qua SMTP bằng MailKit. Mỗi email có cả tiếng Việt và tiếng Anh. Không ghi token ra log.
public sealed class SmtpEmailSender(
    IOptions<SmtpOptions> smtpOptions,
    IOptions<FrontendOptions> frontendOptions
) : IEmailSender
{
    public Task SendVerificationEmailAsync(string email, string fullName, string rawToken, CancellationToken cancellationToken)
    {
        var link = BuildLink("verify-email", rawToken);

        /*
            - HtmlEncode: tên do người dùng nhập, không để chèn được thẻ HTML vào email.
            - HtmlEncode() sẽ biến các ký tự đặc biệt thành dạng an toàn để chúng chỉ được hiển thị như text.
        */
        var encodedName = WebUtility.HtmlEncode(fullName);

        // Hạn 24 giờ: khớp TokenLifetimes.VerifyEmail.
        var body = $"""
            <p>Xin chào {encodedName},</p>
            <p>Bấm vào liên kết dưới đây để xác thực email tài khoản ConfHub. Liên kết có hiệu lực trong 24 giờ.</p>
            <p><a href="{link}">Xác thực email</a></p>
            <hr>
            <p>Hello {encodedName},</p>
            <p>Click the link below to verify your ConfHub account email. The link is valid for 24 hours.</p>
            <p><a href="{link}">Verify email</a></p>
            """;
        return SendAsync(email, fullName, "Xác thực email ConfHub / Verify your ConfHub email", body, cancellationToken);
    }

    public Task SendPasswordResetEmailAsync(string email, string fullName, string rawToken, CancellationToken cancellationToken)
    {
        var link = BuildLink("reset-password", rawToken);
        var encodedName = WebUtility.HtmlEncode(fullName);

        // Hạn 30 phút: khớp TokenLifetimes.ResetPassword.
        var body = $"""
            <p>Xin chào {encodedName},</p>
            <p>Bấm vào liên kết dưới đây để đặt lại mật khẩu ConfHub. Liên kết có hiệu lực trong 30 phút.
            Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>
            <p><a href="{link}">Đặt lại mật khẩu</a></p>
            <hr>
            <p>Hello {encodedName},</p>
            <p>Click the link below to reset your ConfHub password. The link is valid for 30 minutes.
            If you did not request this, please ignore this email.</p>
            <p><a href="{link}">Reset password</a></p>
            """;

        return SendAsync(email, fullName, "Đặt lại mật khẩu ConfHub / Reset your ConfHub password", body, cancellationToken);
    }

    // Khác email đặt lại mật khẩu ở lời dẫn: người nhận không tự yêu cầu nên phải nói rõ vì sao có email này.
    public Task SendAccountCreatedEmailAsync(string email, string fullName, string rawToken, CancellationToken cancellationToken)
    {
        var link = BuildLink("reset-password", rawToken);
        var encodedName = WebUtility.HtmlEncode(fullName);
        var encodedEmail = WebUtility.HtmlEncode(email);

        // Hạn 24 giờ: khớp TokenLifetimes.SetFirstPassword.
        var body = $"""
            <p>Xin chào {encodedName},</p>
            <p>Quản trị viên ConfHub đã tạo tài khoản cho bạn với email <b>{encodedEmail}</b>.
            Bấm vào liên kết dưới đây để đặt mật khẩu rồi đăng nhập. Liên kết có hiệu lực trong 24 giờ;
            quá hạn thì dùng «Quên mật khẩu» ở trang đăng nhập.</p>
            <p><a href="{link}">Đặt mật khẩu</a></p>
            <hr>
            <p>Hello {encodedName},</p>
            <p>A ConfHub administrator has created an account for you with the email <b>{encodedEmail}</b>.
            Click the link below to set your password, then sign in. The link is valid for 24 hours;
            after that, use "Forgot password" on the sign-in page.</p>
            <p><a href="{link}">Set password</a></p>
            """;

        return SendAsync(email, fullName, "Tài khoản ConfHub của bạn / Your ConfHub account", body, cancellationToken);
    }

    public Task SendAccountReviewResultEmailAsync(AccountReviewResultEmail reviewResult, CancellationToken cancellationToken)
    {
        var encodedName = WebUtility.HtmlEncode(reviewResult.FullName);

        if (reviewResult.IsApproved)
        {
            var link = frontendOptions.Value.BaseUrl.TrimEnd('/') + "/login";
            var approvedBody = $"""
                <p>Xin chào {encodedName},</p>
                <p>Tài khoản ConfHub của bạn đã được duyệt. Bạn có thể đăng nhập ngay.</p>
                <p><a href="{link}">Đăng nhập</a></p>
                <hr>
                <p>Hello {encodedName},</p>
                <p>Your ConfHub account has been approved. You can sign in now.</p>
                <p><a href="{link}">Sign in</a></p>
                """;

            return SendAsync(
                reviewResult.Email, reviewResult.FullName, "Tài khoản đã được duyệt / Account approved", approvedBody, cancellationToken);
        }

        var encodedReason = WebUtility.HtmlEncode(reviewResult.Reason);
        var rejectedBody = $"""
            <p>Xin chào {encodedName},</p>
            <p>Rất tiếc, tài khoản ConfHub của bạn chưa được duyệt.</p>
            <p>Lý do: {encodedReason}</p>
            <hr>
            <p>Hello {encodedName},</p>
            <p>We are sorry, your ConfHub account was not approved.</p>
            <p>Reason: {encodedReason}</p>
            """;

        return SendAsync(
            reviewResult.Email, reviewResult.FullName, "Tài khoản chưa được duyệt / Account not approved", rejectedBody, cancellationToken);
    }

    public Task SendSpeakerInvitationEmailAsync(SpeakerInvitationEmail invitation, CancellationToken cancellationToken)
    {
        var link = frontendOptions.Value.BaseUrl.TrimEnd('/') + "/me/speaking";

        // Mọi chữ do người dùng nhập (tên hội nghị, tiêu đề phiên, họ tên) đều HtmlEncode như email G1.
        var encodedName = WebUtility.HtmlEncode(invitation.FullName);
        var encodedOrganizer = WebUtility.HtmlEncode(invitation.OrganizerName);
        var encodedConferenceVi = WebUtility.HtmlEncode(invitation.ConferenceNameVi);
        var encodedConferenceEn = WebUtility.HtmlEncode(invitation.ConferenceNameEn);
        var encodedTitleVi = WebUtility.HtmlEncode(invitation.SessionTitleVi);
        var encodedTitleEn = WebUtility.HtmlEncode(invitation.SessionTitleEn);
        var firstDate = invitation.FirstDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var lastDate = invitation.LastDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        var body = $"""
            <p>Xin chào {encodedName},</p>
            <p>{encodedOrganizer} mời bạn trình bày tại hội nghị <b>{encodedConferenceVi}</b> ({firstDate} – {lastDate}).</p>
            <p>Phiên: <b>{encodedTitleVi}</b> — {invitation.DurationMinutes} phút.</p>
            <p><a href="{link}">Xem lời mời</a></p>
            <hr>
            <p>Hello {encodedName},</p>
            <p>{encodedOrganizer} invites you to speak at <b>{encodedConferenceEn}</b> ({firstDate} – {lastDate}).</p>
            <p>Session: <b>{encodedTitleEn}</b> — {invitation.DurationMinutes} minutes.</p>
            <p><a href="{link}">View invitation</a></p>
            """;
        var subject = $"Lời mời trình bày / Speaking invitation: {invitation.ConferenceNameEn}";

        return SendAsync(invitation.Email, invitation.FullName, subject, body, cancellationToken);
    }

    public Task SendSpeakerRemovedEmailAsync(SpeakerRemovedEmail removal, CancellationToken cancellationToken)
    {
        var link = frontendOptions.Value.BaseUrl.TrimEnd('/') + "/me/speaking";

        var encodedName = WebUtility.HtmlEncode(removal.FullName);
        var encodedOrganizer = WebUtility.HtmlEncode(removal.OrganizerName);
        var encodedConferenceVi = WebUtility.HtmlEncode(removal.ConferenceNameVi);
        var encodedConferenceEn = WebUtility.HtmlEncode(removal.ConferenceNameEn);
        var encodedTitleVi = WebUtility.HtmlEncode(removal.SessionTitleVi);
        var encodedTitleEn = WebUtility.HtmlEncode(removal.SessionTitleEn);

        var body = $"""
            <p>Xin chào {encodedName},</p>
            <p>{encodedOrganizer} đã gỡ bạn khỏi phiên <b>{encodedTitleVi}</b> tại hội nghị <b>{encodedConferenceVi}</b>.
            Bạn không còn trình bày phiên này.</p>
            <p><a href="{link}">Xem các lời mời còn lại</a></p>
            <hr>
            <p>Hello {encodedName},</p>
            <p>{encodedOrganizer} has removed you from the session <b>{encodedTitleEn}</b> at <b>{encodedConferenceEn}</b>.
            You are no longer speaking in this session.</p>
            <p><a href="{link}">View your other invitations</a></p>
            """;
        var subject = $"Thay đổi lời mời trình bày / Speaking invitation update: {removal.ConferenceNameEn}";

        return SendAsync(removal.Email, removal.FullName, subject, body, cancellationToken);
    }

    public Task SendRegistrationApprovedEmailAsync(RegistrationApprovedEmail approval, CancellationToken cancellationToken)
    {
        var link = frontendOptions.Value.BaseUrl.TrimEnd('/') + "/me/registrations/" + approval.ConferenceId;

        var encodedName = WebUtility.HtmlEncode(approval.FullName);
        var encodedConferenceVi = WebUtility.HtmlEncode(approval.ConferenceNameVi);
        var encodedConferenceEn = WebUtility.HtmlEncode(approval.ConferenceNameEn);
        var encodedVenue = WebUtility.HtmlEncode(approval.Venue);
        var encodedTicketVi = WebUtility.HtmlEncode(approval.TicketTypeNameVi);
        var encodedTicketEn = WebUtility.HtmlEncode(approval.TicketTypeNameEn);
        var firstDate = approval.FirstDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var lastDate = approval.LastDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        var body = $"""
            <p>Xin chào {encodedName},</p>
            <p>Đăng ký tham dự hội nghị <b>{encodedConferenceVi}</b> của bạn đã được xác nhận.</p>
            <p>Loại vé: <b>{encodedTicketVi}</b><br>Thời gian: {firstDate} – {lastDate}<br>Địa điểm: {encodedVenue}</p>
            <p><a href="{link}">Xem đăng ký</a></p>
            <hr>
            <p>Hello {encodedName},</p>
            <p>Your registration for <b>{encodedConferenceEn}</b> has been confirmed.</p>
            <p>Ticket: <b>{encodedTicketEn}</b><br>Dates: {firstDate} – {lastDate}<br>Venue: {encodedVenue}</p>
            <p><a href="{link}">View registration</a></p>
            """;
        var subject = $"Đăng ký đã được xác nhận / Registration confirmed: {approval.ConferenceNameEn}";

        return SendAsync(approval.Email, approval.FullName, subject, body, cancellationToken);
    }

    public Task SendRegistrationRejectedEmailAsync(RegistrationRejectedEmail rejection, CancellationToken cancellationToken)
    {
        var link = frontendOptions.Value.BaseUrl.TrimEnd('/') + "/";

        var encodedName = WebUtility.HtmlEncode(rejection.FullName);
        var encodedConferenceVi = WebUtility.HtmlEncode(rejection.ConferenceNameVi);
        var encodedConferenceEn = WebUtility.HtmlEncode(rejection.ConferenceNameEn);

        var body = $"""
            <p>Xin chào {encodedName},</p>
            <p>Rất tiếc, đăng ký tham dự hội nghị <b>{encodedConferenceVi}</b> của bạn chưa được chấp nhận.</p>
            <p><a href="{link}">Xem các hội nghị khác</a></p>
            <hr>
            <p>Hello {encodedName},</p>
            <p>We are sorry, your registration for <b>{encodedConferenceEn}</b> was not accepted.</p>
            <p><a href="{link}">Browse other conferences</a></p>
            """;
        var subject = $"Đăng ký chưa được chấp nhận / Registration not accepted: {rejection.ConferenceNameEn}";

        return SendAsync(rejection.Email, rejection.FullName, subject, body, cancellationToken);
    }

    // BR75: một email mỗi người, gộp vai người tham dự (link "Lịch của tôi") và diễn giả (phiên mình trình bày).
    public Task SendScheduleEmailAsync(ScheduleEmail schedule, CancellationToken cancellationToken)
    {
        var baseUrl = frontendOptions.Value.BaseUrl.TrimEnd('/');
        var agendaLink = baseUrl + "/me/registrations/" + schedule.ConferenceId + "/agenda";
        var speakingLink = baseUrl + "/me/speaking";

        var body = BuildSchedulePart(schedule, true, agendaLink, speakingLink)
            + "<hr>"
            + BuildSchedulePart(schedule, false, agendaLink, speakingLink);

        var subject = $"Chương trình có thay đổi / Programme updated: {schedule.ConferenceNameEn}";
        if (schedule.IsFirstPublish)
        {
            subject = $"Chương trình đã công bố / Programme published: {schedule.ConferenceNameEn}";
        }

        return SendAsync(schedule.Email, schedule.FullName, subject, body, cancellationToken);
    }

    // ---------- EMAIL LỊCH: HELPER ----------
    // Helper của SendScheduleEmailAsync (cùng lớp): nội dung bằng một ngôn ngữ.
    private static string BuildSchedulePart(ScheduleEmail schedule, bool isVietnamese, string agendaLink, string speakingLink)
    {
        var encodedName = WebUtility.HtmlEncode(schedule.FullName);
        var encodedConference = WebUtility.HtmlEncode(isVietnamese ? schedule.ConferenceNameVi : schedule.ConferenceNameEn);
        var html = new StringBuilder();
        html.Append(isVietnamese ? $"<p>Xin chào {encodedName},</p>" : $"<p>Hello {encodedName},</p>");

        if (schedule.IsFirstPublish)
        {
            html.Append(isVietnamese
                ? $"<p>Chương trình hội nghị <b>{encodedConference}</b> đã được công bố.</p>"
                : $"<p>The programme of <b>{encodedConference}</b> has been published.</p>");
            if (schedule.Sessions.Count > 0)
            {
                html.Append(isVietnamese ? "<p>Phiên bạn trình bày:</p>" : "<p>Sessions you are presenting:</p>");
            }
        }
        else
        {
            html.Append(isVietnamese
                ? $"<p>Chương trình hội nghị <b>{encodedConference}</b> có thay đổi ở các phiên của bạn:</p>"
                : $"<p>The programme of <b>{encodedConference}</b> has changed for your sessions:</p>");
        }

        // Lần đầu: "tiêu đề: vị trí". Công bố lại: "tiêu đề (bạn trình bày): vị trí cũ → vị trí mới".
        var hasSpeakerSession = false;
        if (schedule.Sessions.Count > 0)
        {
            html.Append("<ul>");
            foreach (var session in schedule.Sessions)
            {
                hasSpeakerSession = hasSpeakerSession || session.IsSpeaker;
                html.Append("<li><b>").Append(WebUtility.HtmlEncode(isVietnamese ? session.TitleVi : session.TitleEn)).Append("</b>");
                if (!schedule.IsFirstPublish && session.IsSpeaker)
                {
                    html.Append(isVietnamese ? " (bạn trình bày)" : " (you are presenting)");
                }

                html.Append(": ");
                if (!schedule.IsFirstPublish)
                {
                    html.Append(FormatPlacement(session.OldPlacement, isVietnamese)).Append(" → ");
                }

                html.Append(FormatPlacement(session.NewPlacement, isVietnamese)).Append("</li>");
            }

            html.Append("</ul>");
        }

        if (schedule.IsAttendee)
        {
            html.Append("<p><a href=\"").Append(agendaLink).Append("\">")
                .Append(isVietnamese ? "Xem lịch của tôi" : "View my agenda")
                .Append("</a></p>");
        }

        if (hasSpeakerSession)
        {
            html.Append("<p><a href=\"").Append(speakingLink).Append("\">")
                .Append(isVietnamese ? "Xem lời mời trình bày" : "View speaking invitations")
                .Append("</a></p>");
        }

        return html.ToString();
    }

    // Helper của BuildSchedulePart (cùng lớp): "05/12/2026 09:00–10:00, Phòng A".
    private static string FormatPlacement(ScheduleEmailPlacement? placement, bool isVietnamese)
    {
        if (placement is null)
        {
            return isVietnamese ? "chưa có giờ" : "not scheduled";
        }

        var date = placement.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        var startTime = placement.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture);
        var endTime = placement.EndTime.ToString("HH:mm", CultureInfo.InvariantCulture);
        return $"{date} {startTime}–{endTime}, {WebUtility.HtmlEncode(placement.RoomName)}";
    }

    // VD: http://localhost:5173/verify-email?token=abc
    private string BuildLink(string path, string rawToken)
    {
        var baseUrl = frontendOptions.Value.BaseUrl.TrimEnd('/');
        return $"{baseUrl}/{path}?token={Uri.EscapeDataString(rawToken)}";
    }

    private async Task SendAsync(string toEmail, string toName, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        var smtpSettings = smtpOptions.Value;

        // Bắt đầu tạo mail
        // MimeMessage: đại diện cho một email
        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress(smtpSettings.FromName, smtpSettings.FromAddress));
        message.To.Add(new MailboxAddress(toName, toEmail));
        message.Subject = subject;
        message.Body = new TextPart(TextFormat.Html) { Text = htmlBody };

        // Kết nối đến smtp server
        using var smtpClient = new SmtpClient();
        var socketOptions = smtpSettings.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
        await smtpClient.ConnectAsync(smtpSettings.Host, smtpSettings.Port, socketOptions, cancellationToken);

        if (!string.IsNullOrEmpty(smtpSettings.Username))
        {
            await smtpClient.AuthenticateAsync(smtpSettings.Username, smtpSettings.Password ?? string.Empty, cancellationToken);
        }

        await smtpClient.SendAsync(message, cancellationToken);
        await smtpClient.DisconnectAsync(true, cancellationToken);
    }
}
