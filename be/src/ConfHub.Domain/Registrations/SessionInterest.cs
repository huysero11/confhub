using ConfHub.Domain.Common;

namespace ConfHub.Domain.Registrations;

// Một phiên mà người đăng ký quan tâm. Thuộc aggregate Registration: chỉ thêm / xóa qua Registration.
public sealed class SessionInterest : BaseEntity
{
    internal SessionInterest(Guid registrationId, Guid sessionId)
    {
        RegistrationId = registrationId;
        SessionId = sessionId;
    }

    private SessionInterest()
    {
    }

    public Guid RegistrationId { get; private set; }
    public Guid SessionId { get; private set; }
}
