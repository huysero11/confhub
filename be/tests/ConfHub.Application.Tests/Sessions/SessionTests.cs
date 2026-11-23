using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Sessions;
using ConfHub.Domain.Sessions.Events;

namespace ConfHub.Application.Tests.Sessions;

public class SessionTests
{
    // ---------- TẠO VÀ SỬA ----------

    // Chuỗi được cắt khoảng trắng; tóm tắt rỗng lưu null.
    [Fact]
    public void CreateTrimsTextAndStoresEmptyAbstractsAsNull()
    {
        var details = new SessionDetails(null, "  AI nông nghiệp ", " AI in agriculture ", " ", string.Empty, 90, null);
        var session = Session.Create(Guid.NewGuid(), details);

        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.Equal("AI nông nghiệp", session.TitleVi);
        Assert.Equal("AI in agriculture", session.TitleEn);
        Assert.Null(session.AbstractVi);
        Assert.Null(session.AbstractEn);
        Assert.Null(session.TrackId);
        Assert.Equal(90, session.DurationMinutes);
        Assert.Empty(session.SessionSpeakers);
    }

    // Sửa phiên thay toàn bộ thông tin.
    [Fact]
    public void UpdateReplacesDetails()
    {
        var session = CreateSession();
        var trackId = Guid.NewGuid();
        session.Update(new SessionDetails(trackId, "Mới", "New", " Tóm tắt ", " Abstract ", 45, 120));

        Assert.Equal(trackId, session.TrackId);
        Assert.Equal("Tóm tắt", session.AbstractVi);
        Assert.Equal("Abstract", session.AbstractEn);
        Assert.Equal(45, session.DurationMinutes);
        Assert.Equal(120, session.ExpectedSize);
    }

    // ---------- MỜI, MỜI LẠI, GỠ ----------

    // Mời tạo lời mời Pending và phát đúng một sự kiện gửi email.
    [Fact]
    public void InviteCreatesPendingInvitationAndRaisesEvent()
    {
        var session = CreateSession();
        var speakerId = Guid.NewGuid();
        session.InviteSpeaker(speakerId);

        var sessionSpeaker = Assert.Single(session.SessionSpeakers);
        Assert.Equal(speakerId, sessionSpeaker.SpeakerId);
        Assert.Equal(session.Id, sessionSpeaker.SessionId);
        Assert.Equal(InvitationStatus.Pending, sessionSpeaker.InvitationStatus);
        var domainEvent = Assert.IsType<SpeakerInvited>(Assert.Single(session.DomainEvents));
        Assert.Equal(session.Id, domainEvent.SessionId);
        Assert.Equal(speakerId, domainEvent.SpeakerId);
    }

    // BR32: tối đa 5 diễn giả mỗi phiên.
    [Fact]
    public void SixthSpeakerIsRejected()
    {
        var session = CreateSession();
        for (var index = 0; index < Session.MaxSpeakers; index++)
        {
            session.InviteSpeaker(Guid.NewGuid());
        }

        AssertCode(() => session.InviteSpeaker(Guid.NewGuid()), ConferenceErrorCodes.TooManySpeakers);
        Assert.Equal(Session.MaxSpeakers, session.SessionSpeakers.Count);
    }

    // Mời trùng là lỗi lập trình: handler đã trả 409 trước khi gọi aggregate.
    [Fact]
    public void InvitingTheSameSpeakerTwiceThrows()
    {
        var session = CreateSession();
        var speakerId = Guid.NewGuid();
        session.InviteSpeaker(speakerId);

        Assert.Throws<InvalidOperationException>(() => session.InviteSpeaker(speakerId));
    }

    // Mời lại chỉ từ Declined, đưa về Pending và phát lại sự kiện.
    [Fact]
    public void ReinviteOnlyWorksAfterDecline()
    {
        var session = CreateSession();
        var speakerId = Guid.NewGuid();
        session.InviteSpeaker(speakerId);
        AssertCode(() => session.ReinviteSpeaker(speakerId), ConferenceErrorCodes.InvalidInvitationStatus);

        session.RespondInvitation(speakerId, InvitationStatus.Accepted);
        AssertCode(() => session.ReinviteSpeaker(speakerId), ConferenceErrorCodes.InvalidInvitationStatus);

        session.RespondInvitation(speakerId, InvitationStatus.Declined);
        session.ClearDomainEvents();
        session.ReinviteSpeaker(speakerId);

        Assert.Equal(InvitationStatus.Pending, session.FindSessionSpeaker(speakerId)?.InvitationStatus);
        Assert.IsType<SpeakerInvited>(Assert.Single(session.DomainEvents));
    }

    // BR35: gỡ được ở mọi trạng thái; chỉ người còn Pending / Accepted mới được báo (sự kiện SpeakerRemoved).
    [Theory]
    [InlineData(InvitationStatus.Pending, true)]
    [InlineData(InvitationStatus.Accepted, true)]
    [InlineData(InvitationStatus.Declined, false)]
    public void RemoveWorksInEveryStatus(InvitationStatus status, bool isNotified)
    {
        var session = CreateSession();
        var speakerId = Guid.NewGuid();
        session.InviteSpeaker(speakerId);
        if (status != InvitationStatus.Pending)
        {
            session.RespondInvitation(speakerId, status);
        }

        session.ClearDomainEvents();
        session.RemoveSpeaker(speakerId);

        Assert.Empty(session.SessionSpeakers);
        if (isNotified)
        {
            var domainEvent = Assert.IsType<SpeakerRemoved>(Assert.Single(session.DomainEvents));
            Assert.Equal(session.Id, domainEvent.SessionId);
            Assert.Equal(speakerId, domainEvent.SpeakerId);
        }
        else
        {
            Assert.Empty(session.DomainEvents);
        }
    }

    // ---------- PHẢN HỒI ----------

    // Bảng chuyển trạng thái của spec mục 2 (BR34).
    [Theory]
    [InlineData(InvitationStatus.Pending, InvitationStatus.Accepted, true)]
    [InlineData(InvitationStatus.Pending, InvitationStatus.Declined, true)]
    [InlineData(InvitationStatus.Accepted, InvitationStatus.Accepted, false)]
    [InlineData(InvitationStatus.Accepted, InvitationStatus.Declined, true)]
    [InlineData(InvitationStatus.Declined, InvitationStatus.Accepted, false)]
    [InlineData(InvitationStatus.Declined, InvitationStatus.Declined, false)]
    public void RespondFollowsTransitionTable(InvitationStatus current, InvitationStatus response, bool isAllowed)
    {
        var session = CreateSession();
        var speakerId = Guid.NewGuid();
        session.InviteSpeaker(speakerId);
        if (current != InvitationStatus.Pending)
        {
            session.RespondInvitation(speakerId, current);
        }

        if (isAllowed)
        {
            session.RespondInvitation(speakerId, response);
            Assert.Equal(response, session.FindSessionSpeaker(speakerId)?.InvitationStatus);
        }
        else
        {
            AssertCode(() => session.RespondInvitation(speakerId, response), ConferenceErrorCodes.InvalidInvitationStatus);
            Assert.Equal(current, session.FindSessionSpeaker(speakerId)?.InvitationStatus);
        }
    }

    // HasAcceptedSpeaker chỉ đúng khi có người nhận lời.
    [Fact]
    public void HasAcceptedSpeakerTracksAcceptedInvitations()
    {
        var session = CreateSession();
        var speakerId = Guid.NewGuid();
        session.InviteSpeaker(speakerId);
        Assert.False(session.HasAcceptedSpeaker);

        session.RespondInvitation(speakerId, InvitationStatus.Accepted);
        Assert.True(session.HasAcceptedSpeaker);
    }

    // ---------- HELPER ----------
    private static Session CreateSession()
    {
        return Session.Create(Guid.NewGuid(), new SessionDetails(null, "Phiên", "Session", null, null, 60, null));
    }

    private static void AssertCode(Action action, string code)
    {
        Assert.Equal(code, Assert.Throws<DomainException>(action).Code);
    }
}
