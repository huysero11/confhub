# G4 — Đăng ký tham dự: đặc tả UC09–UC14 (D9)

> Chốt thiết kế nhóm G4 trước khi code T4.x.
> Nguồn: `docs/design/use-cases.md`, `docs/design/erd.md` mục 5, `docs/design/scenario.md` B8–B10,
> `docs/specs/g3-conference.md` (hội nghị, phiên, trạng thái hội nghị — BR16–BR40).
> Biểu đồ: `docs/diagrams/g4-*.puml` · Giao diện: `docs/ui/g4-registration.html`.

## 1. Phạm vi

| UC   | Tên                                | Tác nhân               | Task (đề xuất) |
|------|------------------------------------|------------------------|----------------|
| UC09 | Quản lý loại vé                    | Ban tổ chức            | T4.1, T4.3     |
| UC10 | Tìm kiếm và xem danh sách hội nghị | Người tham dự, khách   | T4.1, T4.2     |
| UC11 | Xem chương trình và chi tiết phiên | Người tham dự, khách   | T4.1, T4.2     |
| UC12 | Đăng ký tham dự                    | Người tham dự          | T4.4, T4.2     |
| UC13 | Đánh dấu phiên quan tâm            | Người tham dự          | T4.4, T4.2     |
| UC14 | Duyệt đăng ký tham dự              | Ban tổ chức            | T4.4, T4.3     |

**Luồng con:**
- UC09: thêm · sửa · xóa loại vé · **mở đăng ký** · gia hạn · đóng ngay · mở lại (vòng đời đăng ký của hội nghị
  gắn với việc bán vé nên đặt ở UC này).
- UC10: tìm theo tên / địa điểm · lọc Sắp diễn ra / Đang nhận đăng ký / Đã diễn ra · phân trang.
- UC11: xem giới thiệu (ngày, địa điểm, loại vé) · xem chương trình theo track · xem chi tiết phiên.
- UC12: chọn loại vé · chọn chế độ ăn, dị ứng · tick phiên quan tâm · xem / sửa đăng ký của tôi.
- UC13: đánh dấu / bỏ đánh dấu phiên quan tâm (trong form đăng ký, trang chương trình, trang đăng ký của tôi).
- UC14: xem danh sách đăng ký · duyệt · từ chối (một hoặc nhiều dòng) · danh sách chờ (tự đôn — BR51).

- "Người tham dự" không phải vai trò riêng: **mọi tài khoản đang đăng nhập** đăng ký được (như diễn giả ở G3),
  trừ BTC của chính hội nghị. Khách chưa đăng nhập xem được UC10, UC11; bấm "Đăng ký" thì qua `/login?returnUrl=`.
- **Ngoài G4:**
  - Giờ, phòng của phiên trong chương trình công khai; lịch cá nhân, cảnh báo trùng giờ (UC15–UC19, G5).
  - Suất tùy chọn trong khung nghỉ (tea break…), voucher khi được duyệt (UC22, G6 — T6.2).
  - Vé điện tử QR (UC29, G7); check-in (`Registration.CheckedInAt`, UC30, G7).
  - Hủy đăng ký của người tham dự (UC42, G9); thông báo hàng loạt cho người đã đăng ký (UC43, G9).

## 2. Dữ liệu

3 bảng mới (`erd.md` mục 5), mọi bảng có `Id` (Guid) và `CreatedAt` (trừ bảng nối khóa ghép).

| Bảng            | Cột dùng ở G4                                                  | Task |
|-----------------|----------------------------------------------------------------|------|
| TicketType      | ConferenceId, Name_Vi/En, Price, Quota, HeldCount              | T4.1 |
| Registration    | ConferenceId, UserId, TicketTypeId, Status, DietType,          | T4.4 |
|                 | AllergyFlags, TicketCode (null)                                |      |
| SessionInterest | RegistrationId, SessionId (unique ghép)                        | T4.4 |

**Thay đổi so với `erd.md`:**
- `SessionInterest` khóa theo **`RegistrationId`** thay vì `UserId` (T4.4): mỗi người một đăng ký mỗi hội nghị nên
  tương đương về dữ liệu, nhưng phiên quan tâm thành một phần của aggregate `Registration` — đăng ký, sửa, từ chối
  (xóa dấu) đều lưu một lần. FK `RegistrationId` NO ACTION ở CSDL (tránh 2 đường xóa theo), `SessionId` Cascade (BR61).
- `TicketType.Name` → **`Name_Vi` + `Name_En` bắt buộc** (BR17: nội dung công khai do BTC nhập phải đủ 2 thứ tiếng).
- Thêm **`TicketType.HeldCount`** — số chỗ đang giữ (`Approved` + `Pending`, BR50). Là cột suy ra được nhưng cần lưu
  để làm **concurrency token**: hai người giành chỗ cuối cùng lúc thì người lưu sau bị phát hiện (BR52). Ngoại lệ
  có lý do của nguyên tắc "không lưu cột suy ra được".
- `Registration.TicketCode` **cho phép null**, sinh khi được duyệt (BR58); unique khi khác null.
- `Registration.CheckedInAt` chưa tạo — thêm ở G7 (làm tăng dần theo nhóm).
- `AllergyFlags` cờ bit: 1 Hải sản · 2 Đậu phộng · 4 Sữa · 8 Gluten. API dùng mảng tên (`["Seafood", "Dairy"]`).

**Trạng thái hội nghị — phần G4** (`g4-trang-thai-mo-dang-ky.puml`; bảng đầy đủ ở G3 mục 2):

| Từ                          | Sự kiện                                  | Sang                 |
|-----------------------------|------------------------------------------|----------------------|
| `Draft`                     | Mở đăng ký (BR45)                        | `RegistrationOpen`   |
| `RegistrationOpen`          | Gia hạn / rút ngắn hạn (BR46)            | `RegistrationOpen`   |
| `RegistrationOpen`          | Tới hạn đăng ký (tính khi đọc — BR42)    | `RegistrationClosed` |
| `RegistrationOpen`          | BTC "Đóng ngay" (BR46)                   | `RegistrationClosed` |
| `RegistrationClosed`        | BTC "Mở lại" với hạn mới (BR46)          | `RegistrationOpen`   |
| `Draft`                     | Xóa (BR24) — các trạng thái khác bị chặn | (xóa hẳn)            |

**Trạng thái đăng ký** (`Registration.Status`, `g4-trang-thai-dang-ky.puml`):

| Từ           | Sự kiện                                         | Sang         | Ai làm    |
|--------------|-------------------------------------------------|--------------|-----------|
| (mới)        | Đăng ký, còn chỗ, hội nghị không cần duyệt      | `Approved`   | Người TD  |
| (mới)        | Đăng ký, còn chỗ, hội nghị cần duyệt            | `Pending`    | Người TD  |
| (mới)        | Đăng ký, hết chỗ                                | `Waitlisted` | Người TD  |
| `Pending`    | Duyệt (UC14)                                    | `Approved`   | BTC       |
| `Pending`    | Từ chối (UC14) — nhả chỗ                        | `Rejected`   | BTC       |
| `Waitlisted` | Có chỗ trống, tới lượt, hội nghị cần duyệt      | `Pending`    | Hệ thống  |
| `Waitlisted` | Có chỗ trống, tới lượt, không cần duyệt         | `Approved`   | Hệ thống  |
| `Waitlisted` | Từ chối (UC14)                                  | `Rejected`   | BTC       |
| `Pending`    | Hủy (UC42) — nhả chỗ                            | `Cancelled`  | Người TD  |
| `Approved`   | Hủy (UC42) — nhả chỗ                            | `Cancelled`  | Người TD  |

- Hai dòng `Cancelled` làm ở G9, ghi ở đây để thấy đủ vòng đời và để thiết kế "nhả chỗ → đôn chờ" dùng chung.
- Giữ chỗ = `Pending` hoặc `Approved` (BR50). `Rejected`, `Cancelled` là trạng thái cuối.

## 3. Quy tắc nghiệp vụ

Đánh số tiếp G3 (BR16–BR40). BR16 (quyền + chủ sở hữu), BR17 (song ngữ), BR19 (`Finished` chỉ xem) áp cho mọi
thao tác của BTC trong nhóm này.

**Chung**
- **BR41 — Công khai:** mọi hội nghị khác `Draft` hiện công khai, kể cả với khách chưa đăng nhập. Hội nghị `Draft`
  → 404 `NotFound` ở mọi API công khai (kể cả với chính BTC — BTC xem ở trang quản lý).
- **BR42 — Trạng thái hiệu lực:** hội nghị `RegistrationOpen` đã qua `RegistrationCloseAt` được coi là
  `RegistrationClosed` ở mọi chỗ đọc và kiểm quy tắc. G4 chưa có job chạy nền (Hangfire ở T5.1) nên không ghi lại
  trạng thái lúc tới hạn; T5.1 thêm job ghi (G5 BR81). "Đang nhận đăng ký" = trạng thái hiệu lực `RegistrationOpen`.

**Loại vé, mở đăng ký (UC09)**
- **BR43 — Loại vé:** tên tiếng Việt và tiếng Anh bắt buộc ≤ 100 (BR17), tên tiếng Việt không trùng trong hội nghị
  (không phân biệt hoa thường); giá là số nguyên đồng 0–100 000 000 (0 = miễn phí; một loại tiền VND); số vé
  1–10 000; tối đa **10 loại vé** mỗi hội nghị.
- **BR44 — Sửa, xóa loại vé:**
  - Đổi tên lúc nào cũng được.
  - Đổi giá hoặc xóa chỉ khi chưa có đăng ký nào dùng loại vé (`TicketTypeInUse`) — người đã đăng ký giữ đúng giá
    họ đã thấy.
  - Số vé mới không nhỏ hơn số chỗ đang giữ (`QuotaBelowHeld`); tăng số vé thì đôn danh sách chờ (BR51).
  - Hội nghị đã mở đăng ký (khác `Draft`) thì không xóa được loại vé cuối cùng (`NoTicketTypes`) — còn đang nhận
    đăng ký mà không có vé thì không ai đăng ký được (bổ sung khi đặc tả T4.1).
- **BR45 — Mở đăng ký:** chỉ từ `Draft`; cần ≥ 1 loại vé (`NoTicketTypes`) và ≥ 1 phiên (`NoSessions` — người tham dự
  cần phiên để đánh dấu quan tâm). BTC xác nhận lại hạn đăng ký trong hộp "Mở đăng ký": phải ở tương lai và
  ≤ giờ bắt đầu ngày đầu (BR22). Đã mở thì không quay về `Draft` và không xóa được hội nghị (`ConferenceNotDraft`).
- **BR46 — Gia hạn, đóng, mở lại:**
  - Đang nhận đăng ký: BTC đổi hạn (điều kiện như BR22) hoặc "Đóng ngay" → `RegistrationClosed`, hạn đăng ký
    = thời điểm đóng (để hạn hiển thị đúng lúc đã đóng).
  - Đã đóng (`RegistrationClosed`, hoặc quá hạn — BR42): "Mở lại" với hạn mới (điều kiện như BR45).
    G5 chặn mở lại khi đã có lịch.
  - Từ khi mở đăng ký, hạn chỉ đổi qua các thao tác trên; ô hạn ở trang Tổng quan chỉ đọc. Gửi hạn khác hạn hiện
    tại qua API sửa thông tin → 422 `RegistrationCloseLocked`.
  - Hội nghị `Scheduled` / `Finished` → 422 `InvalidConferenceStatus`.

**Xem công khai (UC10, UC11)**
- **BR47 — Danh sách công khai:**
  - Lọc: *Sắp diễn ra* (ngày cuối ≥ hôm nay theo giờ nơi tổ chức — mặc định) · *Đang nhận đăng ký* (BR42) ·
    *Đã diễn ra* (ngày cuối < hôm nay).
  - Tìm theo tên (vi, en) và địa điểm, chứa chuỗi, không phân biệt hoa thường; chuỗi tìm ≤ 100 ký tự.
  - Sắp theo ngày đầu tăng dần (*Đã diễn ra*: giảm dần); 12 hội nghị mỗi trang.
- **BR48 — Chương trình trước khi xếp lịch:**
  - Hiện mọi phiên của hội nghị, gom theo track (phiên không track ở nhóm "Khác"), **chưa có giờ / phòng** —
    G5 thêm sau khi công bố (BR77).
  - Chỉ hiện diễn giả đã nhận lời (họ tên, đơn vị, giới thiệu); phiên chưa có ai nhận lời hiện
    "Diễn giả đang cập nhật".
  - Không hiện dữ liệu nội bộ: quy mô dự kiến, cảnh báo, lời mời đang chờ / bị từ chối, số người quan tâm.
- **BR49 — Còn vé:** mỗi loại vé hiện số chỗ còn lại (`Quota − HeldCount`); hết chỗ hiện "Hết vé — đăng ký vào danh
  sách chờ" kèm số người đang chờ.

**Đăng ký (UC12, UC13)**
- **BR50 — Giữ chỗ** (Huy chốt 2026-11-30): chỗ của một loại vé bị giữ bởi đăng ký `Approved` **và `Pending`**.
  Khi đăng ký: còn chỗ → `Approved` (hội nghị không cần duyệt) hoặc `Pending` (cần duyệt); hết chỗ → `Waitlisted`.
  Nhờ vậy duyệt không bao giờ làm vượt số vé.
- **BR51 — Danh sách chờ tự đôn** (Huy chốt 2026-11-30):
  - Mỗi loại vé một hàng chờ, thứ tự theo thời điểm đăng ký.
  - Có chỗ trống (BTC từ chối người đang giữ chỗ, BTC tăng số vé; G9: người tham dự hủy) → người chờ lâu nhất của
    loại vé đó lên `Pending` hoặc `Approved` theo cài đặt "Cần duyệt" **lúc đôn**; lặp tới khi hết chỗ hoặc hết
    người chờ. Đôn lên `Approved` thì xử lý như được duyệt (BR58).
  - Đôn diễn ra cả khi đã đóng đăng ký (người chờ đã đăng ký đúng hạn).
  - Người tham dự thấy vị trí chờ của mình (số người cùng loại vé chờ trước mình + 1).
- **BR52 — Giành chỗ cuối:** `HeldCount` là concurrency token. Hai yêu cầu cùng đổi số chỗ của một loại vé thì yêu
  cầu lưu sau thất bại → 409 `ConcurrencyConflict`; giao diện báo "Số vé vừa thay đổi, vui lòng thử lại" và tải lại
  số vé. Không bao giờ giữ quá số vé.
- **BR53 — Ai đăng ký:** tài khoản đang đăng nhập, vai trò bất kỳ, trừ BTC của chính hội nghị
  (`CannotRegisterOwnConference`); chỉ khi hội nghị đang nhận đăng ký (`RegistrationNotOpen`); loại vé phải thuộc hội
  nghị. Mỗi người **một đăng ký mỗi hội nghị** (`AlreadyRegistered`), kể cả đã bị từ chối — hủy rồi đăng ký lại làm
  ở G9 (UC42).
- **BR54 — Chế độ ăn** (Huy chốt 2026-11-30: thu ở form đăng ký G4): chọn một trong *Mặn* (mặc định) / *Chay*;
  dị ứng chọn nhiều trong *Hải sản* · *Đậu phộng* · *Sữa* · *Gluten* (có thể không chọn). Sửa được khi hội nghị còn
  nhận đăng ký và đăng ký chưa bị từ chối. Suất tùy chọn trong khung nghỉ để G6 (UC22).
- **BR55 — Phiên quan tâm:**
  - Tick khi đăng ký (không bắt buộc, được 0 phiên) và sửa sau ở trang chương trình hoặc trang đăng ký của tôi.
  - G5 sửa (BR76): mở lại khi hội nghị `Scheduled` (đã công bố lịch) tới hết hội nghị.
  - Chỉ người có đăng ký `Pending` / `Approved` / `Waitlisted` của hội nghị; chỉ khi hội nghị còn nhận đăng ký —
    **đóng đăng ký thì khóa** vì đây là đầu vào ma trận W của thuật toán (`RegistrationNotOpen`).
  - Phiên phải thuộc hội nghị (400 `SessionNotInConference`); mỗi lần lưu thay cả bộ.
- **BR56 — Ai được tính:** thuật toán chỉ dùng quan tâm của đăng ký `Approved` (ERD Q6). Số người quan tâm hiện cho
  BTC đếm mọi dấu quan tâm còn lại (người bị từ chối đã bị xóa dấu — BR57).

**Duyệt (UC14)**
- **BR57 — Duyệt, từ chối:**
  - `Pending` → `Approved` / `Rejected`; `Waitlisted` → `Rejected` (BTC dọn hàng chờ).
  - Chọn nhiều dòng làm một lần (≤ 100 dòng mỗi lần). Dòng đã đổi trạng thái trước đó (BTC mở 2 tab, vừa được đôn…)
    được **bỏ qua**, kết quả báo số dòng đã đổi và số dòng bỏ qua.
  - Từ chối người đang giữ chỗ thì nhả chỗ (BR51) và **xóa các dấu quan tâm** của người đó trong hội nghị.
  - Làm được khi hội nghị `RegistrationOpen`, `RegistrationClosed` hoặc `Scheduled` (G5 BR76 — tới khi `Finished`).
- **BR58 — Khi được duyệt** (BTC duyệt hoặc tự duyệt / tự đôn): sinh mã vé `TicketCode` (chuỗi ngẫu nhiên khó đoán,
  không dùng Id — ERD mục 0) và gửi email báo duyệt qua outbox (mục 11). QR vé hiện ở G7 (UC29).
- **BR59 — Email:** chỉ gửi khi trạng thái đổi do người khác / hệ thống: được duyệt, bị từ chối. Tự đăng ký không gửi
  email (giao diện báo kết quả ngay); đôn lên `Pending` không gửi (sẽ có email khi được duyệt).
- **BR60 — Đổi "Cần duyệt đăng ký" khi đang mở:** chỉ áp cho lần đăng ký / lần đôn sau đó; đăng ký đang `Pending`
  vẫn chờ BTC duyệt.
- **BR61 — Xóa phiên đã có người quan tâm** (Huy chốt 2026-11-30): cho xóa; hộp xác nhận nêu số người quan tâm;
  xóa kèm các dấu quan tâm. Bổ sung BR31 của G3.

## 4. UC09 — Quản lý loại vé (kèm mở đăng ký)

| Mục            | Nội dung                                                                     |
|----------------|------------------------------------------------------------------------------|
| Tác nhân       | Ban tổ chức                                                                  |
| Mục tiêu       | Có các loại vé với giá, số vé; mở và đóng đăng ký đúng lúc                   |
| Tiền điều kiện | BTC là chủ hội nghị; quyền `Ticket.Manage` (vé), `Conference.Manage` (mở)    |
| Hậu điều kiện  | Loại vé được lưu; hội nghị chuyển trạng thái theo bảng mục 2                 |
| Kích hoạt      | Mở mục "Vé" của hội nghị; thẻ "Đăng ký tham dự" ở trang Tổng quan            |

**Luồng chính — Thêm loại vé:**
1. BTC mở `/manage/conferences/:id/tickets`, bấm "Thêm loại vé".
2. Nhập tên (vi, en), giá, số vé (BR43).
3. Hệ thống kiểm tra, lưu; bảng hiện dòng mới với cột Đã giữ / Còn lại / Đang chờ.

**Luồng con — Sửa, xóa loại vé:** cùng hộp nhập; ô giá khóa khi đã có đăng ký (BR44); xóa hỏi xác nhận, chỉ khi
chưa có đăng ký. Tăng số vé → hệ thống đôn danh sách chờ (BR51), giao diện báo số người được đôn.

**Luồng chính — Mở đăng ký:**
1. Ở trang Tổng quan, thẻ "Đăng ký tham dự" hiện danh sách điều kiện: ≥ 1 loại vé, ≥ 1 phiên (tick xanh / đỏ),
   và nút "Mở đăng ký" (tắt khi thiếu điều kiện).
2. BTC bấm "Mở đăng ký" → hộp xác nhận với ô hạn đăng ký (điền sẵn hạn hiện tại) và chế độ duyệt hiện tại.
3. Hệ thống kiểm tra BR45, chuyển `RegistrationOpen`, lưu hạn.
4. Thẻ chuyển sang "Đang nhận đăng ký đến HH:mm dd/MM/yyyy", có nút "Gia hạn" và "Đóng ngay"; hội nghị hiện ở
   danh sách công khai.

**Luồng con — Gia hạn:** "Gia hạn" mở cùng hộp, đổi hạn (BR46).
**Luồng con — Đóng ngay:** hỏi xác nhận → `RegistrationClosed` (BR46).
**Luồng con — Mở lại:** khi đã đóng, nút "Mở lại đăng ký" mở cùng hộp với hạn mới.

**Ngoại lệ:** **E1** dữ liệu sai → 400 `Validation` · **E2** trùng tên → 409 `TicketTypeNameTaken` · **E3** quá 10
loại → 422 `TooManyTicketTypes` · **E4** đổi giá / xóa khi đã có đăng ký → 409 `TicketTypeInUse` · **E5** số vé nhỏ
hơn số chỗ đang giữ → 422 `QuotaBelowHeld` · **E6** mở khi thiếu vé / phiên → 422 `NoTicketTypes` / `NoSessions` ·
**E7** hạn sai → 422 `RegistrationCloseInPast` / `RegistrationCloseAfterStart` · **E8** thao tác không hợp trạng
thái (mở khi đang mở, đóng khi đã đóng, hội nghị đã xếp lịch) → 422 `InvalidConferenceStatus` · **E9** như UC03 E7.

## 5. UC10 — Tìm kiếm và xem danh sách hội nghị

| Mục            | Nội dung                                                         |
|----------------|------------------------------------------------------------------|
| Tác nhân       | Người tham dự, khách chưa đăng nhập                              |
| Mục tiêu       | Tìm hội nghị mình quan tâm để xem và đăng ký                     |
| Tiền điều kiện | Không                                                            |
| Hậu điều kiện  | Không đổi dữ liệu                                                |
| Kích hoạt      | Mở trang chủ `/` hoặc gõ vào ô tìm kiếm ở header Shell B         |

**Luồng chính:**
1. Người dùng mở `/`; giao diện hiện các hội nghị *Sắp diễn ra* (BR47).
2. Mỗi thẻ hội nghị: tên, ngày (từ – đến), địa điểm, nhãn trạng thái ("Đang nhận đăng ký đến dd/MM", "Đã đóng đăng
   ký", "Đã diễn ra"), số phiên, giá thấp nhất ("Miễn phí" / "Từ 100.000 ₫").
3. Người dùng gõ từ khóa (tìm sau khi ngừng gõ 300 ms) hoặc đổi bộ lọc; giao diện gọi lại API, giữ từ khóa và
   bộ lọc trên URL (`/?q=xanh&filter=open&page=2`) để chia sẻ / quay lại được.
4. Bấm một thẻ → UC11.

**Luồng phụ:** không có kết quả → "Không tìm thấy hội nghị phù hợp" + nút "Xóa bộ lọc".

**Ngoại lệ:** **E1** tham số sai (trang < 1, chuỗi tìm quá dài, bộ lọc lạ) → 400 `Validation`.

## 6. UC11 — Xem chương trình và chi tiết phiên

| Mục            | Nội dung                                                                |
|----------------|-------------------------------------------------------------------------|
| Tác nhân       | Người tham dự, khách chưa đăng nhập                                     |
| Mục tiêu       | Biết hội nghị có gì (ngày, địa điểm, vé, các phiên) trước khi đăng ký   |
| Tiền điều kiện | Hội nghị khác `Draft` (BR41)                                            |
| Hậu điều kiện  | Không đổi dữ liệu                                                       |
| Kích hoạt      | Bấm thẻ hội nghị ở UC10, hoặc mở link `/conferences/:id`                |

**Luồng chính:**
1. Giao diện mở `/conferences/:id`: phần đầu có tên, ngày, địa điểm, trạng thái, hạn đăng ký và nút hành động:
   - Đang nhận đăng ký, chưa đăng ký → "Đăng ký tham dự" (UC12).
   - Đã đăng ký → nhãn trạng thái của mình ("Đã duyệt", "Chờ duyệt", "Danh sách chờ — vị trí 3", "Bị từ chối") +
     link "Xem đăng ký của tôi".
   - Đã đóng / đã diễn ra → nhãn, không có nút.
2. Tab **Giới thiệu**: mô tả, các ngày (ngày + giờ), loại vé (tên, giá, còn lại — BR49), cách duyệt ("Ban tổ chức
   duyệt từng đăng ký" / "Tự động xác nhận").
3. Tab **Chương trình**: phiên gom theo track (màu track), mỗi phiên: tiêu đề, thời lượng, diễn giả (BR48); lọc
   theo track, tìm theo tiêu đề. Người đã đăng ký thấy nút sao "Quan tâm" ở mỗi phiên (UC13).
4. Bấm một phiên → ngăn kéo chi tiết: tiêu đề, track, thời lượng, tóm tắt, diễn giả (họ tên, đơn vị, giới thiệu).

**Ngoại lệ:** **E1** hội nghị `Draft` / không tồn tại → 404 trang "Không tìm thấy" · **E2** phiên không thuộc hội
nghị → 404.

## 7. UC12 — Đăng ký tham dự

| Mục            | Nội dung                                                                    |
|----------------|-----------------------------------------------------------------------------|
| Tác nhân       | Người tham dự (mọi tài khoản đang đăng nhập — BR53)                         |
| Mục tiêu       | Có chỗ tham dự hội nghị, khai chế độ ăn và phiên quan tâm                   |
| Tiền điều kiện | Đăng nhập; hội nghị đang nhận đăng ký; chưa có đăng ký ở hội nghị này       |
| Hậu điều kiện  | Registration `Approved` / `Pending` / `Waitlisted` (BR50) + dấu quan tâm    |
| Kích hoạt      | Nút "Đăng ký tham dự" ở trang hội nghị                                      |

**Luồng chính:**
1. Người dùng bấm "Đăng ký tham dự" (chưa đăng nhập → `/login?returnUrl=/conferences/:id/register`).
2. Giao diện mở `/conferences/:id/register` gồm 3 phần:
   - **Loại vé:** thẻ chọn một (tên, giá, "Còn 12 chỗ" / "Hết vé — vào danh sách chờ").
   - **Chế độ ăn:** Mặn / Chay; dị ứng (chọn nhiều) — BR54.
   - **Phiên quan tâm:** danh sách phiên theo track, tick nhiều (BR55); ghi chú "Giúp ban tổ chức xếp các phiên
     bạn quan tâm không trùng giờ".
3. Người dùng bấm "Gửi đăng ký"; hệ thống kiểm tra BR53, BR55.
4. Hệ thống giữ chỗ nếu còn (BR50, BR52), tạo Registration, lưu dấu quan tâm **trong cùng giao dịch**; nếu
   `Approved` thì sinh mã vé và ghi sự kiện email vào outbox (BR58).
5. Giao diện hiện kết quả theo trạng thái:
   - `Approved` — "Đăng ký thành công. Email xác nhận đã được gửi."
   - `Pending` — "Đã gửi đăng ký, chờ ban tổ chức duyệt. Bạn sẽ nhận email khi có kết quả."
   - `Waitlisted` — "Loại vé đã hết, bạn ở vị trí 3 trong danh sách chờ. Hệ thống tự xếp chỗ khi có người nhường."
   kèm nút "Xem đăng ký của tôi".

**Luồng con — Xem đăng ký của tôi:** `/me/registrations` liệt kê đăng ký (hội nghị, ngày, loại vé, trạng thái, vị
trí chờ). Bấm một dòng → `/me/registrations/:conferenceId`: thông tin đăng ký, sửa chế độ ăn (BR54), sửa phiên quan
tâm (UC13). Hết hạn đăng ký thì các phần sửa chỉ đọc kèm lý do.

**Ngoại lệ:** **E1** dữ liệu sai → 400 `Validation` · **E2** hội nghị không nhận đăng ký (đã đóng, vừa hết hạn) →
422 `RegistrationNotOpen` · **E3** đã đăng ký → 409 `AlreadyRegistered` · **E4** BTC đăng ký hội nghị của mình → 422
`CannotRegisterOwnConference` · **E5** loại vé / phiên không thuộc hội nghị → 400 `TicketTypeNotInConference` /
`SessionNotInConference` · **E6** giành chỗ cùng lúc → 409 `ConcurrencyConflict` (BR52) · **E7** hội nghị `Draft` /
không tồn tại → 404 `NotFound`.

## 8. UC13 — Đánh dấu phiên quan tâm

| Mục            | Nội dung                                                                  |
|----------------|---------------------------------------------------------------------------|
| Tác nhân       | Người tham dự                                                             |
| Mục tiêu       | Cho thuật toán biết mình muốn dự phiên nào để tránh xếp trùng giờ         |
| Tiền điều kiện | Có đăng ký `Pending` / `Approved` / `Waitlisted`; đang nhận đăng ký       |
| Hậu điều kiện  | Bộ phiên quan tâm của người đó trong hội nghị được thay bằng bộ mới       |
| Kích hoạt      | Form đăng ký (UC12); nút sao ở tab Chương trình; trang đăng ký của tôi    |

**Luồng chính (tab Chương trình):**
1. Người tham dự bấm sao ở một phiên.
2. Giao diện gửi bộ phiên quan tâm mới (bộ hiện có ± phiên vừa bấm); đổi sao ngay, lỗi thì trả lại như cũ
   (optimistic update).
3. Hệ thống kiểm tra BR55, thay cả bộ.

**Luồng con — Sửa ở trang đăng ký của tôi:** danh sách phiên có ô tick, nút "Lưu" (thay cả bộ).

**Ngoại lệ:** **E1** không có đăng ký phù hợp → 404 `NotFound` · **E2** đã đóng đăng ký → 422
`RegistrationNotOpen` · **E3** phiên không thuộc hội nghị → 400 `SessionNotInConference`.

- Khi chưa đăng ký, sao không hiện; thay bằng gợi ý "Đăng ký để đánh dấu phiên quan tâm".

## 9. UC14 — Duyệt đăng ký tham dự

| Mục            | Nội dung                                                                  |
|----------------|---------------------------------------------------------------------------|
| Tác nhân       | Ban tổ chức                                                               |
| Mục tiêu       | Quyết định ai được tham dự; nắm số người theo trạng thái, loại vé, suất   |
| Tiền điều kiện | BTC là chủ hội nghị, có quyền `Registration.Manage`                       |
| Hậu điều kiện  | Đăng ký đổi trạng thái theo bảng mục 2; email được gửi (BR59)             |
| Kích hoạt      | Mở mục "Đăng ký" của hội nghị                                             |

**Luồng chính — Duyệt:**
1. BTC mở `/manage/conferences/:id/registrations`. Đầu trang: số đăng ký theo trạng thái, số chỗ theo loại vé
   (đã giữ / số vé), tổng suất mặn / chay và dị ứng của người đang giữ chỗ (để BTC ước lượng sớm — G6 tổng hợp
   chính thức).
2. Bảng đăng ký (mặc định tab "Chờ duyệt"): họ tên, email, đơn vị, loại vé, chế độ ăn, số phiên quan tâm, thời điểm
   đăng ký, trạng thái; lọc theo loại vé, tìm theo tên / email; phân trang 20 dòng.
3. BTC tick các dòng (hoặc "Chọn tất cả trang này"), bấm "Duyệt".
4. Hệ thống chuyển các dòng `Pending` sang `Approved`, sinh mã vé, ghi sự kiện email vào outbox **cùng giao dịch**;
   dòng không còn `Pending` thì bỏ qua (BR57).
5. Giao diện báo "Đã duyệt 18 đăng ký (bỏ qua 2 đăng ký đã thay đổi)" và tải lại bảng.

**Luồng con — Từ chối:** tick dòng `Pending` / `Waitlisted`, bấm "Từ chối", hỏi xác nhận → `Rejected`, nhả chỗ,
xóa dấu quan tâm, đôn danh sách chờ (BR51, BR57), gửi email từ chối. Giao diện báo thêm "2 người trong danh sách
chờ đã được xếp chỗ" nếu có.

**Luồng con — Danh sách chờ:** tab "Danh sách chờ" sắp theo thời điểm đăng ký (đúng thứ tự đôn trong từng loại vé;
chọn một loại vé ở ô lọc để xem đúng hàng chờ của loại đó — T4.3), cột "Vị trí chờ"; BTC chỉ xem hoặc từ chối —
việc đôn là tự động (BR51). Muốn nhận thêm người thì tăng số vé ở mục Vé (UC09).

**Ngoại lệ:** **E1** danh sách id rỗng / quá 100 → 400 `Validation` · **E2** id không thuộc hội nghị → bỏ qua (tính
vào số dòng bỏ qua, không lộ đăng ký của hội nghị khác) · **E3** hội nghị `Draft` (chưa thể có đăng ký) / `Finished`
→ 422 `InvalidConferenceStatus` / `ConferenceFinished` · **E4** giành chỗ cùng lúc khi đôn → 409
`ConcurrencyConflict` · **E5** gửi mail lỗi → MassTransit thử lại, trạng thái vẫn được lưu (như G1) · **E6** như
UC03 E7.

## 10. API

Lỗi trả ProblemDetails có `code` (như G1, G3). Quy ước 422 / 409 / 404 như G3 mục 10.

**Công khai** — không cần đăng nhập (`AllowAnonymous`); có token thì kèm dữ liệu của người gọi.
Gốc: `/api/conferences` (viết tắt `…`).

| Method | Route                         | Việc                                            |
|--------|-------------------------------|-------------------------------------------------|
| GET    | `…`                           | Danh sách công khai `?q=&filter=&page=`         |
| GET    | `…/{id}`                      | Chi tiết + ngày + loại vé (+ đăng ký của tôi)   |
| GET    | `…/{id}/program`              | Track + phiên (+ phiên tôi quan tâm)            |
| GET    | `…/{id}/sessions/{sessionId}` | Chi tiết phiên + diễn giả đã nhận lời           |
| POST   | `…/{id}/registrations`        | Đăng ký (**cần đăng nhập**)                     |

**Người tham dự** — cần đăng nhập, không cần quyền riêng (như `/api/me/speaking`). Gốc: `/api/me/registrations`.

| Method | Route                          | Việc                                    |
|--------|--------------------------------|-----------------------------------------|
| GET    | `…`                            | Đăng ký của tôi                         |
| GET    | `…/{conferenceId}`             | Chi tiết đăng ký của tôi                |
| PUT    | `…/{conferenceId}`             | Sửa chế độ ăn, dị ứng                   |
| PUT    | `…/{conferenceId}/interests`   | Lưu cả bộ phiên quan tâm                |

**Ban tổ chức** — gốc `/api/manage/conferences/{id}` (viết tắt `…`), là chủ hội nghị (BR16).

| Method | Route                            | Việc                          | Quyền                 |
|--------|----------------------------------|-------------------------------|-----------------------|
| GET    | `…/ticket-types`                 | Loại vé + số chỗ              | `Ticket.Manage`       |
| POST   | `…/ticket-types`                 | Thêm loại vé                  | `Ticket.Manage`       |
| PUT    | `…/ticket-types/{ticketTypeId}`  | Sửa loại vé                   | `Ticket.Manage`       |
| DELETE | `…/ticket-types/{ticketTypeId}`  | Xóa loại vé                   | `Ticket.Manage`       |
| POST   | `…/registration/open`            | Mở / gia hạn / mở lại         | `Conference.Manage`   |
| POST   | `…/registration/close`           | Đóng ngay                     | `Conference.Manage`   |
| GET    | `…/registrations`                | Danh sách đăng ký + thống kê  | `Registration.Manage` |
| POST   | `…/registrations/approve`        | Duyệt nhiều dòng              | `Registration.Manage` |
| POST   | `…/registrations/reject`         | Từ chối nhiều dòng            | `Registration.Manage` |

- Gốc `/api/conferences/...` là phần công khai mà G3 đã chừa (G3 mục 10).
- Đăng ký nằm dưới `/api/conferences/{id}/registrations` vì đi từ trang hội nghị; xem / sửa sau đó nằm dưới
  `/api/me/registrations` theo `conferenceId` (mỗi người một đăng ký mỗi hội nghị — BR53).

**Request / response chính:**
- Danh sách công khai: `?q=&filter=upcoming|open|past&page=1` → `{ items: [{ id, nameVi, nameEn, venue, firstDate,
  lastDate, status, registrationCloseAt, sessionCount, minPrice }], page, pageSize, total }`. `status` là trạng thái
  hiệu lực (BR42); `minPrice` null khi chưa có loại vé.
- Chi tiết công khai: `{ id, nameVi, nameEn, descriptionVi, descriptionEn, venue, status, registrationCloseAt,
  requireApproval, days: [{ date, startTime, endTime }], ticketTypes: [{ id, nameVi, nameEn, price, remaining,
  waitlistCount }], myRegistration: { status, waitlistPosition } | null }`.
- Chương trình: `{ tracks: [{ id, nameVi, nameEn, colorIndex }], sessions: [{ id, titleVi, titleEn, trackId,
  durationMinutes, speakers: [{ fullName, organization }] }], myInterestSessionIds: [...] | null,
  canEditInterests }` — `myInterestSessionIds` null khi chưa đăng nhập / chưa đăng ký.
- Chi tiết phiên: `{ id, titleVi, titleEn, abstractVi, abstractEn, track, durationMinutes, speakers: [{ fullName,
  organization, bio }] }`.
- Đăng ký: `{ ticketTypeId, dietType, allergies, sessionIds }` → `201 { status, waitlistPosition }`;
  `dietType` ∈ `Regular` · `Vegetarian`; `allergies` ⊆ `Seafood` · `Peanut` · `Dairy` · `Gluten`.
- Đăng ký của tôi: `[{ conferenceId, nameVi, nameEn, venue, firstDate, lastDate, conferenceStatus, status,
  ticketType: { nameVi, nameEn, price }, waitlistPosition }]`; chi tiết thêm `{ dietType, allergies,
  interestSessionIds, canEdit }`.
- Mở đăng ký: `{ registrationCloseAt }` → `200 { status, registrationCloseAt }`; đóng ngay → cùng dạng.
- Loại vé (BTC): `[{ id, nameVi, nameEn, price, quota, heldCount, waitlistCount, registrationCount }]`; thêm / sửa
  gửi `{ nameVi, nameEn, price, quota }`; sửa trả thêm `promotedCount` (số người được đôn — BR51).
- Danh sách đăng ký (BTC): `?status=Pending&ticketTypeId=&q=&page=1` → `{ items: [{ id, fullName, email,
  organization, ticketTypeId, status, dietType, allergies, interestCount, createdAt, waitlistPosition }], page,
  pageSize, total, counts: { pending, approved, waitlisted, rejected }, meals: { regular, vegetarian, seafood,
  peanut, dairy, gluten } }` — `meals` đếm người đang giữ chỗ.
- Duyệt / từ chối: `{ registrationIds: [...] }` → `200 { changedCount, skippedCount, promotedCount }`.
- Bổ sung API của G3:
  - Danh sách phiên, chi tiết phiên (BTC): thêm `interestCount` (BR56, BR61).
  - Hội nghị của tôi, chi tiết hội nghị (BTC): `status` là trạng thái hiệu lực (BR42).
  - Sửa thông tin hội nghị: hạn khác hạn hiện tại khi không còn `Draft` → 422 `RegistrationCloseLocked` (BR46).
  - Xóa hội nghị không `Draft` → 422 `ConferenceNotDraft` (BR24, nay mới kiểm được).

**Mã lỗi nghiệp vụ mới (`code`):**

| code                          | HTTP | Khi nào                                              |
|-------------------------------|------|------------------------------------------------------|
| `TicketTypeNameTaken`         | 409  | Trùng tên loại vé (BR43)                             |
| `TooManyTicketTypes`          | 422  | Quá 10 loại vé (BR43)                                |
| `TicketTypeInUse`             | 409  | Đổi giá / xóa loại vé đã có đăng ký (BR44)           |
| `QuotaBelowHeld`              | 422  | Số vé nhỏ hơn số chỗ đang giữ (BR44)                 |
| `NoTicketTypes`               | 422  | Mở đăng ký khi chưa có loại vé (BR45)                |
| `NoSessions`                  | 422  | Mở đăng ký khi chưa có phiên (BR45)                  |
| `InvalidConferenceStatus`     | 422  | Mở / đóng / duyệt không hợp trạng thái (BR46, BR57)  |
| `RegistrationCloseLocked`     | 422  | Đổi hạn ở API sửa thông tin sau khi mở (BR46)        |
| `RegistrationNotOpen`         | 422  | Đăng ký / sửa khi không nhận đăng ký (BR53–BR55)     |
| `AlreadyRegistered`           | 409  | Đã có đăng ký ở hội nghị (BR53)                      |
| `CannotRegisterOwnConference` | 422  | BTC đăng ký hội nghị của mình (BR53)                 |
| `ConcurrencyConflict`         | 409  | Số chỗ vừa bị yêu cầu khác đổi (BR52)                |

- Lỗi 400 theo dữ liệu hội nghị (handler kiểm, như `TrackNotInConference` của G3): `TicketTypeNotInConference`,
  `SessionNotInConference`.
- Lỗi vượt giới hạn, giá / số vé ngoài khoảng, `dietType` / `allergies` / `filter` lạ, thiếu bản dịch đi qua
  FluentValidation → 400 `Validation`, mã từng trường.
- Dùng lại của G3: `NotFound`, `ConferenceFinished`, `ConferenceNotDraft`, `RegistrationCloseInPast`,
  `RegistrationCloseAfterStart`.

## 11. Quyền, sự kiện và email

**Quyền mới** (hằng số trong code, seed cho vai trò `Organizer` bằng migration):

| Quyền                 | UC   | Gồm                                          |
|-----------------------|------|----------------------------------------------|
| `Ticket.Manage`       | UC09 | Loại vé                                      |
| `Registration.Manage` | UC14 | Xem danh sách đăng ký, duyệt, từ chối        |

- Mở / gia hạn / đóng / mở lại đăng ký dùng `Conference.Manage` (đổi trạng thái hội nghị — G3).
- UC10–UC13 không cần quyền: UC10, UC11 công khai; UC12, UC13 chỉ cần đăng nhập, handler kiểm tra đăng ký là của
  người gọi.

**Sự kiện:**

| Message (RabbitMQ)                     | Phát khi                         | Consumer (G4)               |
|----------------------------------------|----------------------------------|-----------------------------|
| `RegistrationApprovedMessage`          | Duyệt, tự duyệt, đôn → Approved  | Còn `Approved` thì gửi mail |
| `SendRegistrationRejectedEmailMessage` | BTC từ chối                      | Còn `Rejected` thì gửi mail |

- Aggregate đăng ký phát domain event `RegistrationApproved` / `RegistrationRejected`; repository đổi thành message
  trên và publish qua outbox ngay trước `SaveChanges` (cơ chế T1.1). Message chỉ mang `RegistrationId`.
- `RegistrationApprovedMessage` là **sự kiện nghiệp vụ** nhiều bên nghe (PROJECT.md mục 8): G4 gửi email; G6 thêm
  consumer tạo voucher (T6.2); G7 thêm QR vào email (T7.1). Vì vậy tên là sự kiện, không phải lệnh "Send…Email".
- Email song ngữ vi + en:
  - Duyệt: "Đăng ký tham dự {hội nghị} đã được xác nhận" — loại vé, các ngày, địa điểm, nút "Xem đăng ký" →
    `{Frontend:BaseUrl}/me/registrations/{conferenceId}`.
  - Từ chối: "Đăng ký tham dự {hội nghị} chưa được chấp nhận" — nút "Xem các hội nghị khác" → `{Frontend:BaseUrl}/`.

## 12. Biểu đồ

Thư mục: `docs/diagrams/`

| File                            | Loại       | Nội dung                                          |
|---------------------------------|------------|---------------------------------------------------|
| `g4-uc-dang-ky.puml`            | Ca sử dụng | UC09–UC14, khách / người tham dự / BTC            |
| `g4-erd-dang-ky.puml`           | ERD        | 3 bảng G4 + Conference, Session, User             |
| `g4-trang-thai-mo-dang-ky.puml` | Trạng thái | `Conference.Status` giai đoạn đăng ký             |
| `g4-trang-thai-dang-ky.puml`    | Trạng thái | Vòng đời `Registration.Status`                    |
| `g4-hd-ve-mo-dang-ky.puml`      | Hoạt động  | UC09: loại vé, mở / gia hạn / đóng đăng ký        |
| `g4-hd-tim-xem-hoi-nghi.puml`   | Hoạt động  | UC10 + UC11: tìm, xem chi tiết, chương trình      |
| `g4-hd-dang-ky.puml`            | Hoạt động  | UC12 + UC13: đăng ký, giữ chỗ, quan tâm           |
| `g4-hd-duyet-dang-ky.puml`      | Hoạt động  | UC14: duyệt / từ chối, đôn danh sách chờ          |
| `g4-td-xem-chuong-trinh.puml`   | Tuần tự    | UC10 + UC11: API công khai, BR41, BR48            |
| `g4-td-dang-ky.puml`            | Tuần tự    | UC12: giữ chỗ, concurrency token, outbox          |
| `g4-td-duyet-dang-ky.puml`      | Tuần tự    | UC14: duyệt nhiều dòng, từ chối → đôn, email      |

## 13. Giao diện

Mockup: `docs/ui/g4-registration.html` (đổi sáng / tối, vi / en). Màn công khai, người tham dự thuộc **Shell B**;
màn BTC thuộc **Shell A**.

| Route                                     | Màn hình                                 | Shell |
|-------------------------------------------|------------------------------------------|-------|
| `/`                                       | Trang chủ: tìm và danh sách hội nghị     | B     |
| `/conferences/:id`                        | Chi tiết: Giới thiệu · Chương trình      | B     |
| `/conferences/:id/register`               | Form đăng ký + kết quả                   | B     |
| `/me/registrations`                       | Đăng ký của tôi                          | B     |
| `/me/registrations/:conferenceId`         | Chi tiết đăng ký: chế độ ăn, quan tâm    | B     |
| `/manage/conferences/:id`                 | Tổng quan + thẻ "Đăng ký tham dự"        | A     |
| `/manage/conferences/:id/tickets`         | Loại vé                                  | A     |
| `/manage/conferences/:id/registrations`   | Duyệt đăng ký                            | A     |
| `/manage/conferences/:id/sessions`        | Phiên: thêm cột "Quan tâm"               | A     |

- Thành phần antd chính: `Input.Search` + `Segmented` (lọc) + `Card` + `Pagination` (trang chủ), `Tabs` (chi tiết
  hội nghị), `Drawer` (chi tiết phiên), `Radio.Group` dạng thẻ (loại vé), `Segmented` + `Checkbox.Group` (chế độ ăn,
  dị ứng), `Checkbox` theo nhóm track (phiên quan tâm), `Result` (kết quả đăng ký), `Table` có `rowSelection`
  (duyệt), `Statistic` (số liệu đầu trang), `Modal` (loại vé, mở đăng ký), `Popconfirm` (từ chối, đóng, xóa).
- **Header Shell B:** ô "Tìm hội nghị…" (đã có ở mockup G3) dẫn về `/?q=`. Menu tài khoản thêm mục "Đăng ký của tôi".
- **Sidebar Shell A** trong một hội nghị: thêm mục **Vé** và **Đăng ký** (sau Diễn giả); mục Đăng ký có số đếm
  "Chờ duyệt" dạng `Badge`.
- **Màu trạng thái đăng ký:** `Approved` xanh lá (thành công), `Pending` vàng (chờ), `Waitlisted` xanh chính,
  `Rejected` đỏ, `Cancelled` xám. Tag dùng bo góc nhỏ như G3 mục 13.
- **Sao quan tâm:** nút icon (`StarOutlined` / `StarFilled`) màu chính; có `aria-pressed` và chữ ẩn cho trình đọc
  màn hình.
- Giá hiển thị theo `Intl.NumberFormat` (`100.000 ₫` / `₫100,000`); 0 hiện "Miễn phí" / "Free".
- Ngày giờ hạn đăng ký hiện theo giờ nơi tổ chức (như G3, `VENUE_UTC_OFFSET_MINUTES`).

## 14. Để dành cho nhóm sau

- **G5 (D10):**
  - Job Hangfire ghi `RegistrationClosed` khi tới hạn (BR42); chạy xếp lịch chỉ khi đã đóng đăng ký.
  - Chặn "Mở lại đăng ký" khi đã có lịch; trạng thái duyệt / đôn sau khi `Scheduled`.
  - Chương trình công khai thêm giờ, phòng sau khi công bố; lịch cá nhân từ phiên quan tâm (UC18).
  - Ma trận W lấy từ `SessionInterest` của đăng ký `Approved` (BR56).
- **G6 (D11):** consumer `RegistrationApprovedMessage` tạo voucher cho khung nghỉ gồm trong vé; suất tùy chọn
  (UC22); tổng hợp suất ăn từ `DietType`, `AllergyFlags` (UC25).
- **G7 (D12):** QR vé từ `TicketCode` (UC29), `CheckedInAt` (UC30).
- **G9 (D14):** hủy đăng ký → `Cancelled`, nhả chỗ, đôn chờ (dùng chung BR51); đăng ký lại sau khi hủy; thông báo
  cho người đã đăng ký khi hội nghị đổi ngày / phiên (UC43); hồ sơ, giới thiệu diễn giả (UC41).

## 15. Giới hạn chấp nhận

- Không thanh toán: giá chỉ hiển thị; một loại tiền (VND).
- Chưa có job nền ở G4: trạng thái "đã đóng do tới hạn" tính khi đọc (BR42).
- Mỗi người một đăng ký mỗi hội nghị; không đăng ký hộ / theo đoàn; bị từ chối thì không tự đăng ký lại được.
- Phiên quan tâm khóa sau khi đóng đăng ký (đầu vào thuật toán phải ổn định).
- Hai người giành chỗ cuối cùng lúc: một người nhận lỗi và phải gửi lại (BR52) — không xếp hàng tự động.
- Tìm kiếm theo chuỗi con của tên / địa điểm; không tìm theo nội dung phiên hay tên diễn giả.
- BTC đổi ngày, phòng, phiên sau khi mở đăng ký không tự báo người đã đăng ký (G9 thông báo hàng loạt).
- Đôn danh sách chờ chỉ trong cùng loại vé; không tự chuyển người chờ sang loại vé khác còn chỗ.

## 16. Đề xuất chia task (chờ Huy duyệt)

Tách T4.1 (BE) cũ thành 2 task cho vừa một lần review / gõ lại; mã mới thêm cuối nhóm (T4.4).

| ID   | Việc                                                         | Phụ thuộc  |
|------|--------------------------------------------------------------|------------|
| T4.1 | BE: loại vé, mở / đóng đăng ký, xem công khai (UC09–UC11)    | D9, T3.2   |
| T4.4 | BE: đăng ký, quan tâm, duyệt, danh sách chờ, email (UC12–14) | T4.1       |
| T4.2 | FE Shell B: trang chủ, chi tiết, form đăng ký, của tôi       | T4.4       |
| T4.3 | FE Shell A: thẻ mở đăng ký, loại vé, duyệt, cột quan tâm     | T4.4       |

- T4.1 gồm: `TicketType` (bảng + `HeldCount`), mở / gia hạn / đóng / mở lại, trạng thái hiệu lực (BR42),
  `ConferenceNotDraft`, `RegistrationCloseLocked`, 3 API công khai đọc, 2 quyền mới.
- T4.4 gồm: `Registration`, `SessionInterest`, giữ chỗ + concurrency, đôn chờ, duyệt / từ chối nhiều dòng, 2 message
  + email, `interestCount` cho BTC, xóa phiên kèm dấu quan tâm.
- T4.2 và T4.3 độc lập nhau, làm lần lượt (mỗi lúc một task code).
