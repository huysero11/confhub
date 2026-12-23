# SchedulingModel.Build — so sánh dữ liệu hệ thống và thư viện

> Tài liệu để Huy học và bảo vệ. Cài đặt: `be/src/ConfHub.Application/Schedules/
> SchedulingModel.cs` (hàm `Build`), đầu vào `SchedulingInput.cs`, kiểu của thư viện:
> `be/src/ConfHub.Scheduling/Problem/`. Bối cảnh: job `ExecuteScheduleRunCommandHandler`
> gọi `SchedulingInputLoader` → `SchedulingModel.Build` → thuật toán → `ToItems`.

Thư viện `ConfHub.Scheduling` không biết Guid, `TimeOnly` hay entity EF. Nó chỉ dùng
**số nguyên** và **phút trong ngày**. `Build` dịch dữ liệu hệ thống sang kiểu của thư viện
và giữ lại bảng ánh xạ để `ToItems` / `ToSchedule` dịch ngược.

## 1. Tổng quan: kiểu nào ứng với kiểu nào

| Dữ liệu           | Hệ thống                     | Thư viện              |
|-------------------|------------------------------|-----------------------|
| Phiên             | `Session` + `SessionSpeaker` | `SchedulingSession`   |
| Phòng             | `RoomResponse`               | `SchedulingRoom`      |
| Ngày              | `ConferenceDay`              | `SchedulingDay`       |
| Khung nghỉ        | `BreakSlot`                  | `TimeInterval`        |
| Giờ rảnh diễn giả | `SpeakerAvailability`        | `SpeakerAvailability` |
| Người quan tâm    | `InterestPair`               | `InterestEntry`       |
| Mốc thời gian     | (không có)                   | `Timeline.Slots`      |

- Giờ rảnh: hai kiểu **cùng tên** khác namespace. Trong `SchedulingModel.cs` kiểu của
  thư viện được đặt bí danh `LibraryAvailability` để không nhầm.
- Mốc thời gian chỉ có ở thư viện, xem mục 7.

## 2. Phiên

| Hệ thống (CSDL / Application) | Thư viện (ConfHub.Scheduling) |
|-------------------------------|-------------------------------|
| `Id` (Guid)                   | `Id` (int)                    |
| `TitleVi`, `TitleEn`          | `Name`                        |
| `DurationMinutes`             | `DurationMinutes`             |
| `SessionSpeakers`             | `SpeakerIds` (List<int>)      |
| `ExpectedSize` (int?)         | `ExpectedSize` (int?)         |
| `ConferenceId`, `TrackId`     | (không có)                    |
| `AbstractVi`, `AbstractEn`    | (không có)                    |

- `Id`: số thứ tự = vị trí của phiên trong `input.Sessions` (thứ tự tạo).
- `Name`: chỉ lấy `TitleVi`, không lấy `TitleEn`.
- `SpeakerIds`: chỉ diễn giả có `InvitationStatus.Accepted`, đánh số theo lần gặp đầu
  tiên và dùng chung cho mọi phiên (`AcceptedSpeakerNumbers`). Cùng một người ở hai
  phiên thì cùng một số, nhờ vậy thuật toán mới phát hiện trùng giờ (H1).
- `ExpectedSize`: giữ nguyên; null thì thư viện ước lượng từ số người quan tâm.
- Các trường còn lại không ảnh hưởng việc xếp nên không đưa sang.

## 3. Phòng

| Hệ thống (CSDL / Application) | Thư viện (ConfHub.Scheduling) |
|-------------------------------|-------------------------------|
| `Id` (Guid)                   | `Id` (int)                    |
| `Name`                        | `Name`                        |
| `Capacity`                    | `Capacity`                    |

Phòng đổi ít nhất: chỉ Guid thành số (vị trí trong `input.Rooms`).

## 4. Ngày và khung nghỉ

| Hệ thống (CSDL / Application) | Thư viện (ConfHub.Scheduling) |
|-------------------------------|-------------------------------|
| `ConferenceDay.Id` (Guid)     | `dayIndex` (int)              |
| `Date` (DateOnly)             | (không có)                    |
| `Hours.Start` (TimeOnly)      | `StartMinute` (int)           |
| `Hours.End` (TimeOnly)        | `EndMinute` (int)             |
| `Breaks` (List<BreakSlot>)    | `Breaks` (List<TimeInterval>) |
| `BreakSlot.Time.Start`        | `TimeInterval.StartMinute`    |
| `BreakSlot.Time.End`          | `TimeInterval.EndMinute`      |
| `BreakSlot.Name`              | (không có)                    |

- `dayIndex`: vị trí của ngày trong `input.Days` (đã sắp theo ngày tháng). `SchedulingDay`
  không có trường `Id`, thư viện chỉ biết "ngày thứ mấy", không biết ngày tháng.
- Giờ đổi sang phút trong ngày bằng `ToMinute`: 08:00 thành 480.

## 5. Giờ rảnh của diễn giả

| Hệ thống (CSDL / Application) | Thư viện (ConfHub.Scheduling) |
|-------------------------------|-------------------------------|
| `SpeakerId` (Guid)            | `SpeakerId` (int)             |
| `ConferenceDayId` (Guid)      | `DayIndex` (int)              |
| `Time.Start` (TimeOnly)       | `StartMinute` (int)           |
| `Time.End` (TimeOnly)         | `EndMinute` (int)             |

- `SpeakerId` đổi theo số đã đánh ở mục 2. Bản ghi của diễn giả **chưa được đánh số**
  (không nhận lời phiên nào) bị bỏ.
- `DayIndex` tra từ `_dayIndexes`. Bản ghi của ngày không có trong bài toán bị bỏ.

## 6. Người quan tâm

| Hệ thống (CSDL / Application) | Thư viện (ConfHub.Scheduling) |
|-------------------------------|-------------------------------|
| `RegistrationId` (Guid)       | `AttendeeId` (int)            |
| `SessionId` (Guid)            | `SessionId` (int)             |

- `AttendeeId`: số đánh khi gặp `RegistrationId` lần đầu. Một đăng ký quan tâm nhiều phiên
  thì cùng `AttendeeId` ở nhiều dòng.
- `SessionId` tra từ `_sessionNumbers`; cặp có phiên không còn trong bài toán bị bỏ.
- `InterestPair` đã lọc sẵn ở loader (`ApprovedInterestPairsSpec`): chỉ đăng ký
  **Approved**.

## 7. Thời gian và mốc

| Hệ thống (CSDL / Application)   | Thư viện (ConfHub.Scheduling) |
|---------------------------------|-------------------------------|
| `StartTime` (TimeOnly)          | `SlotIndex` (int)             |
| `ConferenceDayId` + `StartTime` | `Timeline.Slots[SlotIndex]`   |
| (không có khái niệm mốc)        | `StepMinutes` = 15            |

- Mốc cách nhau 15 phút (`TimeRange.StepMinutes`, BR18). Mỗi mốc có `Index`,
  `DayIndex`, `StartMinute`.
- `_slotIndexes[(dayIndex, phút)]` đổi (ngày, giờ) thành chỉ số mốc. Mốc chạm khung nghỉ
  không có trong bảng này nên `FindSlotIndex` trả `null`.
- Ví dụ: "ngày 2, 09:30" trong CSDL là "mốc số 14" trong thư viện (số minh họa).

## 8. Ba kiểu chuyển đổi

| Kiểu                      | Áp dụng cho                                             |
|---------------------------|---------------------------------------------------------|
| Đánh số Guid thành int    | phiên, phòng, ngày, diễn giả, người quan tâm            |
| Đổi đơn vị giờ thành phút | giờ ngày, khung nghỉ, giờ rảnh, giờ bắt đầu             |
| Lọc và bỏ bớt trường      | diễn giả Accepted, `TitleVi`, `Date`, `Name` khung nghỉ |

Số được đánh theo thứ tự xuất hiện trong danh sách đầu vào. Số của diễn giả và người
quan tâm chỉ có nghĩa trong một lần chạy, không lưu xuống CSDL.

## 9. Chiều ngược lại (kết quả về hệ thống)

| Thư viện (kết quả) | Hệ thống (ScheduleItemInput) | Hàm               |
|--------------------|------------------------------|-------------------|
| `sessionNumber`    | `SessionId` (Guid)           | `GetSessionId`    |
| `slot.DayIndex`    | `ConferenceDayId` (Guid)     | `GetDayId`        |
| `slot.StartMinute` | `StartTime` (TimeOnly)       | `ToTime`          |
| `RoomId` (int)     | `RoomId` (Guid)              | `GetRoomId`       |
| `UnplacedSession`  | `UnplacedReason` (JSON)      | `UnplacedReasons` |

- `ToItems` tạo đúng một dòng cho mỗi phiên; phiên chưa xếp có ngày, giờ, phòng là null
  kèm lý do dạng `{"H1":6,"H5":30}` (BR67).
- `ToSchedule` đi chiều ngược lại (vị trí đã lưu thành `Schedule` của thư viện); vị trí
  không còn là mốc của bài toán thì không đưa vào lịch mà trả trong `OutsideSessionIds`.

## 10. Cách debug

Đặt breakpoint ở `return model;` cuối `Build`. Trong Watch gõ `input.Sessions[0]` và
`model.Problem.Sessions[0]` để so hai bên cho cùng một phiên. Xem `SpeakerIds` so với
`session.SessionSpeakers` để thấy diễn giả nào bị lọc vì chưa nhận lời.
