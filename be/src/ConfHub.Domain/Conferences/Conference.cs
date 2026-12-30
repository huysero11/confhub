using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences.Events;
using ConfHub.Domain.Registrations;
using ConfHub.Domain.ServiceItems;

namespace ConfHub.Domain.Conferences;

public sealed class Conference : BaseEntity, IAggregateRoot
{
    public const int MaxDays = 14;
    private readonly List<ConferenceDay> _days = [];

    private Conference()
    {
    }

    public Guid OwnerId { get; private set; }
    public string NameVi { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string? DescriptionVi { get; private set; }
    public string? DescriptionEn { get; private set; }
    public string Venue { get; private set; } = string.Empty;
    public DateTime RegistrationCloseAt { get; private set; }
    public bool RequireApproval { get; private set; }
    public ConferenceStatus Status { get; private set; }
    public IReadOnlyCollection<ConferenceDay> Days => _days.AsReadOnly();

    public static Conference Create(
        Guid ownerId,
        ConferenceDetails details,
        DateOnly startDate,
        DateOnly endDate,
        TimeRange defaultHours,
        DateOnly today,
        DateTime nowUtc,
        TimeZoneInfo venueTimeZone)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("End date must not precede start date.", nameof(endDate));
        }

        var dayCount = endDate.DayNumber - startDate.DayNumber + 1;
        if (dayCount > MaxDays)
        {
            throw new DomainException(ConferenceErrorCodes.TooManyDays, "A conference can have at most 14 days.");
        }

        EnsureDateNotInPast(startDate, today);
        EnsureFutureDeadline(details.RegistrationCloseAt, nowUtc);

        var conference = new Conference
        {
            Id = Guid.CreateVersion7(),
            OwnerId = ownerId,
            Status = ConferenceStatus.Draft
        };
        conference.ApplyDetails(details);

        for (var i = 0; i < dayCount; i++)
        {
            conference._days.Add(new ConferenceDay(conference.Id, startDate.AddDays(i), defaultHours));
        }

        conference.EnsureDeadlineBeforeStart(details.RegistrationCloseAt, venueTimeZone);

        return conference;
    }

    // BR42: chưa có job chạy nền ghi trạng thái lúc tới hạn, nên hội nghị đang mở mà đã qua hạn được coi là đã đóng.
    // Điều kiện lọc SQL "đang nhận đăng ký" của PublicConferencesSpec lặp lại đúng quy tắc này.
    public static ConferenceStatus EffectiveStatus(ConferenceStatus status, DateTime registrationCloseAtUtc, DateTime nowUtc)
    {
        if (status == ConferenceStatus.RegistrationOpen && nowUtc >= registrationCloseAtUtc)
        {
            return ConferenceStatus.RegistrationClosed;
        }

        return status;
    }

    public void UpdateDetails(ConferenceDetails details, DateTime nowUtc, TimeZoneInfo venueTimeZone)
    {
        if (details.RegistrationCloseAt != RegistrationCloseAt)
        {
            // Từ khi mở đăng ký, hạn chỉ đổi qua OpenRegistration / CloseRegistration (BR46).
            if (Status != ConferenceStatus.Draft)
            {
                throw new DomainException(RegistrationErrorCodes.RegistrationCloseLocked, "Use the registration actions to change the deadline.");
            }

            EnsureFutureDeadline(details.RegistrationCloseAt, nowUtc);
        }

        EnsureDeadlineBeforeStart(details.RegistrationCloseAt, venueTimeZone);
        ApplyDetails(details);
    }

    public bool IsOwnedBy(Guid userId)
    {
        return OwnerId == userId;
    }

    public int LongestFreeMinutes()
    {
        var longestMinutes = 0;
        foreach (var day in _days)
        {
            longestMinutes = Math.Max(longestMinutes, day.LongestFreeMinutes());
        }

        return longestMinutes;
    }

    // BR82: hội nghị đã kết thúc chỉ còn xem. Finished chỉ do job ghi (BR81) nên đọc trạng thái đã lưu là đủ.
    public void EnsureNotFinished()
    {
        if (Status == ConferenceStatus.Finished)
        {
            throw new DomainException(ConferenceErrorCodes.ConferenceFinished, "The conference has finished and is read-only.");
        }
    }

    public void EnsureCanDelete()
    {
        if (Status != ConferenceStatus.Draft)
        {
            throw new DomainException(ConferenceErrorCodes.ConferenceNotDraft, "Only draft conferences can be deleted.");
        }
    }

    // ---------- ĐĂNG KÝ THAM DỰ ----------
    public ConferenceStatus GetStatus(DateTime nowUtc)
    {
        return EffectiveStatus(Status, RegistrationCloseAt, nowUtc);
    }

    public bool IsAcceptingRegistrations(DateTime nowUtc)
    {
        return GetStatus(nowUtc) == ConferenceStatus.RegistrationOpen;
    }

    // Một hàm cho cả mở lần đầu (Draft), gia hạn (đang mở) và mở lại (đã đóng) — cùng một bộ điều kiện (BR45, BR46).
    public void OpenRegistration(
        DateTime registrationCloseAtUtc,
        int ticketTypeCount,
        int sessionCount,
        DateTime nowUtc,
        TimeZoneInfo venueTimeZone)
    {
        var status = GetStatus(nowUtc);
        if (status == ConferenceStatus.Scheduled || status == ConferenceStatus.Finished)
        {
            throw CreateInvalidStatusException();
        }

        if (ticketTypeCount == 0)
        {
            throw new DomainException(RegistrationErrorCodes.NoTicketTypes, "At least one ticket type is required.");
        }

        if (sessionCount == 0)
        {
            throw new DomainException(RegistrationErrorCodes.NoSessions, "At least one session is required.");
        }

        EnsureFutureDeadline(registrationCloseAtUtc, nowUtc);
        EnsureDeadlineBeforeStart(registrationCloseAtUtc, venueTimeZone);

        RegistrationCloseAt = registrationCloseAtUtc;
        Status = ConferenceStatus.RegistrationOpen;
    }

    public void CloseRegistration(DateTime nowUtc)
    {
        if (GetStatus(nowUtc) != ConferenceStatus.RegistrationOpen)
        {
            throw CreateInvalidStatusException();
        }

        Status = ConferenceStatus.RegistrationClosed;

        // Hạn = thời điểm đóng, cắt xuống tròn phút: giao diện gửi lại hạn dạng phút,
        // giữ cả giây thì lần sửa thông tin sau sẽ bị coi là đổi hạn (RegistrationCloseLocked).
        var wholeMinuteTicks = nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerMinute);
        RegistrationCloseAt = new DateTime(wholeMinuteTicks, DateTimeKind.Utc);
    }

    // ---------- XẾP LỊCH (G5) ----------
    // BR62: chạy xếp lịch khi đầu vào đã khóa (đã đóng đăng ký) hoặc khi chạy lại sau công bố.
    public void EnsureCanSchedule(DateTime nowUtc)
    {
        var status = GetStatus(nowUtc);
        if (status != ConferenceStatus.RegistrationClosed && status != ConferenceStatus.Scheduled)
        {
            throw CreateInvalidStatusException();
        }
    }

    // BR74: công bố lần đầu (RegistrationClosed) hoặc công bố lại (Scheduled).
    public void MarkScheduled(DateTime nowUtc)
    {
        EnsureCanSchedule(nowUtc);
        Status = ConferenceStatus.Scheduled;
    }

    // BR81: job định kỳ ghi lại trạng thái theo thời gian. Cần đã tải các ngày.
    // Hạn đăng ký luôn trước ngày đầu (BR22) nên hội nghị đã qua ngày cuối chắc chắn đã qua hạn.
    public void RefreshStatus(DateTime nowUtc, DateOnly today)
    {
        if (Status == ConferenceStatus.RegistrationOpen && nowUtc >= RegistrationCloseAt)
        {
            Status = ConferenceStatus.RegistrationClosed;
        }

        var canFinish = Status == ConferenceStatus.RegistrationClosed || Status == ConferenceStatus.Scheduled;
        if (canFinish && _days.Count > 0 && LastDate() < today)
        {
            Status = ConferenceStatus.Finished;
        }
    }

    // ---------- NGÀY TỔ CHỨC ----------
    public ConferenceDay? FindDay(Guid dayId)
    {
        return _days.Find(day => day.Id == dayId);
    }

    public ConferenceDay AddDay(DateOnly date, TimeRange hours, DateOnly today, TimeZoneInfo venueTimeZone)
    {
        EnsureDateNotInPast(date, today);
        EnsureDateAvailable(date, null);

        if (_days.Count >= MaxDays)
        {
            throw new DomainException(ConferenceErrorCodes.TooManyDays, "A conference can have at most 14 days.");
        }

        EnsureDeadlineBeforeStart(RegistrationCloseAt, venueTimeZone, null, date, hours);

        var day = new ConferenceDay(Id, date, hours);
        _days.Add(day);

        return day;
    }

    public void UpdateDay(Guid dayId, DateOnly date, TimeRange hours, DateOnly today, TimeZoneInfo venueTimeZone)
    {
        var day = FindDay(dayId) ?? throw new InvalidOperationException("Day must exist in the conference.");
        if (day.Date != date)
        {
            EnsureDateNotInPast(date, today);
            EnsureDateAvailable(date, dayId);
        }

        foreach (var breakSlot in day.Breaks)
        {
            if (!hours.Contains(breakSlot.Time))
            {
                throw new DomainException(ConferenceErrorCodes.BreakOutsideDay, "Day hours must contain every break.");
            }
        }

        EnsureDeadlineBeforeStart(RegistrationCloseAt, venueTimeZone, dayId, date, hours);
        day.Update(date, hours);
    }

    public void RemoveDay(Guid dayId)
    {
        var day = FindDay(dayId) ?? throw new InvalidOperationException("Day must exist in the conference.");
        if (_days.Count == 1)
        {
            throw new DomainException(ConferenceErrorCodes.LastDayRequired, "At least one conference day is required.");
        }

        _days.Remove(day);
    }

    // ---------- KHUNG NGHỈ ----------
    public BreakSlot AddBreak(Guid dayId, string name, TimeRange time)
    {
        var day = FindDay(dayId) ?? throw new InvalidOperationException("Day must exist in the conference.");
        EnsureBreakFits(day, time, null);

        return day.AddBreak(name, time);
    }

    public void UpdateBreak(Guid dayId, Guid breakId, string name, TimeRange time)
    {
        var day = FindDay(dayId) ?? throw new InvalidOperationException("Day must exist in the conference.");
        var breakSlot = day.FindBreak(breakId) ?? throw new InvalidOperationException("Break must exist in the day.");
        EnsureBreakFits(day, time, breakId);
        breakSlot.Update(name, time);
    }

    public void RemoveBreak(Guid dayId, Guid breakId)
    {
        var day = FindDay(dayId) ?? throw new InvalidOperationException("Day must exist in the conference.");
        var breakSlot = day.FindBreak(breakId) ?? throw new InvalidOperationException("Break must exist in the day.");
        day.RemoveBreak(breakSlot);
    }

    // ---------- SUẤT TRONG KHUNG NGHỈ (G6) ----------
    // Đổi mặt hàng hoặc đổi sang "tự chọn" thì giữ voucher đang có (BR94) → chỉ cần báo khi khung CHUYỂN thành
    // "gồm trong vé", lúc đó người đã duyệt mà chưa có voucher phải được cấp bù.
    public void SetBreakService(Guid dayId, Guid breakId, ServiceItem serviceItem, bool isServiceOptional)
    {
        var breakSlot = GetBreak(dayId, breakId);
        serviceItem.EnsureKind(ServiceItemKind.Consumable);

        var wasIncluded = breakSlot.IsIncludedInTicket;
        breakSlot.SetService(serviceItem.Id, isServiceOptional);
        if (breakSlot.IsIncludedInTicket && !wasIncluded)
        {
            AddDomainEvent(new BreakServiceIncluded(Id, breakSlot.Id));
        }
    }

    public void RemoveBreakService(Guid dayId, Guid breakId)
    {
        GetBreak(dayId, breakId).RemoveService();
    }

    public bool HasBreakService()
    {
        return _days.Exists(day => day.Breaks.Any(breakSlot => breakSlot.ServiceItemId is not null));
    }

    public bool UsesServiceItem(Guid serviceItemId)
    {
        return _days.Exists(day => day.Breaks.Any(breakSlot => breakSlot.ServiceItemId == serviceItemId));
    }

    // Khung có suất gồm trong vé: ai được duyệt cũng có voucher.
    public List<Guid> GetIncludedBreakIds()
    {
        var breakIds = new List<Guid>();
        foreach (var day in _days)
        {
            foreach (var breakSlot in day.Breaks)
            {
                if (breakSlot.IsIncludedInTicket)
                {
                    breakIds.Add(breakSlot.Id);
                }
            }
        }

        return breakIds;
    }

    // Khung có suất tự chọn: người tham dự chọn mới có voucher.
    public List<Guid> GetSelectableBreakIds()
    {
        var breakIds = new List<Guid>();
        foreach (var day in _days)
        {
            foreach (var breakSlot in day.Breaks)
            {
                if (breakSlot.IsSelectable)
                {
                    breakIds.Add(breakSlot.Id);
                }
            }
        }

        return breakIds;
    }

    // ---------- KIỂM BẤT BIẾN ----------
    private static void EnsureBreakFits(ConferenceDay day, TimeRange time, Guid? excludedBreakId)
    {
        if (!day.Hours.Contains(time))
        {
            throw new DomainException(ConferenceErrorCodes.BreakOutsideDay, "Break must be inside the day hours.");
        }

        foreach (var breakSlot in day.Breaks)
        {
            if (breakSlot.Id != excludedBreakId && breakSlot.Time.Overlaps(time))
            {
                throw new DomainException(ConferenceErrorCodes.BreakOverlap, "Breaks must not overlap.");
            }
        }
    }

    private static void EnsureDateNotInPast(DateOnly date, DateOnly today)
    {
        if (date < today)
        {
            throw new DomainException(ConferenceErrorCodes.DayInPast, "New conference dates cannot be in the past.");
        }
    }

    private static DomainException CreateInvalidStatusException()
    {
        return new DomainException(RegistrationErrorCodes.InvalidConferenceStatus, "The conference status does not allow this action.");
    }

    // Helper của Create, UpdateDetails, OpenRegistration (cùng lớp): Hạn đăng ký vừa đặt phải ở tương lai.
    private static void EnsureFutureDeadline(DateTime deadlineUtc, DateTime nowUtc)
    {
        if (deadlineUtc <= nowUtc)
        {
            throw new DomainException(ConferenceErrorCodes.RegistrationCloseInPast, "Registration deadline must be in the future.");
        }
    }

    private static string? TrimOrNull(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    // Helper của SetBreakService, RemoveBreakService (cùng lớp): handler đã kiểm ngày và khung nghỉ có thật.
    private BreakSlot GetBreak(Guid dayId, Guid breakId)
    {
        var day = FindDay(dayId) ?? throw new InvalidOperationException("Day must exist in the conference.");
        return day.FindBreak(breakId) ?? throw new InvalidOperationException("Break must exist in the day.");
    }

    private void ApplyDetails(ConferenceDetails details)
    {
        NameVi = details.NameVi.Trim();
        NameEn = details.NameEn.Trim();
        DescriptionVi = TrimOrNull(details.DescriptionVi);
        DescriptionEn = TrimOrNull(details.DescriptionEn);
        Venue = details.Venue.Trim();
        RegistrationCloseAt = details.RegistrationCloseAt;
        RequireApproval = details.RequireApproval;
    }

    /*
        Hạn đăng ký phải trước hoặc đúng giờ bắt đầu của ngày sớm nhất.

        Khi đổi lịch thì sẽ có những ngày bị thay thế hoặc di chuyển, nên có những ngày đề xuất mới.
        Cần kiểm tra phép đổi hợp lệ không với các ngày đề xuất đó
    */
    private void EnsureDeadlineBeforeStart(
        DateTime deadlineUtc,
        TimeZoneInfo venueTimeZone,
        Guid? replacedDayId = null,
        DateOnly? proposedDate = null,
        TimeRange? proposedHours = null)
    {
        var firstStart = DateTime.MaxValue;
        foreach (var day in _days)
        {
            if (day.Id == replacedDayId)
            {
                continue;
            }

            var localStart = day.Date.ToDateTime(day.Hours.Start);
            if (localStart < firstStart)
            {
                firstStart = localStart;
            }
        }

        if (proposedDate.HasValue && proposedHours is not null)
        {
            var proposedStart = proposedDate.Value.ToDateTime(proposedHours.Start);
            if (proposedStart < firstStart)
            {
                firstStart = proposedStart;
            }
        }

        var firstStartUtc = TimeZoneInfo.ConvertTimeToUtc(firstStart, venueTimeZone);
        if (deadlineUtc > firstStartUtc)
        {
            throw new DomainException(ConferenceErrorCodes.RegistrationCloseAfterStart, "Registration must close by the first day start.");
        }
    }

    private void EnsureDateAvailable(DateOnly date, Guid? excludeDayId)
    {
        foreach (var day in _days)
        {
            if (day.Id != excludeDayId && day.Date == date)
            {
                throw new DomainException(ConferenceErrorCodes.DayDateTaken, "The conference already has this date.");
            }
        }
    }

    private DateOnly LastDate()
    {
        var lastDate = DateOnly.MinValue;
        foreach (var day in _days)
        {
            if (day.Date > lastDate)
            {
                lastDate = day.Date;
            }
        }

        return lastDate;
    }
}
