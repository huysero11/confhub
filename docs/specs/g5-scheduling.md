# G5 — Xếp lịch: đặc tả UC15–UC19 (D10)

> Chốt thiết kế nhóm G5 trước khi code T5.x.
> Nguồn: `docs/design/use-cases.md`, `docs/design/erd.md` mục 4, `docs/design/scenario.md` B11–B13, B17,
> PROJECT.md mục 6 (thuật toán, quyết định T2.1–T2.6), `docs/specs/g3-conference.md` (BR16–BR40),
> `docs/specs/g4-registration.md` (BR41–BR61, mục 14 — phần để dành cho G5).
> Biểu đồ: `docs/diagrams/g5-*.puml` · Giao diện: `docs/ui/g5-scheduling.html`.

## 1. Phạm vi

| UC   | Tên                                        | Tác nhân      | Task (đề xuất)   |
|------|--------------------------------------------|---------------|------------------|
| UC15 | Chạy xếp lịch tự động                      | Ban tổ chức   | T5.1, T5.2       |
| UC16 | Xem và chỉnh sửa lịch đề xuất              | Ban tổ chức   | T5.1, T5.5, T5.2 |
| UC17 | Công bố chương trình                       | Ban tổ chức   | T5.5, T5.2       |
| UC18 | Xem lịch trình cá nhân, cảnh báo trùng giờ | Người tham dự | T5.3             |
| UC19 | Xếp lịch lại khi có biến động              | Ban tổ chức   | T5.4, T5.2       |

**Luồng con:**
- UC15: chọn phương pháp, trọng số (tùy chọn nâng cao) · chạy nền · xem kết quả (chỉ số, phiên chưa xếp kèm lý do) ·
  so sánh các bản · xóa bản nháp.
- UC16: xem lưới theo ngày (giờ × phòng, màu track) · kéo thả / chọn ngày, giờ, phòng · bỏ xếp · ghim / bỏ ghim ·
  kiểm ràng buộc tức thời (ô đỏ / xanh khi kéo, viền đỏ phiên vi phạm) · chỉ số tính lại sau mỗi thay đổi.
- UC17: kiểm điều kiện · công bố · email cho người tham dự và diễn giả.
- UC18: xem các phiên quan tâm theo ngày, giờ, phòng · cảnh báo trùng giờ · bỏ / thêm phiên quan tâm sau khi công bố.
- UC19: chọn bản gốc + phiên ghim · xếp lại hạn chế xáo trộn · xem phiên bị dời · công bố lại.

- **Thuộc G5 nhưng không phải UC riêng** (G4 mục 14 để lại):
  - Job nền ghi trạng thái hội nghị: đóng đăng ký khi tới hạn (BR42), sang `Finished` khi qua ngày cuối (BR81).
  - `Finished` chỉ còn xem (BR19 của G3, nay mới cài — BR82).
  - Chương trình công khai có ngày, giờ, phòng (BR77); diễn giả thấy giờ trình bày (BR85).
  - Dữ liệu G3 đổi sau khi đã có lịch (BR78).
- **Ngoài G5:**
  - Tính lại đơn hàng dịch vụ khi lịch đổi (consumer `ScheduleChangedMessage` ở G6 — T6.4).
  - Thông báo trong ứng dụng, báo người quan tâm khi phiên bị hủy (G9 — UC43).
  - Check-in phòng, cảnh báo sắp đầy theo lịch đã công bố (G7 — UC32).
  - Ước lượng khi chưa có dữ liệu quan tâm (AI-4, PROJECT mục 5) — G5 chạy với W rỗng (mục 15).

## 2. Dữ liệu

2 bảng mới (`erd.md` mục 4) — hết 17 bảng P1.

| Bảng            | Cột dùng ở G5                                                    | Task |
|-----------------|------------------------------------------------------------------|------|
| ScheduleVersion | ConferenceId, Number, BaseVersionId, Method, ConflictWeight,     | T5.1 |
|                 | LoadWeight, WasteWeight, Status, PublishedAt, DurationMs,        |      |
|                 | ConflictCount, LoadStdDev, WastedSeats, Objective                |      |
| ScheduleItem    | VersionId, SessionId, ConferenceDayId, StartTime, RoomId,        | T5.1 |
|                 | IsLocked, UnplacedReason                                         |      |

**Thay đổi so với `erd.md`:**
- `ScheduleItem.StartAt` (thời điểm) → **`ConferenceDayId` + `StartTime`** (giờ địa phương): vị trí đi theo ngày khi
  BTC đổi ngày tháng của một ngày (BR78), khớp cách lưu giờ của G3 (ngày, khung nghỉ, giờ rảnh đều là giờ địa
  phương). `ConferenceDayId`, `StartTime`, `RoomId` cùng null (chưa xếp) hoặc cùng có giá trị.
- `UnscheduledReason` (chuỗi tự do) → **`UnplacedReason`**: chuỗi JSON mã → số mốc bị chặn, vd `{"H1":6,"H5":30}`
  (từ `UnplacedSession.BlockedSlotCountByCode` của thư viện), hoặc `{"RoomRemoved":1}` / `{"DayRemoved":1}` (BR78);
  null khi đã xếp hoặc BTC tự bỏ ra. Giao diện dịch theo mã (song ngữ).
- Thêm **`ScheduleVersion.Number`** — số thứ tự bản trong hội nghị (Bản 1, 2…), unique (ConferenceId, Number);
  xóa bản nháp không đánh số lại.
- Thêm **`ScheduleVersion.Method`** — `LocalSearch` (M3) · `Restart` (M3R) · `Annealing` (M4) · `Reschedule`
  (UC19): cùng 3 trọng số phục vụ so sánh / phân tích độ nhạy trên dữ liệu thật (T11.1).
- Thêm **`ScheduleVersion.PublishedAt`** — lúc công bố (null khi chưa).
- Hai chỉ mục unique có lọc: mỗi hội nghị tối đa **1 bản `Published`** và **1 bản `Running`**.
- `ConflictCount`, `LoadStdDev`, `WastedSeats`, `Objective` lưu số **lúc lưu gần nhất** (sau lần chạy hoặc lần chỉnh
  tay gần nhất) để so sánh các bản; số trên lưới luôn tính lại theo dữ liệu hiện tại (BR68).
- Không lưu: số phiên đã xếp, số phiên bị dời (D), vi phạm — đếm / tính khi đọc (nguyên tắc ERD).
- Xóa theo: xóa bản → CSDL xóa vị trí của bản; xóa phiên → CSDL xóa vị trí của phiên ở mọi bản (BR78).
  `ScheduleVersions.ConferenceId` NO ACTION — SQL Server không cho hai đường xóa theo từ `Conferences` (qua
  `Sessions` và qua `ScheduleVersions`); hội nghị có bản lịch không còn `Draft` nên không xóa được (BR24). Phòng,
  ngày: NO ACTION — handler chuyển vị trí về chưa xếp trước khi xóa (BR78). `BaseVersionId` NO ACTION — xóa bản làm
  gốc thì handler đặt null ở bản con (mất liên kết gốc).

**Trạng thái bản lịch** (`ScheduleVersion.Status`, `g5-trang-thai-ban-lich.puml`):

| Từ          | Sự kiện                                | Sang         | Ai làm   |
|-------------|----------------------------------------|--------------|----------|
| (mới)       | Chạy xếp lịch (UC15) / xếp lại (UC19)  | `Running`    | BTC      |
| `Running`   | Thuật toán chạy xong                   | `Draft`      | Job      |
| `Running`   | Lỗi, hoặc quá 10 phút chưa xong (BR65) | `Failed`     | Job      |
| `Draft`     | Chỉnh tay (UC16)                       | `Draft`      | BTC      |
| `Draft`     | Công bố (UC17)                         | `Published`  | BTC      |
| `Published` | Bản khác được công bố                  | `Superseded` | Hệ thống |
| `Draft`     | Xóa                                    | (xóa hẳn)    | BTC      |
| `Failed`    | Xóa                                    | (xóa hẳn)    | BTC      |

- `Published`, `Superseded` không sửa, không xóa (lịch sử chương trình đã gửi người tham dự).

**Trạng thái hội nghị — phần G5** (`g5-trang-thai-hoi-nghi.puml`, nối tiếp G3 mục 2, G4 mục 2):

| Từ                   | Sự kiện                                 | Sang                 | Ai làm |
|----------------------|-----------------------------------------|----------------------|--------|
| `RegistrationOpen`   | Tới hạn đăng ký — job ghi lại (BR81)    | `RegistrationClosed` | Job    |
| `RegistrationClosed` | Công bố lần đầu (UC17)                  | `Scheduled`          | BTC    |
| `Scheduled`          | Công bố lại sau xếp lại (UC19)          | `Scheduled`          | BTC    |
| `RegistrationClosed` | Qua ngày cuối, chưa từng công bố (BR81) | `Finished`           | Job    |
| `Scheduled`          | Qua ngày cuối (BR81)                    | `Finished`           | Job    |

- `RegistrationOpen` → `RegistrationClosed` vẫn tính khi đọc (BR42) nên job trễ không làm sai; `Finished` chỉ do job
  ghi (trễ tối đa 1 phút — cần ngày cuối của hội nghị, không có sẵn ở mọi chỗ đọc trạng thái).

## 3. Quy tắc nghiệp vụ

Đánh số tiếp G4 (BR41–BR61). BR16 (quyền + chủ sở hữu), BR17 (song ngữ), BR19 (`Finished` chỉ xem — nay cài,
BR82) áp cho mọi thao tác của BTC trong nhóm này.

**Chạy xếp lịch (UC15)**
- **BR62 — Khi nào chạy được:**
  - Hội nghị có trạng thái hiệu lực `RegistrationClosed` (đầu vào đã khóa — BR55) hoặc `Scheduled` (BR80); khác →
    422 `InvalidConferenceStatus`.
  - Có ≥ 1 phòng (`NoRooms`) và ≥ 1 phiên (`NoSessions`); hội nghị luôn có ≥ 1 ngày (G3).
  - Mỗi hội nghị mỗi lúc một lần chạy: đang có bản `Running` → 409 `ScheduleRunInProgress`.
  - Tối đa **10 bản nháp** (`Draft` + `Failed`) mỗi hội nghị → 422 `TooManyDrafts`; BTC xóa bớt bản cũ.
- **BR63 — Dựng bài toán** từ dữ liệu hiện tại (PROJECT 6.6):
  - Ngày + khung nghỉ → tập mốc bắt đầu bước 15 phút (H5: không qua khung nghỉ, không qua ranh giới ngày).
  - Phòng + sức chứa (H3, H4). Phiên + thời lượng.
  - Diễn giả của phiên = lời mời `Accepted` (H1). Phiên chưa ai nhận lời vẫn được xếp (không ràng buộc diễn giả);
    danh sách phiên vẫn hiện cảnh báo `NoAcceptedSpeaker` (BR30).
  - Giờ rảnh (H5): diễn giả chưa khai = rảnh mọi lúc; đã khai thì chỉ các khoảng đã khai (ngày "Không tham gia"
    = không rảnh).
  - Quan tâm: chỉ của đăng ký `Approved` (BR56) → ma trận W.
  - Quy mô phiên (H4, S) = `ExpectedSize` nếu BTC nhập, không thì số người đã duyệt quan tâm phiên đó.
  - Mã Guid ánh xạ sang số nguyên khi gọi thư viện `ConfHub.Scheduling`, đổi ngược khi lưu (PROJECT 6.6 ý 7).
- **BR64 — Phương pháp, trọng số:**
  - Mặc định **M4** (tham lam → luyện kim → leo đồi): trên dữ liệu sinh, xung đột ngang M3R mà nhanh ~3 lần
    (PROJECT 6.10 ý 8).
  - "Tùy chọn nâng cao" cho chọn M3 / M3R / M4 và trọng số w₁ (xung đột), w₂ (cân bằng tải), w₃ (sức chứa):
    mỗi số 0–1, tổng bằng 1 (sai → 400 `Validation`); mặc định 0,7 / 0,2 / 0,1.
  - Seed cố định: cùng dữ liệu, cùng tùy chọn → cùng lịch (lặp lại được khi bảo vệ / viết báo cáo).
- **BR65 — Chạy nền:**
  - Bấm chạy → tạo bản `Running` (số mới, ghi phương pháp + trọng số) → job Hangfire chạy thuật toán → lưu vị trí
    từng phiên + chỉ số, bản sang `Draft`. Giao diện hỏi trạng thái mỗi 2 giây.
  - Lỗi → `Failed`; chi tiết lỗi chỉ ghi log (Seq), giao diện báo "Chạy xếp lịch lỗi — thử lại". Job không tự thử
    lại (chạy lại là việc của BTC).
  - Bản `Running` quá **10 phút** coi như `Failed` (máy chủ khởi động lại giữa chừng) — tính khi đọc, như BR42.
- **BR66 — Bản lịch:** mỗi lần chạy / xếp lại tạo **bản mới**, không ghi đè bản cũ (so sánh được các lần chạy).
  Bản nháp, bản lỗi xóa được; bản đã / từng công bố giữ làm lịch sử.
- **BR67 — Phiên chưa xếp:**
  - Thuật toán không đặt được → lưu lý do theo mã + số mốc bị chặn; giao diện nêu lý do chính (mã chặn nhiều mốc
    nhất) và chi tiết: H1 "trùng giờ phiên khác của cùng diễn giả", H2 "hết phòng trống", H4 "không phòng nào đủ
    chỗ", H5 "diễn giả không rảnh / không có khoảng liền đủ dài".
  - Phiên thêm sau lần chạy (chưa có dòng trong bản) hiện ở cột chưa xếp với nhãn "Phiên mới".
- **BR68 — Kiểm lại khi đọc:**
  - Mỗi lần BTC mở một bản lịch, hệ thống dựng lại bài toán từ dữ liệu hiện tại (BR63) và kiểm lại H1–H5, tính
    lại C, B, S, f, tỷ lệ lấp đầy phòng, tỷ lệ người không mất phiên quan tâm nào.
  - Dữ liệu đổi sau lần chạy (giờ rảnh, lời mời, thời lượng, sức chứa, giờ ngày, khung nghỉ, người được duyệt
    thêm) hiện ngay thành vi phạm / số mới. **Không lưu cờ "cần xếp lại".**
  - Sau mỗi lần chỉnh tay, chỉ số mới được lưu vào bản (mục 2).

**Chỉnh tay (UC16)**
- **BR69 — Chỉ sửa bản `Draft`.** Bản `Published` / `Superseded` chỉ xem → 422 `ScheduleNotEditable`. Muốn đổi lịch
  đã công bố thì xếp lại (UC19) ra bản nháp mới, chỉnh, rồi công bố lại.
- **BR70 — Đặt phiên** (kéo thả hoặc chọn ngày / giờ / phòng ở ngăn kéo phiên) — Huy chốt 2026-12-03: **vị trí vi
  phạm vẫn lưu được, tô đỏ, chặn công bố** (để đổi chỗ nhiều bước):
  - Bị từ chối (400): ngày / phòng không thuộc hội nghị (`DayNotInConference`, `RoomNotInConference`); giờ bắt đầu
    không phải bội số 15 phút, trước giờ mở ngày, nằm trong khung nghỉ, hoặc phiên kết thúc sau giờ đóng ngày
    (`PlacementOutsideDay`) — những vị trí này không vẽ được trên lưới.
  - Lưu được nhưng là vi phạm (viền đỏ, BR73): phiên vắt qua khung nghỉ hoặc diễn giả không rảnh (H5), trùng giờ
    phiên khác của cùng diễn giả (H1), trùng phòng (H3), phòng thiếu chỗ (H4).
  - H2 không xảy ra riêng khi mọi phiên đã xếp đều có phòng (vượt số phòng thì chắc chắn trùng phòng — H3).
- **BR71 — Gợi ý khi kéo:** lúc bắt đầu kéo một phiên, giao diện lấy từ máy chủ danh sách vị trí (mỗi mốc × phòng)
  kèm mã vi phạm nếu đặt vào đó (thư viện `ConstraintChecker.CheckPlacement` — một nguồn quy tắc cho cả thuật toán
  lẫn giao diện) → ô hợp lệ tô xanh, ô vi phạm tô đỏ, rê chuột thấy lý do.
- **BR72 — Bỏ xếp, ghim:**
  - Kéo phiên ra cột "Chưa xếp" (hoặc nút "Bỏ xếp") → bỏ ngày / giờ / phòng, không có lý do (BTC tự bỏ).
  - Ghim / bỏ ghim phiên đã xếp: phiên ghim không bị dời, không bị đổi phòng khi **xếp lại** (BR79); chạy mới
    (UC15) bỏ qua ghim.

**Công bố (UC17)**
- **BR73 — Điều kiện công bố:**
  - Bản `Draft`; hội nghị `RegistrationClosed` hoặc `Scheduled`.
  - **Mọi phiên của hội nghị đã xếp** (Huy chốt 2026-12-03) → 422 `UnplacedSessions`. Phiên không xếp được thì BTC
    kéo tay, thêm phòng / sửa ngày rồi chạy lại, hoặc xóa phiên.
  - **0 vi phạm** theo lần kiểm lại BR68 → 422 `ScheduleHasViolations`.
- **BR74 — Khi công bố:** bản → `Published` (ghi `PublishedAt`); bản đang công bố trước đó → `Superseded`; hội nghị
  → `Scheduled`; phát sự kiện nghiệp vụ `ScheduleChanged` qua outbox — cùng một giao dịch.
- **BR75 — Email khi công bố** (Huy chốt 2026-12-03):
  - **Công bố lần đầu:** mọi người có đăng ký `Approved` + mọi diễn giả `Accepted` — "Chương trình đã công bố";
    người tham dự có link "Lịch của tôi", diễn giả kèm ngày, giờ, phòng các phiên mình trình bày.
  - **Công bố lại:** chỉ người bị ảnh hưởng — người `Approved` có phiên quan tâm **bị đổi vị trí** và diễn giả
    `Accepted` của phiên bị đổi; email liệt kê phiên của họ: vị trí cũ → mới.
  - Phiên bị đổi = có ở cả bản cũ và bản mới mà khác ngày, giờ hoặc phòng (cùng cách đếm D của T2.5).
  - Mỗi người một email (gộp vai người tham dự + diễn giả); song ngữ vi + en như G1, G4.
- **BR76 — Sau khi công bố** (`Scheduled`):
  - Người tham dự **sửa lại được phiên quan tâm** (Huy chốt 2026-12-03) — BR55 đổi thành: khóa từ lúc đóng đăng ký
    **tới lúc công bố** (giữ W ổn định cho thuật toán); công bố xong mở lại để người tham dự bỏ bớt phiên trùng giờ
    (BR84). Xếp lại (UC19) dùng dữ liệu quan tâm mới. Chế độ ăn vẫn theo BR54 (chỉ sửa khi đang nhận đăng ký).
  - Duyệt / từ chối / đôn chờ vẫn làm được tới khi `Finished` (BR57 — G5 chốt).
  - Không mở lại đăng ký (đã có từ G4: `Scheduled` → `InvalidConferenceStatus`, BR46).
- **BR77 — Chương trình công khai:**
  - Hội nghị `Scheduled` / `Finished`: mỗi phiên kèm ngày, giờ bắt đầu – kết thúc, phòng theo bản `Published`; xem
    **theo ngày** (mặc định: sắp theo giờ, khung nghỉ xen giữa) hoặc **theo track** (như G4).
  - Phiên không có vị trí trong bản công bố (thêm sau, mất phòng — BR78) → nhóm "Đang cập nhật giờ".
  - Trước khi công bố: như BR48 (không có giờ), kể cả khi BTC đã có bản nháp.

**Dữ liệu đổi, xếp lại (UC19)**
- **BR78 — Dữ liệu G3 đổi sau khi đã có lịch** (G3 mục 14):
  - Sửa thời lượng phiên, giờ ngày, khung nghỉ, giờ rảnh, lời mời, sức chứa phòng: cho phép; các bản lịch kiểm lại
    khi đọc (BR68). **Bản đã công bố không tự đổi** — trang Lịch và Tổng quan báo "Lịch đã công bố có N vi phạm /
    N phiên chưa có giờ — Xếp lại".
  - Đổi ngày tháng của một ngày: phiên đi theo ngày (vị trí lưu theo ngày, mục 2).
  - Xóa phòng / ngày: vị trí ở phòng / ngày đó (ở mọi bản) chuyển về chưa xếp, lý do `RoomRemoved` /
    `DayRemoved`; hộp xác nhận xóa nêu số phiên của bản công bố bị ảnh hưởng.
  - Xóa phiên: xóa vị trí của phiên ở mọi bản — phiên bị hủy, biến mất khỏi chương trình công khai (báo người quan
    tâm để G9).
  - Thêm phiên: chưa có trong bản nào → "Phiên mới" (BR67).
- **BR79 — Xếp lại** (thuật toán T2.5, PROJECT 6.9):
  - Từ một bản đã có vị trí (thường là bản `Published`; được cả bản nháp) → tạo bản nháp mới, `BaseVersionId` = bản
    gốc, `Method` = `Reschedule`. Điều kiện chạy như BR62.
  - BTC chọn phiên ghim ở hộp xếp lại (mặc định = các phiên đang ghim của bản gốc); bản mới chép cờ ghim.
  - Bốn bước: giữ phiên còn hợp lệ (phiên ghim trước) → xếp tiếp phiên còn thiếu → nhường chỗ một bậc → leo đồi với
    f' = f + 0,5·D/n. Phiên ghim không bị dời; ghim mà hết hợp lệ thì bị gỡ, mất ghim và được báo.
  - Vị trí bản gốc không còn là mốc của bài toán mới (đổi giờ ngày, thêm khung nghỉ) hoặc mất phòng / ngày → coi như
    bị gỡ.
  - Kết quả hiện số phiên bị dời D so với bản gốc, danh sách phiên bị gỡ kèm lý do; trên lưới phiên bị dời có nhãn
    "Đã dời".
- **BR80 — Chạy mới khi đã công bố:** được (BR62), hộp chạy cảnh báo "Lịch mới có thể khác hẳn lịch đã công bố — nên
  dùng Xếp lại". Công bố bản chạy mới vẫn chỉ gửi email người bị ảnh hưởng (BR75).

**Trạng thái hội nghị**
- **BR81 — Job trạng thái** (Hangfire, định kỳ mỗi phút) ghi lại trạng thái hiệu lực:
  - `RegistrationOpen` đã qua hạn → `RegistrationClosed` (BR42 — G4 chỉ tính khi đọc).
  - `RegistrationClosed` / `Scheduled` có ngày cuối < hôm nay (giờ nơi tổ chức) → `Finished`.
  - `Finished` không tính khi đọc (cần tải các ngày); trễ tối đa một chu kỳ job là chấp nhận được.
  - `Draft` không tự đổi (BTC vẫn xóa được hội nghị nháp đã qua ngày).
- **BR82 — `Finished` chỉ xem** (BR19, nay mới cài): mọi thao tác sửa của BTC (hội nghị, ngày, khung nghỉ, phòng,
  track, phiên, lời mời, giờ rảnh, loại vé, mở / đóng, duyệt, lịch) → 422 `ConferenceFinished`; diễn giả không phản
  hồi lời mời / khai giờ rảnh; người tham dự không sửa đăng ký / phiên quan tâm. Xem vẫn được.

**Lịch cá nhân (UC18)**
- **BR83 — Lịch của tôi:** người có đăng ký `Pending` / `Approved` / `Waitlisted` của hội nghị (như BR55):
  - Đã công bố: các phiên quan tâm theo bản `Published`, gom theo ngày, sắp theo giờ, kèm phòng và màu track; phiên
    chưa có giờ (BR77) ở cuối. Đăng ký chưa `Approved` thì có dòng nhắc "Đăng ký chưa được duyệt".
  - Chưa công bố: danh sách phiên quan tâm không giờ + "Chương trình chưa công bố".
- **BR84 — Cảnh báo trùng giờ:** hai phiên quan tâm cùng ngày có khoảng thời gian giao nhau (chạm đầu mút không tính
  — PROJECT 6.6 ý 2) → cả hai gắn "Trùng giờ với …"; đầu trang báo số cặp trùng. Người tham dự bỏ sao một phiên để hết
  trùng (BR76). Không gợi ý tổ hợp phiên (PROJECT mục 5 đã loại).
- **BR85 — Diễn giả thấy giờ trình bày:** trang "Lời mời trình bày" (G3) thêm ngày, giờ, phòng của phiên khi hội nghị
  đã công bố.

**Sửa quy tắc của nhóm trước:**
- BR42 (G4): thêm job ghi lại (BR81); BR19 (G3): cài ở G5 (BR82).
- BR48 (G4): sau khi công bố, chương trình có giờ, phòng (BR77).
- BR55 (G4): phiên quan tâm mở lại khi `Scheduled` (BR76).
- BR57 (G4): duyệt / từ chối được khi `Scheduled` (BR76).
- G3 mục 14 "sửa / xóa khi đã có lịch": BR78.

## 4. UC15 — Chạy xếp lịch tự động

| Mục            | Nội dung                                                                     |
|----------------|------------------------------------------------------------------------------|
| Tác nhân       | Ban tổ chức                                                                  |
| Mục tiêu       | Có bản lịch đề xuất: mỗi phiên một ngày, giờ, phòng, ít xung đột nguyện vọng |
| Tiền điều kiện | BTC là chủ hội nghị, quyền `Schedule.Manage`; BR62                           |
| Hậu điều kiện  | Một bản lịch mới `Draft` (hoặc `Failed`) với vị trí từng phiên + chỉ số      |
| Kích hoạt      | Nút "Chạy xếp lịch" ở trang Lịch hoặc thẻ "Lịch" ở trang Tổng quan           |

**Luồng chính:**
1. BTC mở `/manage/conferences/:id/schedule`. Chưa có bản nào: thẻ điều kiện (đã đóng đăng ký, số phòng, số phiên,
   số người đã duyệt và số dấu quan tâm của họ) + nút "Chạy xếp lịch".
2. BTC bấm "Chạy xếp lịch" → hộp chạy: phương pháp mặc định M4, trọng số mặc định (BR64), phần "Tùy chọn nâng cao"
   thu gọn.
3. Hệ thống kiểm BR62, tạo bản `Running`, đưa job vào hàng đợi, trả `202` kèm id bản.
4. Giao diện hiện thẻ "Đang xếp lịch — Bản 4 (M4)…", hỏi trạng thái mỗi 2 giây.
5. Job dựng bài toán (BR63), chạy phương pháp, lưu vị trí từng phiên (đã xếp: ngày, giờ, phòng; chưa xếp: lý do —
   BR67), chỉ số C, B, S, f, thời gian chạy; bản sang `Draft`.
6. Giao diện mở lưới của bản mới, dải chỉ số: *"5 lượt xung đột nguyện vọng · 0 vi phạm · 11/12 phiên đã xếp ·
   92 % người không mất phiên quan tâm nào · lấp đầy 78 % · 1,8 s"*; cột "Chưa xếp (1)" nêu lý do.

**Luồng con — So sánh các bản:** nút "Các bản" mở bảng: số bản, trạng thái, phương pháp, trọng số, C, B, S, f, phiên
đã xếp, thời gian chạy, lúc tạo / công bố; bấm một dòng → mở bản đó trên lưới.
**Luồng con — Xóa bản:** bản `Draft` / `Failed` có nút "Xóa bản", hỏi xác nhận.

**Ngoại lệ:** **E1** hội nghị chưa đóng đăng ký / đã kết thúc → 422 `InvalidConferenceStatus` / `ConferenceFinished`
· **E2** chưa có phòng / phiên → 422 `NoRooms` / `NoSessions` · **E3** đang có lần chạy khác → 409
`ScheduleRunInProgress` · **E4** quá 10 bản nháp → 422 `TooManyDrafts` · **E5** trọng số sai → 400 `Validation` ·
**E6** thuật toán lỗi / quá 10 phút → bản `Failed`, giao diện báo "Chạy xếp lịch lỗi — thử lại" · **E7** như UC03 E7
(404 khi không phải chủ hội nghị).

## 5. UC16 — Xem và chỉnh sửa lịch đề xuất

| Mục            | Nội dung                                                             |
|----------------|----------------------------------------------------------------------|
| Tác nhân       | Ban tổ chức                                                          |
| Mục tiêu       | Hiểu lịch đề xuất và chỉnh theo ý mà không vô tình vi phạm ràng buộc |
| Tiền điều kiện | Có bản lịch; quyền `Schedule.Manage`                                 |
| Hậu điều kiện  | Vị trí phiên trong bản nháp được cập nhật, chỉ số tính lại           |
| Kích hoạt      | Mở trang Lịch; chọn một bản ở ô chọn bản                             |

**Luồng chính — Xem:**
1. Trang Lịch mở bản mới nhất (đang chạy / nháp), không có thì bản đang công bố. Ô chọn bản đổi được bản khác.
2. Hệ thống kiểm lại bản theo dữ liệu hiện tại (BR68), trả vị trí, vi phạm, chỉ số.
3. Giao diện vẽ:
   - Tab theo ngày; lưới **giờ theo hàng (15 phút / hàng) × phòng theo cột** (tên · sức chứa); khung nghỉ là dải
     xám ngang qua mọi phòng.
   - Mỗi phiên là một khối cao theo thời lượng, màu track, tiêu đề, "quy mô / sức chứa" (vd 42/100), biểu tượng ghim;
     vi phạm → viền đỏ + dấu "!".
   - Dải chỉ số dưới thanh công cụ (BR68); cột "Chưa xếp (n)" bên phải.
4. Bấm một phiên → ngăn kéo: tiêu đề, track, diễn giả, quy mô (nhập / ước lượng), số người quan tâm; vị trí (ô chọn
   ngày, giờ, phòng); công tắc ghim; nút "Bỏ xếp"; danh sách vi phạm của phiên kèm phiên liên quan.

**Luồng chính — Kéo thả:**
1. BTC bắt đầu kéo một phiên (trên lưới hoặc ở cột chưa xếp).
2. Giao diện gọi API vị trí gợi ý (BR71), tô xanh / đỏ các ô (mỗi ô = mốc × phòng mà phiên đặt vào được về độ dài).
3. BTC thả vào một ô → gửi vị trí mới (BR70).
4. Hệ thống lưu, kiểm lại cả bản, lưu chỉ số mới, trả bản đã cập nhật.
5. Giao diện vẽ lại; vị trí vi phạm hiện viền đỏ và thông báo ngắn "Trùng giờ diễn giả Trần Long với «Blockchain…»".

**Luồng con:** chọn vị trí ở ngăn kéo (cùng API, dùng được bằng bàn phím) · bỏ xếp (kéo ra cột chưa xếp) · ghim /
bỏ ghim (BR72).
**Luồng phụ:** màn hình điện thoại chỉ xem lịch dạng danh sách theo ngày, không kéo thả ("Chỉnh lịch trên máy tính").

**Ngoại lệ:** **E1** sửa bản không phải `Draft` → 422 `ScheduleNotEditable` · **E2** vị trí không vẽ được → 400
`PlacementOutsideDay` / `DayNotInConference` / `RoomNotInConference` (BR70) · **E3** phiên không thuộc hội nghị →
404 · **E4** ghim phiên chưa xếp → 422 `SessionNotPlaced` · **E5** như UC15 E1, E7.

## 6. UC17 — Công bố chương trình

| Mục            | Nội dung                                                                      |
|----------------|-------------------------------------------------------------------------------|
| Tác nhân       | Ban tổ chức                                                                   |
| Mục tiêu       | Người tham dự và diễn giả biết phiên nào diễn ra lúc nào, ở phòng nào         |
| Tiền điều kiện | Bản `Draft` thỏa BR73; quyền `Schedule.Manage`                                |
| Hậu điều kiện  | Bản `Published`, hội nghị `Scheduled`, email được gửi (BR75), sự kiện phát ra |
| Kích hoạt      | Nút "Công bố" ở trang Lịch                                                    |

**Luồng chính:**
1. BTC bấm "Công bố" khi đang xem một bản nháp.
2. Giao diện mở hộp xác nhận với phần kiểm tra (lấy từ bản vừa kiểm lại): 12/12 phiên đã xếp, 0 vi phạm, chỉ số; số
   người sẽ nhận email (lần đầu: mọi người đã duyệt + diễn giả; lần sau: số phiên đổi vị trí và số người bị ảnh hưởng).
3. BTC xác nhận; hệ thống kiểm lại BR73 (dữ liệu có thể vừa đổi), chuyển trạng thái (BR74), ghi sự kiện vào outbox.
4. Giao diện báo "Đã công bố Bản 3. Email đang được gửi tới 298 người."; trang Lịch chuyển bản đó sang chỉ xem.
5. Chạy nền: consumer nhận `ScheduleChangedMessage`, tìm người nhận (BR75), phát một message email cho mỗi người;
   consumer email gửi.

**Luồng phụ — Không đủ điều kiện:** hộp xác nhận liệt kê lý do (phiên chưa xếp, vi phạm — bấm để tới phiên), nút
"Công bố" tắt.

**Ngoại lệ:** **E1** còn phiên chưa xếp → 422 `UnplacedSessions` · **E2** còn vi phạm → 422 `ScheduleHasViolations` ·
**E3** bản không phải `Draft` → 422 `ScheduleNotEditable` · **E4** trạng thái hội nghị không hợp → 422
`InvalidConferenceStatus` / `ConferenceFinished` · **E5** gửi email lỗi → MassTransit thử lại từng email; công bố
vẫn giữ (như G1, G4).

## 7. UC18 — Xem lịch trình cá nhân, cảnh báo trùng giờ

| Mục            | Nội dung                                                                        |
|----------------|---------------------------------------------------------------------------------|
| Tác nhân       | Người tham dự                                                                   |
| Mục tiêu       | Biết các phiên mình quan tâm diễn ra khi nào, ở đâu; tránh chọn phiên trùng giờ |
| Tiền điều kiện | Đăng nhập; có đăng ký `Pending` / `Approved` / `Waitlisted` (BR83)              |
| Hậu điều kiện  | Không đổi dữ liệu (trừ khi bỏ / thêm phiên quan tâm — UC13)                     |
| Kích hoạt      | Tab "Lịch của tôi" ở trang đăng ký của tôi; link từ email công bố               |

**Luồng chính:**
1. Người tham dự mở `/me/registrations/:conferenceId/agenda`.
2. Hệ thống lấy phiên quan tâm của người đó, ghép vị trí theo bản `Published`, đánh dấu các cặp trùng giờ (BR84).
3. Giao diện hiện theo ngày: giờ bắt đầu – kết thúc, tiêu đề, phòng, màu track; phiên trùng giờ có nền cảnh báo và dòng
   "Trùng giờ với «…»"; đầu trang "2 cặp phiên trùng giờ".
4. Người tham dự bấm sao để bỏ một phiên (UC13 — được vì đã công bố, BR76); cảnh báo cập nhật ngay.

**Luồng phụ:** chưa công bố → danh sách phiên quan tâm không giờ + "Chương trình chưa công bố. Bạn sẽ nhận email khi
có lịch." · chưa quan tâm phiên nào → gợi ý "Xem chương trình" · hội nghị đã kết thúc → chỉ xem, sao khóa.

**Luồng con — Chương trình công khai có giờ** (UC11 mở rộng, BR77): tab Chương trình của `/conferences/:id` mặc định
"Theo ngày" khi đã công bố; người đã đăng ký thấy sao quan tâm và nhãn "Trùng giờ" như trên.

**Ngoại lệ:** **E1** không có đăng ký phù hợp → 404 `NotFound` · **E2** sửa quan tâm khi đã đóng mà chưa công bố /
đã kết thúc → 422 `RegistrationNotOpen` / `ConferenceFinished`.

## 8. UC19 — Xếp lịch lại khi có biến động

| Mục            | Nội dung                                                                       |
|----------------|--------------------------------------------------------------------------------|
| Tác nhân       | Ban tổ chức                                                                    |
| Mục tiêu       | Sửa lịch khi dữ liệu đổi (diễn giả bận, mất phòng…) mà xáo trộn ít nhất        |
| Tiền điều kiện | Có bản có vị trí (thường đã công bố); BR62; quyền `Schedule.Manage`            |
| Hậu điều kiện  | Bản nháp mới có `BaseVersionId`; công bố lại thì người bị ảnh hưởng nhận email |
| Kích hoạt      | Nút "Xếp lại" ở trang Lịch; thông báo "Lịch đã công bố có vi phạm"             |

**Luồng chính:**
1. Dữ liệu đổi (vd BTC sửa giờ rảnh thay diễn giả Lê Minh: chiều 03/12 không tham gia). Trang Lịch hiện bản đang
   công bố với phiên của Lê Minh viền đỏ và thông báo "Lịch đã công bố có 1 vi phạm do dữ liệu thay đổi — Xếp lại"
   (BR78).
2. BTC bấm "Xếp lại" → hộp: bản gốc (mặc định bản đang công bố), danh sách phiên đã xếp có ô "Ghim" (mặc định theo
   bản gốc), giải thích "Giữ nguyên tối đa vị trí cũ, chỉ dời phiên bắt buộc".
3. Hệ thống kiểm BR62, tạo bản `Running` (`Reschedule`, gốc = bản đã chọn), job chạy bộ xếp lại (BR79).
4. Giao diện mở bản mới: dải chỉ số thêm "2 phiên bị dời so với Bản 2"; phiên bị dời có nhãn "Đã dời", di chuột thấy
   vị trí cũ; phiên ghim bị gỡ (nếu có) được báo.
5. BTC chỉnh thêm nếu cần (UC16) rồi công bố (UC17) → email chỉ tới người bị ảnh hưởng (BR75).

**Ngoại lệ:** như UC15; **E1** bản gốc chưa có vị trí nào / đang chạy → 422 `InvalidBaseVersion` · **E2** phiên ghim
không thuộc bản gốc / chưa xếp → 400 `SessionNotPlaced`.

## 9. Chạy nền

| Việc                      | Cơ chế                         | Khi nào                         |
|---------------------------|--------------------------------|---------------------------------|
| Chạy xếp lịch, xếp lại    | Hangfire, job một lần          | BTC bấm chạy (UC15, UC19)       |
| Ghi trạng thái hội nghị   | Hangfire, job định kỳ mỗi phút | BR81                            |
| Tìm người nhận email lịch | Consumer MassTransit           | Nhận `ScheduleChangedMessage`   |
| Gửi email lịch            | Consumer MassTransit           | Nhận `SendScheduleEmailMessage` |

- **Hangfire** (T5.1 thêm theo PROJECT mục 8): lưu hàng đợi trong SQL Server (cùng CSDL, schema `hangfire`), bảng
  điều khiển `/hangfire` chỉ bật ở Development (cập nhật bảng "Địa chỉ và cổng" ở `README.md`). Job chạy xếp lịch tắt
  tự thử lại (BR65).
- **Vì sao vừa Hangfire vừa RabbitMQ** (PROJECT mục 8): Hangfire cho việc tốn thời gian / theo lịch (chạy thuật toán,
  job mỗi phút); RabbitMQ cho phản ứng theo sự kiện, nhiều bên nghe (`ScheduleChanged`: G5 gửi email, G6 tính lại đơn).
- **Một email một message:** consumer `ScheduleChanged` không gửi mail trực tiếp mà phát một
  `SendScheduleEmailMessage` cho mỗi người nhận → một email lỗi chỉ thử lại email đó, không gửi trùng cho người
  khác. Consumer email gửi khi bản trong message vẫn là bản `Published` (đã có bản mới hơn thì bỏ — email của bản mới
  sẽ tới).

## 10. API

Lỗi trả ProblemDetails có `code` (như G1, G3, G4). Quy ước 422 / 409 / 404 như G3 mục 10.

**Ban tổ chức** — gốc `/api/manage/conferences/{id}` (viết tắt `…`), là chủ hội nghị (BR16), quyền
`Schedule.Manage`. `{v}` = id bản lịch, `{s}` = id phiên.

| Method | Route                                         | Việc                             |
|--------|-----------------------------------------------|----------------------------------|
| GET    | `…/schedule-versions`                         | Danh sách bản + chỉ số đã lưu    |
| POST   | `…/schedule-versions`                         | Chạy xếp lịch mới (UC15) → 202   |
| GET    | `…/schedule-versions/{v}`                     | Chi tiết bản, đã kiểm lại (BR68) |
| DELETE | `…/schedule-versions/{v}`                     | Xóa bản `Draft` / `Failed`       |
| POST   | `…/schedule-versions/{v}/reschedule`          | Xếp lại từ bản này (UC19) → 202  |
| POST   | `…/schedule-versions/{v}/publish`             | Công bố (UC17)                   |
| GET    | `…/schedule-versions/{v}/items/{s}/options`   | Vị trí gợi ý khi kéo (BR71)      |
| PUT    | `…/schedule-versions/{v}/items/{s}/placement` | Đặt / đổi vị trí (BR70)          |
| DELETE | `…/schedule-versions/{v}/items/{s}/placement` | Bỏ xếp (BR72)                    |
| PUT    | `…/schedule-versions/{v}/items/{s}/lock`      | Ghim / bỏ ghim (BR72)            |

**Công khai, người tham dự, diễn giả** (bổ sung API G3, G4):

| Method | Route                                            | Việc                                    |
|--------|--------------------------------------------------|-----------------------------------------|
| GET    | `/api/conferences/{id}/program`                  | Thêm ngày, giờ, phòng khi đã công bố    |
| GET    | `/api/me/registrations/{conferenceId}/agenda`    | Lịch của tôi + cặp trùng giờ (UC18)     |
| PUT    | `/api/me/registrations/{conferenceId}/interests` | Mở lại khi `Scheduled` (BR76)           |
| GET    | `/api/me/speaking`                               | Thêm vị trí phiên khi đã công bố (BR85) |

**Request / response chính:**
- Chạy: `{ method: "Annealing" | "LocalSearch" | "Restart", weights: { conflict, load, waste } }` (bỏ trống → mặc
  định BR64) → `202 { id, number, status: "Running" }`.
- Xếp lại: `{ lockedSessionIds: [...] }` → `202 { id, number, status: "Running" }`.
- Danh sách: `{ runningVersionId, publishedVersionId, items: [{ id, number, status, method, weights, baseNumber,
  createdAt, publishedAt, durationMs, placedCount, sessionCount, conflictCount, loadStdDev, wastedSeats,
  objective }] }`.
- Chi tiết khi `Running` / `Failed`: `{ id, number, status, method, createdAt }`.
- Chi tiết khi có lịch:
  - `{ id, number, status, method, weights, baseVersionId, baseNumber, createdAt, publishedAt, durationMs }`
  - `days: [{ id, date, startTime, endTime, breaks: [{ name, startTime, endTime }] }]`,
    `rooms: [{ id, name, capacity }]`, `tracks: [{ id, nameVi, nameEn, colorIndex }]`
  - `items: [{ sessionId, titleVi, titleEn, trackId, durationMinutes, size, sizeIsEstimated, interestCount,
    speakers: [{ id, fullName }], placement: { dayId, startTime, endTime, roomId } | null, isLocked,
    unplacedReason: { "H1": 6, "H5": 30 } | null, isNew, basePlacement }` — `isNew`: phiên chưa có dòng trong
    bản; `basePlacement`: vị trí ở bản gốc khi khác vị trí hiện tại (nhãn "Đã dời"), còn lại null.
  - `violations: [{ code: "H1", sessionIds: [...] }]`
  - `metrics: { sessionCount, placedCount, conflictCount, loadStdDev, wastedSeats, objective, noLossAttendeeRate,
    roomFillRate, violationCount, disruptedCount }` — `disruptedCount` null khi không có bản gốc.
  - Bản `Draft` thêm `publishCheck: { unplacedCount, violationCount, isFirstPublish, changedSessionCount,
    recipientCount }` (hộp công bố — UC17 bước 2).
- Vị trí gợi ý: `{ cells: [{ dayId, startTime, roomId, codes: ["H1", "H4"] }] }` — chỉ các ô mà phiên vừa độ dài
  trong ngày (BR70); `codes` rỗng = hợp lệ.
- Đặt vị trí: `{ dayId, startTime: "09:00", roomId }` → `200` chi tiết bản (cùng dạng GET) để giao diện thay cache.
  Bỏ xếp → `200` chi tiết bản. Ghim: `{ isLocked }` → `204`.
- Công bố → `200 { versionId, conferenceStatus: "Scheduled", changedSessionCount, recipientCount }`.
- Phòng (`GET …/rooms`) và mỗi ngày trong chi tiết hội nghị thêm `publishedSessionCount`: số phiên của bản đang công
  bố đặt ở đó — hộp xác nhận xóa phòng / ngày nêu ra (BR78).
- Chương trình công khai thêm `isScheduled`, `days: [{ id, date, startTime, endTime, breaks }]`, mỗi phiên thêm
  `placement: { dayId, startTime, endTime, roomName } | null` (null cả khi chưa công bố); `canEditInterests` đúng
  cả khi `Scheduled` (BR76).
- Lịch của tôi: `{ isScheduled, registrationStatus, conflictPairCount, days: [{ date, items: [{ sessionId, titleVi,
  titleEn, colorIndex, startTime, endTime, roomName, conflictsWith: [sessionId] }] }], unscheduled: [{ sessionId,
  titleVi, titleEn, colorIndex }], canEditInterests }`.
- Lời mời trình bày: mỗi phiên thêm `placement: { date, startTime, endTime, roomName } | null`.

**Mã lỗi nghiệp vụ mới (`code`):**

| code                    | HTTP | Khi nào                                                |
|-------------------------|------|--------------------------------------------------------|
| `NoRooms`               | 422  | Chạy khi hội nghị chưa có phòng (BR62)                 |
| `ScheduleRunInProgress` | 409  | Đang có lần chạy khác (BR62)                           |
| `TooManyDrafts`         | 422  | Quá 10 bản nháp (BR62)                                 |
| `ScheduleNotEditable`   | 422  | Sửa / công bố bản không phải `Draft` (BR69)            |
| `VersionNotDeletable`   | 422  | Xóa bản `Running` / `Published` / `Superseded` (BR66)  |
| `InvalidBaseVersion`    | 422  | Xếp lại từ bản đang chạy / lỗi / chưa có vị trí (BR79) |
| `SessionNotPlaced`      | 422  | Ghim phiên chưa xếp (BR72)                             |
| `UnplacedSessions`      | 422  | Công bố khi còn phiên chưa xếp (BR73)                  |
| `ScheduleHasViolations` | 422  | Công bố khi còn vi phạm (BR73)                         |

- Lỗi 400 theo dữ liệu hội nghị (handler kiểm, như `TrackNotInConference`): `DayNotInConference`,
  `RoomNotInConference`, `PlacementOutsideDay` (BR70); phiên ghim không thuộc bản gốc → `SessionNotPlaced` (400).
- `method` lạ, trọng số ngoài 0–1 / tổng khác 1, `startTime` sai dạng → FluentValidation 400 `Validation`.
- Dùng lại: `NotFound`, `ConferenceFinished`, `InvalidConferenceStatus`, `NoSessions`, `RegistrationNotOpen`.

## 11. Quyền, sự kiện và email

**Quyền mới** (hằng số, seed cho `Organizer` bằng migration):

| Quyền             | UC              | Gồm                                                      |
|-------------------|-----------------|----------------------------------------------------------|
| `Schedule.Manage` | UC15–UC17, UC19 | Xem bản lịch, chạy, chỉnh tay, công bố, xếp lại, xóa bản |

- Một quyền cho cả nhóm (cùng người dùng, như `Session.Manage` của G3). UC18 chỉ cần đăng nhập, handler kiểm đăng ký
  là của người gọi.

**Sự kiện:**

| Message (RabbitMQ)         | Phát khi                      | Consumer (G5)                         |
|----------------------------|-------------------------------|---------------------------------------|
| `ScheduleChangedMessage`   | Công bố một bản (BR74)        | Tìm người nhận, phát email từng người |
| `SendScheduleEmailMessage` | Consumer trên, mỗi người nhận | Bản còn `Published` thì gửi email     |

- `ScheduleChangedMessage { ConferenceId, VersionId, PreviousVersionId }` là **sự kiện nghiệp vụ** (PROJECT mục 8):
  G5 gửi email; G6 thêm consumer tính lại đơn hàng thuê (T6.4). Aggregate phát domain event `SchedulePublished`,
  repository đổi thành message và publish qua outbox trước `SaveChanges` (cơ chế T1.1).
- `SendScheduleEmailMessage { VersionId, PreviousVersionId, UserId }` chỉ mang Id; consumer đọc dữ liệu mới nhất.
- Email song ngữ vi + en:
  - Lần đầu: "Chương trình {hội nghị} đã công bố" — người tham dự: nút "Xem lịch của tôi" →
    `{Frontend:BaseUrl}/me/registrations/{conferenceId}/agenda`; diễn giả: bảng phiên mình trình bày (ngày, giờ,
    phòng) + nút "Lời mời trình bày".
  - Công bố lại: "Chương trình {hội nghị} có thay đổi" — các phiên của người đó bị đổi: vị trí cũ → mới.

## 12. Biểu đồ

Thư mục: `docs/diagrams/`

| File                          | Loại       | Nội dung                                             |
|-------------------------------|------------|------------------------------------------------------|
| `g5-uc-xep-lich.puml`         | Ca sử dụng | UC15–UC19, BTC / người tham dự / diễn giả / job      |
| `g5-erd-xep-lich.puml`        | ERD        | 2 bảng G5 + Conference, ConferenceDay, Room, Session |
| `g5-trang-thai-ban-lich.puml` | Trạng thái | Vòng đời `ScheduleVersion.Status`                    |
| `g5-trang-thai-hoi-nghi.puml` | Trạng thái | `Conference.Status` đủ vòng đời (G3 + G4 + G5)       |
| `g5-hd-chay-xep-lich.puml`    | Hoạt động  | UC15: điều kiện, chạy nền, kết quả                   |
| `g5-hd-chinh-sua-lich.puml`   | Hoạt động  | UC16: kéo thả, kiểm ràng buộc, ghim, bỏ xếp          |
| `g5-hd-cong-bo.puml`          | Hoạt động  | UC17: kiểm điều kiện, công bố, email                 |
| `g5-hd-lich-ca-nhan.puml`     | Hoạt động  | UC18: lịch của tôi, trùng giờ, bỏ phiên              |
| `g5-hd-xep-lai.puml`          | Hoạt động  | UC19: biến động, ghim, xếp lại, công bố lại          |
| `g5-td-chay-xep-lich.puml`    | Tuần tự    | UC15: API → Hangfire → job → thư viện → CSDL         |
| `g5-td-keo-tha.puml`          | Tuần tự    | UC16: vị trí gợi ý, đặt phiên, kiểm lại              |
| `g5-td-cong-bo.puml`          | Tuần tự    | UC17: outbox → consumer tìm người nhận → email       |
| `g5-td-xep-lai.puml`          | Tuần tự    | UC19: bộ xếp lại 4 bước, phiên ghim, D               |

## 13. Giao diện

Mockup: `docs/ui/g5-scheduling.html` (đổi sáng / tối, vi / en). Màn BTC thuộc **Shell A**; người tham dự, diễn giả
thuộc **Shell B**.

| Route                                    | Màn hình                                   | Shell |
|------------------------------------------|--------------------------------------------|-------|
| `/manage/conferences/:id/schedule`       | Lịch: lưới, chạy, chỉnh, công bố, xếp lại  | A     |
| `/manage/conferences/:id`                | Tổng quan: thêm thẻ "Lịch"                 | A     |
| `/conferences/:id`                       | Tab Chương trình: theo ngày, có giờ, phòng | B     |
| `/me/registrations/:conferenceId/agenda` | Lịch của tôi (tab cạnh "Đăng ký")          | B     |
| `/me/speaking`                           | Lời mời trình bày: thêm giờ, phòng         | B     |

- **Sidebar Shell A** trong một hội nghị: thêm mục **Lịch** (sau Đăng ký); chấm đỏ khi bản đang công bố có vi phạm /
  phiên chưa có giờ (BR78).
- **Trang Lịch** — thanh công cụ: ô chọn bản ("Bản 3 · Nháp · M4"), nút "Các bản", "Chạy xếp lịch", "Xếp lại",
  "Công bố" (chính). Dưới là dải 6 chỉ số (`Statistic`) — chính là các chỉ số của chương đánh giá (PROJECT mục 9).
  Thân trang: `Tabs` theo ngày + lưới + cột "Chưa xếp".
- **Lưới** dựng bằng CSS grid (không dùng `Table`): một hàng 15 phút, nhãn giờ mỗi 30 phút, cột giờ dính khi cuộn
  ngang. Kéo thả dùng thư viện **`@dnd-kit/core`** (kéo bằng chuột, chạm và bàn phím — antd không có lưới kéo thả);
  khi kéo, ô tô `colorSuccessBg` / `colorErrorBg`, `Tooltip` nêu lý do.
- **Đặt sang ngày khác** (API vị trí gợi ý trả ô của mọi ngày trong một lần gọi, mỗi ô có `dayId`):
  - Ngăn kéo phiên: ô chọn Ngày / Giờ / Phòng — lựa chọn vi phạm có dấu đỏ + lý do (lấy từ cùng danh sách ô); dùng được
    bằng bàn phím.
  - Kéo lên tab ngày: đang kéo mà rê lên tab ngày khác ~0,5 giây thì lưới chuyển sang ngày đó (tab là vùng thả của
    `@dnd-kit/core`), phiên vẫn đang kéo; tab còn ô hợp lệ có chấm xanh nhỏ khi kéo.
- Khối phiên: viền trái màu track (`--track-1..5`, phiên không track màu xám), nền nhạt cùng màu; vi phạm viền
  `colorError` 2 px + dấu "!"; ghim là icon `PushpinFilled`; "Đã dời" là `Tag` nhỏ.
- `Modal` chạy xếp lịch (`Segmented` phương pháp; 3 `InputNumber` trọng số bước 0,05 kèm tổng), `Modal` xếp lại
  (danh sách phiên có `Checkbox` ghim), `Modal` công bố (danh sách kiểm tra ✓ / ✗), `Drawer` phiên, `Drawer` các bản
  (`Table`), `Alert` khi bản công bố có vi phạm.
- **Đang chạy:** thẻ có `Spin` + "Đang xếp lịch Bản 4 (M4)… thường mất vài giây"; nút chạy tắt.
- **Điện thoại (BTC):** dải chỉ số 2 cột, lịch thành danh sách theo ngày (giờ, phòng, tiêu đề), không kéo thả.
- **Chương trình công khai — Theo ngày:** `Segmented` "Theo ngày / Theo track"; mỗi ngày một khối, dòng giờ bên trái
  (09:00–10:00), các phiên cùng giờ xếp cạnh nhau (màn rộng) / chồng dọc (điện thoại) kèm phòng; khung nghỉ là dòng
  xám. Sao quan tâm như G4.
- **Lịch của tôi:** dòng thời gian theo ngày; cặp trùng giờ nền `colorWarningBg`, dòng "Trùng giờ với «…»" và nút sao
  để bỏ; `Alert` đầu trang đếm số cặp trùng.

## 14. Để dành cho nhóm sau

- **G6 (D11):** consumer `ScheduleChangedMessage` tính lại đơn hàng cho thuê theo bản mới, `PreviousQuantity`,
  `NeedsReview` (T6.4); tổng hợp nhu cầu (UC25) chỉ từ bản `Published` (số phòng chạy song song mỗi khung giờ).
- **G7 (D12):** check-in phòng theo vị trí của bản `Published`; cảnh báo sắp đầy so với sức chứa (UC32); chỉ số (9)
  so quy mô ước lượng với số check-in.
- **G8 (D13):** hỏi đáp trong phiên mở theo giờ của bản `Published`.
- **G9 (D14):** thông báo trong ứng dụng khi lịch đổi; báo người quan tâm khi phiên bị xóa sau công bố (BR78);
  thông báo hàng loạt (UC43).
- **G10:** xuất lịch cá nhân ra tệp lịch (.ics) — chưa có UC.
- **T11.1:** chạy M1–M4 trên dữ liệu thật đã nhập; `ScheduleVersion` lưu phương pháp + trọng số cho phân tích độ
  nhạy; chỉ số (9), (11).
- **AI-4 (cold start):** khi chưa có dữ liệu quan tâm, thay W bằng độ tương đồng chủ đề.

## 15. Giới hạn chấp nhận

- Thuật toán là heuristic: không bảo đảm tìm được lịch khi lịch tồn tại, không bảo đảm tối ưu toàn cục (PROJECT 6.4);
  phiên không xếp được thì báo rõ lý do (BR67) để BTC xử lý tay.
- Chưa ai quan tâm phiên nào (W rỗng): thuật toán chỉ còn cân bằng tải và sức chứa; quy mô phiên = 0 nếu BTC không
  nhập (mọi phòng đều "đủ chỗ").
- H1 chỉ xét trong một hội nghị: diễn giả trình bày ở hội nghị khác cùng giờ không bị phát hiện.
- Một múi giờ cho cả hệ thống (như G3).
- Giao diện hỏi trạng thái chạy 2 giây một lần (chưa dùng SignalR — G7, G8).
- Hai tab cùng chỉnh một bản nháp: lần lưu sau ghi đè vị trí phiên đó (không kiểm phiên bản dữ liệu, như G3).
- Chỉnh lịch không hỗ trợ trên điện thoại (chỉ xem).
- Chỉ số ở danh sách bản là lúc lưu gần nhất; số trên lưới tính lại theo dữ liệu hiện tại (BR68) nên có thể khác.
- Xóa phòng / ngày làm đổi cả bản lịch sử (`Superseded`): vị trí ở đó thành "chưa xếp".
- Phiên bị xóa sau khi công bố không báo người quan tâm (G9).
- Bản `Running` quá 10 phút coi là lỗi; lần chạy thật trên máy chủ dài hơn sẽ bị bỏ kết quả.

## 16. Đề xuất chia task (chờ Huy duyệt)

Giữ ý nghĩa T5.1–T5.4 cũ gần nhất có thể; mã mới thêm cuối nhóm (T5.5). Như G4: BE trước, FE sau, mỗi task vừa
một lần review / gõ lại.

| ID   | Việc                                                              | Phụ thuộc       |
|------|-------------------------------------------------------------------|-----------------|
| T5.1 | BE: chạy xếp lịch nền + xem bản lịch, job trạng thái (UC15, UC16) | D10, T2.6, T4.4 |
| T5.5 | BE: chỉnh tay, công bố, email lịch (UC16, UC17)                   | T5.1            |
| T5.4 | BE: xếp lại, `Finished` chỉ xem (UC19, BR79–BR82)                 | T5.5            |
| T5.2 | FE Shell A: trang Lịch, thẻ Lịch ở Tổng quan (UC15–UC17, UC19)    | T5.4            |
| T5.3 | BE + FE Shell B: chương trình có giờ, lịch của tôi (UC18)         | T5.2            |

- **T5.1:** Hangfire (SQL Server, dashboard dev); `ScheduleVersion`, `ScheduleItem` + migration + quyền
  `Schedule.Manage`; dựng bài toán từ CSDL + ánh xạ Guid ↔ int (BR63); job chạy M3 / M3R / M4; API danh sách, chạy,
  chi tiết (kiểm lại BR68), xóa bản; job trạng thái hội nghị (BR81); xóa phòng / ngày chuyển vị trí về chưa xếp
  (phần lưu của BR78 — cần ngay vì khóa ngoại).
- **T5.5:** vị trí gợi ý, đặt / bỏ / ghim (BR70–BR72); công bố (BR73, BR74) + `publishCheck`; `ScheduleChanged` →
  consumer tìm người nhận → email từng người (BR75).
- **T5.4:** xếp lại bằng `Rescheduler` (BR79, chạy mới khi đã công bố BR80); `Finished` chỉ xem (BR82 — sửa các
  handler G3 / G4); số phiên của bản công bố bị ảnh hưởng khi xóa phòng / ngày (cho hộp xác nhận — BR78).
- **T5.2:** route `/manage/conferences/:id/schedule`, lưới + `@dnd-kit/core`, hộp chạy / xếp lại / công bố, các
  bản, ngăn kéo phiên, thẻ Lịch ở Tổng quan, mục Lịch ở sidebar, cảnh báo xóa phòng / ngày (BR78).
- **T5.3:** BE: chương trình công khai có vị trí (BR77), API lịch của tôi (BR83, BR84), mở lại quan tâm khi
  `Scheduled` (BR76), vị trí trong lời mời (BR85); FE: tab Chương trình "Theo ngày", tab "Lịch của tôi", giờ / phòng ở
  trang lời mời.
- T5.3 nhỏ nên gộp BE + FE một task. T5.2 làm sau T5.4 để FE gọi đủ API một lượt (FE chạy thử liên tục trên trình
  duyệt với API thật).
