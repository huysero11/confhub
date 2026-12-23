using ConfHub.Domain.Common;
using ConfHub.Domain.Schedules;
using ConfHub.Domain.Sessions;
using ConfHub.Scheduling.Problem;
using ConfHub.Scheduling.Solution;
using LibraryAvailability = ConfHub.Scheduling.Problem.SpeakerAvailability;

namespace ConfHub.Application.Schedules;

// Cầu nối CSDL ↔ thư viện ConfHub.Scheduling (PROJECT.md 6.6 ý 7): thư viện dùng mã số nguyên và phút trong ngày,
// hệ thống dùng Guid và TimeOnly. Lớp này dựng bài toán từ dữ liệu hội nghị và giữ bảng ánh xạ hai chiều
// để đổi kết quả về lại (mã phiên / phòng = vị trí trong danh sách, ngày = DayIndex của thư viện).
public sealed class SchedulingModel
{
    private readonly List<Guid> _sessionIds = [];
    private readonly Dictionary<Guid, int> _sessionNumbers = [];
    private readonly List<Guid> _roomIds = [];
    private readonly Dictionary<Guid, int> _roomNumbers = [];
    private readonly List<Guid> _dayIds = [];
    private readonly Dictionary<Guid, int> _dayIndexes = [];

    // (DayIndex, phút bắt đầu) → chỉ số mốc trong Timeline. Mốc chạm khung nghỉ không có ở đây.
    private readonly Dictionary<(int DayIndex, int StartMinute), int> _slotIndexes = [];

    private SchedulingModel()
    {
    }

    // Null khi hội nghị chưa có phòng hoặc chưa có phiên — thư viện không dựng được bài toán rỗng.
    public SchedulingProblem? Problem { get; private set; }

    public IReadOnlyList<InterestEntry> InterestEntries { get; private set; } = [];

    // ---------- DỰNG BÀI TOÁN (BR63) ----------
    // Đổi SchedulingInput (Guid, TimeOnly) sang bài toán của thư viện (số nguyên, phút) và ghi lại bảng
    // ánh xạ để đổi ngược. Bảng so sánh từng trường hệ thống / thư viện: docs/design/scheduling-model.md
    public static SchedulingModel Build(SchedulingInput input)
    {
        var model = new SchedulingModel();

        // Ngày: cửa sổ làm việc + khung nghỉ, tính bằng phút trong ngày.
        var schedulingDays = new List<SchedulingDay>();
        foreach (var day in input.Days)
        {
            var breaks = new List<TimeInterval>();
            foreach (var breakSlot in day.Breaks)
            {
                breaks.Add(new TimeInterval(ToMinute(breakSlot.Time.Start), ToMinute(breakSlot.Time.End)));
            }

            model._dayIndexes[day.Id] = model._dayIds.Count;
            model._dayIds.Add(day.Id);
            schedulingDays.Add(new SchedulingDay(ToMinute(day.Hours.Start), ToMinute(day.Hours.End), breaks));
        }

        var schedulingRooms = new List<SchedulingRoom>();
        foreach (var room in input.Rooms)
        {
            var roomNumber = model._roomIds.Count;
            model._roomNumbers[room.Id] = roomNumber;
            model._roomIds.Add(room.Id);
            schedulingRooms.Add(new SchedulingRoom(roomNumber, room.Name, room.Capacity));
        }

        // Phiên: chỉ diễn giả đã nhận lời mới ràng buộc giờ (H1, H5).
        var speakerNumbers = new Dictionary<Guid, int>();
        var schedulingSessions = new List<SchedulingSession>();
        foreach (var session in input.Sessions)
        {
            var sessionNumber = model._sessionIds.Count;
            model._sessionNumbers[session.Id] = sessionNumber;
            model._sessionIds.Add(session.Id);
            schedulingSessions.Add(new SchedulingSession(
                sessionNumber,
                session.TitleVi,
                session.DurationMinutes,
                AcceptedSpeakerNumbers(session, speakerNumbers),
                session.ExpectedSize));
        }

        // Giờ rảnh chỉ cần của các diễn giả đã nhận lời; người khác không ràng buộc phiên nào.
        var libraryAvailabilities = new List<LibraryAvailability>();
        foreach (var availability in input.Availabilities)
        {
            if (speakerNumbers.TryGetValue(availability.SpeakerId, out var speakerNumber)
                && model._dayIndexes.TryGetValue(availability.ConferenceDayId, out var dayIndex))
            {
                libraryAvailabilities.Add(new LibraryAvailability(
                    speakerNumber,
                    dayIndex,
                    ToMinute(availability.Time.Start),
                    ToMinute(availability.Time.End)));
            }
        }

        // Mỗi đăng ký Approved là một "người" của ma trận W.
        var attendeeNumbers = new Dictionary<Guid, int>();
        var interestEntries = new List<InterestEntry>();
        foreach (var interestPair in input.InterestPairs)
        {
            if (!model._sessionNumbers.TryGetValue(interestPair.SessionId, out var sessionNumber))
            {
                continue;
            }

            if (!attendeeNumbers.TryGetValue(interestPair.RegistrationId, out var attendeeNumber))
            {
                attendeeNumber = attendeeNumbers.Count;
                attendeeNumbers[interestPair.RegistrationId] = attendeeNumber;
            }

            interestEntries.Add(new InterestEntry(attendeeNumber, sessionNumber));
        }

        model.InterestEntries = interestEntries;
        if (schedulingRooms.Count > 0 && schedulingSessions.Count > 0)
        {
            // Mọi giờ trong hệ thống là bội số 15 phút (BR18) → bước mốc của thư viện cũng 15 phút.
            model.Problem = new SchedulingProblem(
                schedulingSessions,
                schedulingRooms,
                schedulingDays,
                libraryAvailabilities,
                interestEntries,
                TimeRange.StepMinutes);
            foreach (var slot in model.Problem.Timeline.Slots)
            {
                model._slotIndexes[(slot.DayIndex, slot.StartMinute)] = slot.Index;
            }
        }

        return model;
    }

    // Phút trong ngày của thư viện → giờ (480 → 08:00).
    public static TimeOnly ToTime(int minute)
    {
        return TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minute));
    }

    // ---------- ĐỔI MÃ ----------
    public bool TryGetSessionNumber(Guid sessionId, out int sessionNumber)
    {
        return _sessionNumbers.TryGetValue(sessionId, out sessionNumber);
    }

    public Guid GetSessionId(int sessionNumber)
    {
        return _sessionIds[sessionNumber];
    }

    public bool TryGetRoomNumber(Guid roomId, out int roomNumber)
    {
        return _roomNumbers.TryGetValue(roomId, out roomNumber);
    }

    public Guid GetRoomId(int roomNumber)
    {
        return _roomIds[roomNumber];
    }

    public Guid GetDayId(int dayIndex)
    {
        return _dayIds[dayIndex];
    }

    // (ngày, giờ bắt đầu) → mốc của bài toán; null khi không phải mốc (ngày đã xóa, ngoài giờ ngày, trong khung nghỉ).
    public int? FindSlotIndex(Guid conferenceDayId, TimeOnly startTime)
    {
        if (!_dayIndexes.TryGetValue(conferenceDayId, out var dayIndex))
        {
            return null;
        }

        if (_slotIndexes.TryGetValue((dayIndex, ToMinute(startTime)), out var slotIndex))
        {
            return slotIndex;
        }

        return null;
    }

    // ---------- DỰNG LỊCH CỦA THƯ VIỆN TỪ VỊ TRÍ ĐÃ LƯU ----------
    // Vị trí không còn là mốc của bài toán (đổi giờ ngày, thêm khung nghỉ) không đưa vào lịch mà trả trong
    // OutsideSessionIds để bên gọi báo vi phạm H5.
    public (Schedule Schedule, List<Guid> OutsideSessionIds) ToSchedule(IEnumerable<ScheduleItem> items)
    {
        var schedule = new Schedule();
        var outsideSessionIds = new List<Guid>();
        foreach (var item in items)
        {
            if (!item.IsPlaced || !_sessionNumbers.TryGetValue(item.SessionId, out var sessionNumber))
            {
                continue;
            }

            var slotIndex = FindSlotIndex(item.ConferenceDayId!.Value, item.StartTime!.Value);
            if (slotIndex is null || !_roomNumbers.TryGetValue(item.RoomId!.Value, out var roomNumber))
            {
                outsideSessionIds.Add(item.SessionId);
                continue;
            }

            schedule.Place(sessionNumber, slotIndex.Value, roomNumber);
        }

        return (schedule, outsideSessionIds);
    }

    // ---------- ĐỔI KẾT QUẢ VỀ VỊ TRÍ ----------
    // Mọi phiên của bài toán đều có một dòng: đã xếp (ngày, giờ, phòng) hoặc chưa xếp kèm lý do (BR67).
    // lockedSessionNumbers: phiên giữ cờ ghim ở bản mới (xếp lại — BR79); chạy mới không có ghim.
    public List<ScheduleItemInput> ToItems(SchedulingResult result, IReadOnlySet<int>? lockedSessionNumbers = null)
    {
        var problem = Problem ?? throw new InvalidOperationException("The model has no scheduling problem.");
        var unplacedBySession = new Dictionary<int, UnplacedSession>();
        foreach (var unplaced in result.UnplacedSessions)
        {
            unplacedBySession[unplaced.SessionId] = unplaced;
        }

        var items = new List<ScheduleItemInput>();
        for (var sessionNumber = 0; sessionNumber < _sessionIds.Count; sessionNumber++)
        {
            var sessionId = _sessionIds[sessionNumber];
            if (result.Schedule.TryGetPlacement(sessionNumber, out var placement) && placement.RoomId.HasValue)
            {
                var slot = problem.Timeline.Slots[placement.SlotIndex];
                var startTime = ToTime(slot.StartMinute);
                var isLocked = lockedSessionNumbers is not null && lockedSessionNumbers.Contains(sessionNumber);
                items.Add(new ScheduleItemInput(sessionId, _dayIds[slot.DayIndex], startTime, _roomIds[placement.RoomId.Value], null, isLocked));
                continue;
            }

            string? reason = null;
            if (unplacedBySession.TryGetValue(sessionNumber, out var unplacedSession))
            {
                reason = UnplacedReasons.FromBlockedSlotCountByCode(unplacedSession.BlockedSlotCountByCode);
            }

            items.Add(new ScheduleItemInput(sessionId, null, null, null, reason));
        }

        return items;
    }

    // ---------- HELPER ----------
    private static int ToMinute(TimeOnly time)
    {
        return (time.Hour * 60) + time.Minute;
    }

    // Helper của Build (cùng lớp): đánh số diễn giả theo lần gặp đầu tiên, dùng chung cho mọi phiên.
    private static List<int> AcceptedSpeakerNumbers(Session session, Dictionary<Guid, int> speakerNumbers)
    {
        var numbers = new List<int>();
        foreach (var sessionSpeaker in session.SessionSpeakers)
        {
            if (sessionSpeaker.InvitationStatus != InvitationStatus.Accepted)
            {
                continue;
            }

            if (!speakerNumbers.TryGetValue(sessionSpeaker.SpeakerId, out var speakerNumber))
            {
                speakerNumber = speakerNumbers.Count;
                speakerNumbers[sessionSpeaker.SpeakerId] = speakerNumber;
            }

            numbers.Add(speakerNumber);
        }

        return numbers;
    }
}
