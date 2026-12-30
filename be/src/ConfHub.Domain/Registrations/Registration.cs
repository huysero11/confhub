using ConfHub.Domain.Accounts;
using ConfHub.Domain.Common;
using ConfHub.Domain.Registrations.Events;

namespace ConfHub.Domain.Registrations;

public sealed class Registration : BaseEntity, IAggregateRoot
{
    public const int MaxInterests = 100;
    public const int MaxOptionalMeals = 100;
    private readonly List<SessionInterest> _sessionInterests = [];
    private readonly List<Voucher> _vouchers = [];

    private Registration()
    {
    }

    public Guid ConferenceId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid TicketTypeId { get; private set; }
    public RegistrationStatus Status { get; private set; }
    public DietType DietType { get; private set; }
    public Allergies Allergies { get; private set; }
    public string? TicketCode { get; private set; }

    // Chỉ để đọc (tìm theo họ tên / email, hiện ở danh sách của BTC); không hàm nào đổi User qua đây.
    public User User { get; private set; } = null!;

    public IReadOnlyCollection<SessionInterest> SessionInterests => _sessionInterests.AsReadOnly();
    public IReadOnlyCollection<Voucher> Vouchers => _vouchers.AsReadOnly();

    // BR50: đăng ký Pending và Approved đều giữ chỗ trong số vé.
    public bool HoldsSeat => Status == RegistrationStatus.Pending || Status == RegistrationStatus.Approved;

    // seatHeld: loại vé đã giữ được chỗ cho người này chưa (TicketType.TryHoldSeat ở handler).
    public static Registration Create(
        Guid conferenceId,
        Guid userId,
        Guid ticketTypeId,
        DietType dietType,
        Allergies allergies,
        IEnumerable<Guid> sessionIds,
        bool seatHeld,
        bool requireApproval)
    {
        var registration = new Registration
        {
            Id = Guid.CreateVersion7(),
            ConferenceId = conferenceId,
            UserId = userId,
            TicketTypeId = ticketTypeId,
            DietType = dietType,
            Allergies = allergies,
            Status = RegistrationStatus.Waitlisted
        };
        registration.SetInterests(sessionIds);

        if (seatHeld)
        {
            registration.TakeSeat(requireApproval);
        }

        return registration;
    }

    // ---------- DUYỆT ----------
    public void Approve()
    {
        if (Status != RegistrationStatus.Pending)
        {
            throw new InvalidOperationException("Only pending registrations can be approved.");
        }

        MarkApproved();
    }

    // Trả true khi trước đó đang giữ chỗ (Pending) → handler nhả chỗ của loại vé (BR57).
    public bool Reject()
    {
        if (Status != RegistrationStatus.Pending && Status != RegistrationStatus.Waitlisted)
        {
            throw new InvalidOperationException("Only pending or waitlisted registrations can be rejected.");
        }

        var wasHoldingSeat = HoldsSeat;
        Status = RegistrationStatus.Rejected;

        // Không còn tham dự → dấu quan tâm không còn ý nghĩa với thuật toán, suất đã chọn không được đếm khi đặt hàng.
        _sessionInterests.Clear();
        _vouchers.Clear();
        AddDomainEvent(new RegistrationRejected(Id));

        return wasHoldingSeat;
    }

    // BR51: người chờ được xếp chỗ; cần duyệt hay không lấy theo cài đặt của hội nghị lúc đôn.
    public void PromoteFromWaitlist(bool requireApproval)
    {
        if (Status != RegistrationStatus.Waitlisted)
        {
            throw new InvalidOperationException("Only waitlisted registrations can be promoted.");
        }

        TakeSeat(requireApproval);
    }

    // ---------- NGƯỜI THAM DỰ SỬA ----------
    public void UpdatePreferences(DietType dietType, Allergies allergies)
    {
        EnsureEditable();
        DietType = dietType;
        Allergies = allergies;
    }

    public void ReplaceInterests(IEnumerable<Guid> sessionIds)
    {
        EnsureEditable();
        SetInterests(sessionIds);
    }

    // selectableBreakIds: các khung đang là "tự chọn". Chỉ đụng tới voucher của những khung này: voucher của khung
    // "gồm trong vé" không mất khi người tham dự đổi lựa chọn. Handler đã kiểm chosen nằm trong selectable.
    public void ReplaceOptionalMeals(List<Guid> selectableBreakIds, List<Guid> chosenBreakIds)
    {
        EnsureEditable();
        foreach (var breakId in selectableBreakIds)
        {
            if (chosenBreakIds.Contains(breakId))
            {
                GrantVoucher(breakId);
            }
            else
            {
                RemoveVoucher(breakId);
            }
        }
    }

    // ---------- VOUCHER (BR96) ----------
    public void GrantVoucher(Guid breakSlotId)
    {
        if (!_vouchers.Exists(voucher => voucher.BreakSlotId == breakSlotId))
        {
            _vouchers.Add(new Voucher(Id, breakSlotId));
        }
    }

    public void RemoveVoucher(Guid breakSlotId)
    {
        _vouchers.RemoveAll(voucher => voucher.BreakSlotId == breakSlotId);
    }

    // ---------- HELPER ----------
    private void TakeSeat(bool requireApproval)
    {
        if (requireApproval)
        {
            Status = RegistrationStatus.Pending;
        }
        else
        {
            MarkApproved();
        }
    }

    private void MarkApproved()
    {
        Status = RegistrationStatus.Approved;
        TicketCode = TicketCodeGenerator.Generate();
        AddDomainEvent(new RegistrationApproved(Id));
    }

    private void EnsureEditable()
    {
        if (Status == RegistrationStatus.Rejected || Status == RegistrationStatus.Cancelled)
        {
            throw new DomainException(RegistrationErrorCodes.RegistrationNotEditable, "This registration can no longer be changed.");
        }
    }

    // Giữ dòng cũ của phiên vẫn được chọn, thêm phiên mới, bỏ phiên không còn chọn; bỏ qua Id trùng.
    private void SetInterests(IEnumerable<Guid> sessionIds)
    {
        var wantedSessionIds = new HashSet<Guid>(sessionIds);
        _sessionInterests.RemoveAll(sessionInterest => !wantedSessionIds.Contains(sessionInterest.SessionId));

        foreach (var sessionId in wantedSessionIds)
        {
            if (_sessionInterests.Find(sessionInterest => sessionInterest.SessionId == sessionId) is null)
            {
                _sessionInterests.Add(new SessionInterest(Id, sessionId));
            }
        }
    }
}
