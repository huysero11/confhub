# G6 — Dịch vụ đi kèm: đặc tả UC20–UC28 (D11)

> **Huy duyệt 2026-12-22** (giao diện chỉnh tiếp khi code). Điểm Claude tự chọn gom ở mục 17.
> Nguồn: `docs/design/use-cases.md`, `docs/design/erd.md` mục 2, 6, `docs/design/scenario.md` B1, B3–B5, B9, B10,
> B14–B17, PROJECT.md mục 4, `docs/specs/g1-account.md`, `g3-conference.md`, `g4-registration.md`,
> `g5-scheduling.md` (mục 14 của mỗi file — phần để dành cho G6).
> Biểu đồ: `docs/diagrams/g6-*.puml` · Giao diện: `docs/ui/g6-services.html`.

## 1. Phạm vi

| UC   | Tên                                   | Tác nhân      | Task |
|------|---------------------------------------|---------------|------|
| UC20 | Quản lý tài khoản (duyệt, khóa / mở)  | Quản trị viên | T6.1 |
| UC21 | Quản lý danh mục dịch vụ              | Ban tổ chức   | T6.2 |
| UC22 | Chọn dịch vụ đi kèm và chế độ ăn      | Người tham dự | T6.2 |
| UC23 | Yêu cầu thiết bị cho phiên            | Diễn giả      | T6.2 |
| UC24 | Đặt dịch vụ cho phiên / khung giờ     | Ban tổ chức   | T6.2 |
| UC25 | Tổng hợp nhu cầu dịch vụ tự động      | Ban tổ chức   | T6.3 |
| UC26 | Gửi đơn đặt hàng, theo dõi trạng thái | Ban tổ chức   | T6.3 |
| UC27 | Xử lý đơn đặt hàng                    | Nhà cung cấp  | T6.4 |
| UC28 | Cập nhật trạng thái giao hàng         | Nhà cung cấp  | T6.4 |

**Luồng con:**
- UC20: danh sách + lọc · duyệt · từ chối · khóa · mở khóa · tạo tài khoản Nhân viên vận hành / Quản trị viên.
- UC21: thêm · sửa · xóa mặt hàng · khai số lượng có sẵn của thiết bị (phần để lại của UC04).
- UC22: chọn suất tùy chọn trong form đăng ký · sửa ở "Đăng ký của tôi". Chế độ ăn, dị ứng đã có từ G4 (BR54).
- UC23: gửi · sửa · rút yêu cầu thiết bị.
- UC24: gắn suất vào khung nghỉ · duyệt / từ chối yêu cầu thiết bị · BTC tự thêm thiết bị cho phiên.
- UC25: xem nhu cầu theo ngày · so với đơn hiện có.
- UC26: tạo đơn nháp theo nhà cung cấp · nhập số dự phòng · gửi · hủy · tính lại.
- UC27: xem đơn · xác nhận · từ chối kèm lý do · xác nhận lại khi số lượng đổi.
- UC28: đánh dấu từng dòng đã giao.

**Luồng cả nhóm:**

```
Danh mục (UC21) ─┬─ suất trong khung nghỉ (UC24) ── người tham dự chọn (UC22) ── Voucher ──┐
                 ├─ số thiết bị có sẵn (UC21) ──────────────────────────────────────┐      │
                 └─ yêu cầu thiết bị của phiên (UC23 → duyệt UC24) ─────────────────┤      │
                                    lịch đã công bố (G5) ───────────────────────────┤      │
                                                                                    ▼      ▼
      NCC xác nhận, giao (UC27–28) ◄── đơn theo từng NCC (UC26) ◄── tổng hợp nhu cầu (UC25)
                 ▲                                                         ▲
                 └────────── báo "6 → 4" ◄── tính lại (BR110) ◄── công bố lại lịch (UC19)
```

**Ngoài G6:**
- QR vé, QR voucher, quét voucher (`Voucher.RedeemedAt`) — G7 (UC29, UC31).
- Nhận hàng, bàn giao thiết bị vào phòng — G9 (UC47). Dự toán so với thực tế — G10 (UC51).
- Quản lý vai trò và quyền — G9 (UC45). Thông báo trong ứng dụng — G9 (UC43).

## 2. Dữ liệu

5 bảng mới + 2 cột mới ở `BreakSlots`. Sau G6: 22 bảng (P2 là 23 khi G7 thêm SessionCheckIn).

| Bảng                    | Cột dùng ở G6                                         | Task |
|-------------------------|-------------------------------------------------------|------|
| ServiceItem             | ConferenceId, Name_Vi/En, Kind, UnitPrice,            | T6.2 |
|                         | QuantityPerRoom, AvailableQuantity, SupplierId        |      |
| BreakSlot (thêm)        | ServiceItemId (null), IsServiceOptional               | T6.2 |
| SessionEquipmentRequest | SessionId, ServiceItemId, Quantity, Status            | T6.2 |
| Voucher                 | RegistrationId, BreakSlotId, Code                     | T6.2 |
| ServiceOrder            | ConferenceId, SupplierId, Number, Status, SentAt,     | T6.3 |
|                         | NeedsReview, Revision, RejectReason                   |      |
| ServiceOrderLine        | OrderId, ServiceItemId, ConferenceDayId, BreakSlotId, | T6.3 |
|                         | DietType, Allergies, Quantity, ExtraQuantity,         |      |
|                         | PreviousQuantity, UnitPrice, DeliveredAt              |      |

**Thay đổi so với `erd.md`** (đã cập nhật `erd.md`, `erd.puml`):
- **Bỏ bảng `RoomEquipment`**, thay bằng cột **`ServiceItem.AvailableQuantity`** — tổng số đã có sẵn ở nơi tổ chức
  (Huy chọn cách đơn giản 2026-12-22): thiết bị các phòng như nhau và chuyển qua lại được, không cần khai theo phòng.
- `ServiceItem.Name` → **`Name_Vi` + `Name_En` bắt buộc** (BR17): người tham dự và diễn giả nhìn thấy tên này.
- `ServiceOrder.Status` thêm **`Rejected`** + cột **`RejectReason`** (Huy chốt: NCC từ chối cả đơn kèm lý do).
- `ServiceOrderLine` thêm **`ExtraQuantity`** (Huy chốt: BTC nhập số dự phòng) và **`DeliveredAt`** (Huy chốt: giao
  theo từng dòng).
- `ServiceOrderLine.Variant` (chuỗi) → **`DietType` (null) + `Allergies`**: dùng lại đúng hai kiểu của
  `Registration`, giao diện dịch được vi / en; chuỗi tự do thì không dịch được.
- Thêm **`ServiceOrder.Number`** — số thứ tự đơn trong hội nghị ("Đơn 1", "Đơn 2"), unique (ConferenceId, Number):
  một NCC có thể có đơn bị từ chối / hủy rồi đơn mới, cần tên gọi để phân biệt. **`SentAt`** để NCC sắp danh sách.
- Thêm **`ServiceOrder.Revision`** — tăng 1 mỗi khi số lượng đổi, làm concurrency token: NCC không xác nhận nhầm số
  lượng họ chưa nhìn thấy (BR108).
- `Voucher.RedeemedAt` chưa tạo — thêm ở G7 (làm tăng dần theo nhóm).

**Khóa ngoại cần chú ý** (SQL Server không cho hai đường xóa theo — như G4, G5):
- `Voucher`: khung nghỉ CASCADE, đăng ký `ClientCascade` (giống `SessionInterest`).
- `SessionEquipmentRequest`: phiên CASCADE, mặt hàng NO ACTION.
- `BreakSlot.ServiceItemId`, mọi khóa ngoại của `ServiceOrderLine` trừ `OrderId`: NO ACTION, handler kiểm trước (BR111).
- Xóa hội nghị `Draft` phải vẫn chạy được khi đã có danh mục, suất khung nghỉ → test riêng ở T6.2.

**Trạng thái đơn** (`ServiceOrder.Status`, `g6-trang-thai-don.puml`):

| Từ                  | Sự kiện                        | Sang         | Ai làm        |
|---------------------|--------------------------------|--------------|---------------|
| (mới)               | Tạo đơn nháp từ nhu cầu (UC26) | `Draft`      | BTC           |
| `Draft`             | Tính lại, nhập dự phòng        | `Draft`      | BTC           |
| `Draft`             | Gửi                            | `Sent`       | BTC           |
| `Draft`             | Xóa                            | (xóa hẳn)    | BTC           |
| `Sent`              | Xác nhận                       | `Confirmed`  | NCC           |
| `Sent`              | Từ chối kèm lý do              | `Rejected`   | NCC           |
| `Sent`, `Confirmed` | Tính lại, số lượng đổi (1)     | (giữ nguyên) | Hệ thống, BTC |
| `Confirmed` (1)     | Xác nhận thay đổi              | `Confirmed`  | NCC           |
| `Confirmed` (1)     | Từ chối, chưa giao dòng nào    | `Rejected`   | NCC           |
| `Sent`, `Confirmed` | Hủy, chưa giao dòng nào        | `Cancelled`  | BTC           |
| `Confirmed`         | Giao xong dòng cuối            | `Delivered`  | NCC           |
| `Delivered`         | Bỏ đánh dấu một dòng           | `Confirmed`  | NCC           |

- (1) Đơn đang bật cờ `NeedsReview`; NCC xác nhận thì cờ tắt.
- `Rejected`, `Cancelled` là trạng thái cuối, giữ làm lịch sử. Đơn **còn hiệu lực** = `Draft`, `Sent`, `Confirmed`,
  `Delivered`; mỗi cặp (hội nghị, NCC) có tối đa một đơn còn hiệu lực (unique index có lọc).

**Trạng thái yêu cầu thiết bị** (`SessionEquipmentRequest.Status`): diễn giả gửi → `Pending` → BTC duyệt `Approved` /
từ chối `Rejected`; BTC tự thêm → `Approved` ngay; `Pending` thì diễn giả sửa / rút được.

**Trạng thái tài khoản:** đã vẽ ở `g1-account.md` mục 2, G6 cài các chuyển còn thiếu (`PendingApproval` → `Active` /
`Locked`, `Active` ↔ `Locked`).

## 3. Quy tắc nghiệp vụ

Đánh số tiếp G5 (BR62–BR85). BR16 (quyền + chủ sở hữu), BR17 (song ngữ), BR82 (`Finished` chỉ xem) áp cho mọi thao tác
của BTC trong nhóm này.

**Tài khoản (UC20)**
- **BR86 — Duyệt, từ chối:** chỉ tài khoản `PendingApproval`. Duyệt → `Active`; từ chối → `Locked`, bắt buộc nhập lý do
  (≤ 500). Cả hai đều gửi email; lý do chỉ nằm trong email, không lưu.
- **BR87 — Khóa, mở:** khóa `Active` → `Locked` và thu hồi mọi refresh token (access token còn dùng tới 15 phút — như
  BR13); mở `Locked` → `Active` (cả tài khoản từng bị từ chối). Không tự khóa chính mình (`CannotLockSelf`). Dữ liệu của
  người bị khóa (hội nghị, đơn hàng, phiên) giữ nguyên.
- **BR88 — Tạo tài khoản:** QT tạo `Staff` / `Admin` (hai vai trò không tự đăng ký — BR05): nhập email, họ tên, vai trò;
  tài khoản `Active` ngay với mật khẩu ngẫu nhiên, hệ thống gửi link đặt mật khẩu (token `ResetPassword`, hạn 24 giờ).
  QT không bao giờ biết mật khẩu; link hết hạn thì người đó tự bấm "Quên mật khẩu".
- **BR89 — Danh sách:** lọc theo vai trò, trạng thái; tìm theo họ tên / email / đơn vị; 20 dòng mỗi trang; mở trang thấy
  ngay tài khoản chờ duyệt.

**Danh mục dịch vụ (UC21)**
- **BR90 — Mặt hàng:** tên vi, en bắt buộc ≤ 100, tên vi không trùng trong hội nghị; loại `Consumable` (hàng tiêu hao,
  tính theo người) hoặc `Rental` (hàng cho thuê, tính theo phòng); đơn giá số nguyên đồng 0–100 000 000; nhà cung cấp là
  tài khoản `Active` vai trò NCC, chọn từ danh sách; chỉ hàng thuê có "số lượng mỗi phòng đang có phiên" 0–50
  (0 = chỉ thuê khi có yêu cầu, vd loa). Tối đa 30 mặt hàng mỗi hội nghị.
- **BR91 — Sửa, xóa:** loại không đổi được sau khi tạo; chỉ xóa mặt hàng chưa dùng ở đâu (`ServiceItemInUse`); không đổi
  NCC khi mặt hàng nằm trong đơn `Sent` / `Confirmed` / `Delivered` (`ServiceItemInActiveOrder`) — đơn bị từ chối / hủy
  thì đổi được. Sửa đơn giá chỉ ảnh hưởng đơn chưa gửi (BR105).
- **BR92 — Số có sẵn:** chỉ hàng thuê; tổng số nơi tổ chức đã có cho cả hội nghị, 0–1 000 (mặc định 0). Vd P101, P102 đã
  có máy chiếu → nhập 2.

**Suất trong khung nghỉ (UC24)**
- **BR93 — Gắn suất:** mỗi khung nghỉ tối đa một mặt hàng `Consumable` (`ServiceItemKindMismatch` nếu là hàng thuê),
  chế độ *Gồm trong vé* hoặc *Tự chọn*.
- **BR94 — Đổi khi đã có voucher:**
  - Chuyển sang *Gồm trong vé* → cấp voucher cho mọi người đã duyệt chưa có.
  - Chuyển sang *Tự chọn*, hoặc đổi mặt hàng → giữ voucher đang có.
  - Gỡ suất, xóa khung nghỉ, xóa ngày → xóa voucher của khung đó; hộp xác nhận nêu số voucher.
  - Khung *Tự chọn* thêm khi đã đóng đăng ký thì không ai chọn được nữa → giao diện cảnh báo, không chặn.

**Chọn suất, voucher (UC22)**
- **BR95 — Chọn suất tùy chọn:** trong form đăng ký, và sửa sau ở "Đăng ký của tôi" với cùng điều kiện như chế độ ăn
  (BR54: hội nghị còn nhận đăng ký, đăng ký chưa bị từ chối). Khung phải thuộc hội nghị và là *Tự chọn*
  (400 `BreakNotSelectable`). Mỗi lần lưu thay cả bộ.
- **BR96 — Voucher:** mỗi (đăng ký, khung nghỉ) tối đa một.
  - Khung *Gồm trong vé*: tạo khi đăng ký được duyệt (duyệt tay, tự duyệt, đôn chờ) bằng consumer thứ hai của
    `RegistrationApprovedMessage`.
  - Khung *Tự chọn*: tạo ngay khi người tham dự chọn; chỉ **có hiệu lực khi đăng ký `Approved`** (đếm suất, quét ở G7).
  - Mã voucher ngẫu nhiên như mã vé (BR58). Từ chối đăng ký thì xóa voucher của người đó.

**Yêu cầu thiết bị (UC23, UC24)**
- **BR97 — Diễn giả yêu cầu:** diễn giả đã nhận lời của phiên chọn mặt hàng `Rental` trong danh mục + số lượng 1–20
  **cần thêm ngoài mức chuẩn của phòng**. Mỗi (phiên, mặt hàng) một dòng (`EquipmentAlreadyRequested`). Chỉ sửa / rút khi
  `Pending`; mọi diễn giả đã nhận lời của phiên đều thấy và sửa được.
- **BR98 — BTC duyệt:** duyệt (đổi được số lượng trước khi duyệt) hoặc từ chối; BTC tự thêm cho phiên thì `Approved`
  ngay; BTC đổi được quyết định sau đó. Chỉ dòng `Approved` được cộng vào nhu cầu. Duyệt sau khi đã gửi đơn → bấm "Tính
  lại" (BR110).
  - **Nhắc BTC** (Huy chốt 2026-12-24): thẻ ở "Hội nghị của tôi" có dòng "Cần xử lý" nêu số đăng ký và số yêu cầu thiết bị
    chờ duyệt, bấm là sang đúng trang; mục Dịch vụ ở menu có số chờ duyệt. Hội nghị đã kết thúc thì không nhắc. Chuông thông
    báo để G9 (UC43).

**Tổng hợp nhu cầu (UC25)**
- **BR99 — Khi nào:** hội nghị `Scheduled` (có bản lịch công bố); khác → 422 `ScheduleNotPublished`. Nhu cầu là phép
  tính từ dữ liệu hiện tại, không lưu.
- **BR100 — Hàng tiêu hao = phép cộng:** với mỗi khung nghỉ có suất, đếm voucher của đăng ký `Approved`, tách dòng theo
  (chế độ ăn, bộ dị ứng). Vd nghỉ trưa ngày 1: 234 mặn · 12 mặn không hải sản · 41 chay.
- **BR101 — Hàng cho thuê = đỉnh đồng thời − có sẵn:** tính riêng từng mặt hàng, từng ngày, theo bản `Published`:
  - Cần tại một lúc = cộng qua các phiên đang chạy: số mỗi phòng + số yêu cầu đã duyệt của phiên đó.
  - Đỉnh của ngày = giá trị lớn nhất trong ngày. Chỉ cần xét các giờ bắt đầu phiên (số cần chỉ tăng ở những lúc đó);
    phiên kết thúc đúng lúc phiên khác bắt đầu thì không tính chồng (PROJECT 6.6 ý 2).
  - Thuê = max(0, đỉnh của ngày − số có sẵn).
- **BR102 — So với đơn:** bảng nhu cầu hiện cạnh nhau: cần · đã đặt · lệch. Lệch khác 0 thì nhắc "Tính lại".

Ví dụ BR101 (ngày 1, lúc 09:00 cả 3 phòng có phiên; có sẵn 2 máy chiếu; một phiên được duyệt thêm 1 loa):

| Mặt hàng  | Mỗi phòng | Cần lúc 09:00 | Có sẵn | Thuê |
|-----------|-----------|---------------|--------|------|
| Máy chiếu | 1         | 3 × 1 = 3     | 2      | 1    |
| Micro     | 2         | 3 × 2 = 6     | 0      | 6    |
| Loa       | 0         | 0 + 1 = 1     | 0      | 1    |

**Đơn hàng (UC26)**
- **BR103 — Tạo đơn nháp:** một nút "Tạo / tính lại đơn": gom nhu cầu theo NCC của mặt hàng. NCC chưa có đơn còn hiệu lực
  → tạo `Draft`; đã có `Draft` → cập nhật số lượng; đã có `Sent` / `Confirmed` → BR110; `Delivered` → không đụng tới.
  Mặt hàng nhu cầu 0 thì không có dòng.
- **BR104 — Số dự phòng** (Huy chốt 2026-12-22): khi đơn còn `Draft`, BTC nhập thêm 0–1 000 cho từng dòng. Số đặt = tổng
  hợp + dự phòng (234 + 6 = 240). Tính lại chỉ đổi phần tổng hợp, giữ phần dự phòng; phần tổng hợp về 0 thì số đặt là 0.
- **BR105 — Gửi:** đơn `Draft` có ≥ 1 dòng số đặt > 0 (`OrderEmpty`) → `Sent`, chốt đơn giá từng dòng theo danh mục lúc
  gửi, email NCC. Đơn đã gửi không sửa tay; chỉ đổi qua tính lại.
- **BR106 — Hủy, xóa:** `Draft` thì xóa hẳn; `Sent` / `Confirmed` chưa giao dòng nào thì hủy, email NCC
  (`OrderHasDeliveredLines` nếu đã giao).

**Nhà cung cấp (UC27, UC28)**
- **BR107 — Chỉ thấy đơn của mình** và khác `Draft`; đơn khác → 404 (như BR16). Đơn hiện: hội nghị, địa điểm, tên + email
  BTC, các dòng gom theo ngày, giờ cần hàng (suất ăn: giờ bắt đầu khung nghỉ; thiết bị: giờ mở cửa ngày đó), tổng tiền.
- **BR108 — Xác nhận / từ chối** (Huy chốt 2026-12-22: từ chối cả đơn, kèm lý do ≤ 500):
  - Xác nhận kèm `revision` NCC đang nhìn thấy; đơn vừa được tính lại → 409 `ConcurrencyConflict`, giao diện tải lại.
  - Từ chối → email BTC kèm lý do; BTC đổi NCC của mặt hàng (BR91) rồi tạo đơn mới (BR103).
- **BR109 — Giao hàng** (Huy chốt 2026-12-22: theo từng dòng): đánh dấu / bỏ đánh dấu "Đã giao" từng dòng khi đơn
  `Confirmed` hoặc `Delivered` và không có thay đổi chờ xác nhận (`OrderNeedsReview`). Mọi dòng số đặt > 0 đã giao →
  `Delivered`. Vẫn làm được sau khi hội nghị `Finished` (job chuyển trạng thái ngay sau ngày cuối).

**Tính lại (UC26, UC28)**
- **BR110 — Khi nhu cầu đổi** (Huy chốt 2026-12-22):
  - **Lịch công bố lại → tự động**, chỉ hàng thuê: consumer của `ScheduleChangedMessage` tính lại các đơn còn hiệu lực
    theo bản đang `Published`. Chưa có đơn nào thì không làm gì.
  - **Suất ăn, yêu cầu thiết bị, danh mục đổi → BTC bấm "Tạo / tính lại đơn"** (cả hai loại hàng); tránh gửi NCC một email
    mỗi lần duyệt thêm một người.
  - Dòng của đơn đã gửi bị đổi: `PreviousQuantity` = số NCC biết gần nhất (tính lại nhiều lần vẫn giữ số đầu; quay về
    đúng số đó thì xóa dấu), bật `NeedsReview`, tăng `Revision`, email NCC "Micro ngày 2: 6 → 4". Không dòng nào đổi thì
    không gửi email.
  - Dòng mới: 0 → n; dòng hết nhu cầu: n → 0, giữ lại để NCC thấy. Không đụng dòng đã giao và dòng của ngày đã qua.
  - Hàng của NCC chưa có đơn còn hiệu lực: tính lại tự động không tự tạo đơn, chỉ hiện lệch ở bảng nhu cầu (BR102).
- **BR111 — Dữ liệu đang nằm trong đơn đã gửi** (409 `UsedInServiceOrder`):
  - Không xóa ngày, khung nghỉ có dòng trong đơn khác `Draft` (kể cả đơn đã hủy — giữ lịch sử đơn).
  - Không đổi / gỡ suất của khung có dòng trong đơn `Sent` / `Confirmed` / `Delivered`.
  - Dòng trong đơn `Draft` thì bị xóa theo. Xóa phòng, phiên: cho phép (đơn không trỏ tới).
- **BR112 — `Finished`:** BTC chỉ xem; NCC chỉ còn đánh dấu giao hàng (BR109).

**Sửa quy tắc của nhóm trước:** BR05 (G1: cách có tài khoản Staff / Admin) · BR23, BR25 (G3: xóa khung nghỉ / ngày kèm
voucher, chặn khi có đơn) · BR54 (G4: thêm suất tùy chọn) · BR57 (G4: từ chối xóa cả voucher).

## 4. UC20 — Quản lý tài khoản

| Mục            | Nội dung                                                      |
|----------------|---------------------------------------------------------------|
| Tác nhân       | Quản trị viên                                                 |
| Mục tiêu       | Chỉ BTC / NCC đã duyệt vào được; chặn tài khoản có vấn đề     |
| Tiền điều kiện | Quyền `Account.Manage`                                        |
| Hậu điều kiện  | Trạng thái đổi; người đó nhận email (duyệt, từ chối, tạo mới) |
| Kích hoạt      | Đăng nhập bằng tài khoản QT → `/admin/accounts`               |

**Luồng chính — Duyệt:**
1. QT mở `/admin/accounts`, mặc định lọc "Chờ duyệt" (họ tên, email, vai trò, đơn vị, ngày đăng ký).
2. QT bấm "Duyệt" ở một dòng.
3. Hệ thống kiểm BR86, chuyển `Active`, ghi sự kiện email vào outbox cùng giao dịch.
4. Dòng rời danh sách chờ; người được duyệt nhận email có link đăng nhập.

**Luồng con:** từ chối (hộp nhập lý do) · khóa (hỏi xác nhận) · mở khóa · tạo tài khoản (BR88).
**Ngoại lệ:** **E1** trạng thái vừa bị QT khác đổi → 422 `InvalidAccountStatus` · **E2** tự khóa mình → 422
`CannotLockSelf` · **E3** email đã có → 409 `EmailTaken` · **E4** tạo vai trò khác Staff / Admin → 400 `Validation`.

## 5. UC21 — Quản lý danh mục dịch vụ

| Mục            | Nội dung                                                     |
|----------------|--------------------------------------------------------------|
| Tác nhân       | Ban tổ chức                                                  |
| Mục tiêu       | Khai mặt hàng cần đặt, ai cung cấp, giá, đã có sẵn bao nhiêu |
| Tiền điều kiện | Là chủ hội nghị, quyền `Service.Manage`; có ≥ 1 NCC `Active` |
| Hậu điều kiện  | Danh mục được lưu, dùng được ở UC22–UC26                     |
| Kích hoạt      | Mục "Dịch vụ" trong sidebar hội nghị → tab "Danh mục"        |

**Luồng chính:** 1. BTC bấm "Thêm mặt hàng" → 2. chọn loại (hộp giải thích khác nhau giữa hai loại), nhập tên, đơn giá,
NCC; hàng thuê thêm "Số lượng mỗi phòng" và "Có sẵn" → 3. hệ thống kiểm BR90, lưu → 4. bảng hiện dòng mới.
**Ngoại lệ:** **E1** trùng tên → 409 `ServiceItemNameTaken` · **E2** quá 30 → 422 `TooManyServiceItems` · **E3** NCC không
hợp lệ → 400 `SupplierNotFound` · **E4** xóa / đổi NCC khi đang dùng → 409 `ServiceItemInUse` /
`ServiceItemInActiveOrder`.

## 6. UC22 — Chọn dịch vụ đi kèm

| Mục            | Nội dung                                             |
|----------------|------------------------------------------------------|
| Tác nhân       | Người tham dự                                        |
| Mục tiêu       | Đăng ký đúng các suất mình sẽ dùng để BTC đặt đủ     |
| Tiền điều kiện | Như UC12 (đăng ký mới) hoặc BR54 (sửa)               |
| Hậu điều kiện  | Voucher của các khung tự chọn = bộ vừa chọn          |
| Kích hoạt      | Form đăng ký, thẻ "Suất ăn"; trang "Đăng ký của tôi" |

**Luồng chính:**
1. Thẻ "Suất ăn" của form đăng ký (mở rộng thẻ "Chế độ ăn" của G4) liệt kê theo ngày: suất gồm trong vé (tick sẵn,
   khóa) và suất tự chọn (tick được).
2. Người tham dự chọn chế độ ăn, dị ứng, tick suất tự chọn, gửi cùng đơn đăng ký.
3. Hệ thống kiểm BR95, lưu voucher tự chọn trong cùng giao dịch với đăng ký.
4. Khi đăng ký được duyệt, consumer cấp voucher cho các khung gồm trong vé (BR96).

**Luồng phụ:** hội nghị không có suất nào → thẻ chỉ còn chế độ ăn như G4.
**Ngoại lệ:** **E1** khung không hợp lệ → 400 `BreakNotSelectable` · **E2** hết hạn sửa → 422 `RegistrationNotOpen`.

## 7. UC23 — Yêu cầu thiết bị cho phiên

| Mục            | Nội dung                                                            |
|----------------|---------------------------------------------------------------------|
| Tác nhân       | Diễn giả (đã nhận lời)                                              |
| Mục tiêu       | Phiên của mình có đủ thiết bị ngoài mức chuẩn của phòng             |
| Tiền điều kiện | Lời mời `Accepted`; hội nghị chưa `Finished`; danh mục có hàng thuê |
| Hậu điều kiện  | Yêu cầu `Pending` chờ BTC                                           |
| Kích hoạt      | Trang "Lời mời trình bày" → nút "Thiết bị" ở phiên đã nhận lời      |

**Luồng chính:** 1. mở ngăn kéo, thấy thiết bị chuẩn mỗi phòng và các yêu cầu đã gửi → 2. chọn mặt hàng, số lượng, gửi →
3. hệ thống kiểm BR97, lưu `Pending` → 4. BTC duyệt (UC24), trạng thái hiện ở đây.
**Ngoại lệ:** **E1** không phải diễn giả đã nhận lời → 404 · **E2** đã có yêu cầu cùng mặt hàng → 409
`EquipmentAlreadyRequested` · **E3** sửa / rút khi đã xử lý → 422 `RequestAlreadyReviewed`.

## 8. UC24 — Đặt dịch vụ cho phiên / khung giờ

| Mục            | Nội dung                                                           |
|----------------|--------------------------------------------------------------------|
| Tác nhân       | Ban tổ chức                                                        |
| Mục tiêu       | Quyết định khung nghỉ nào phục vụ gì, phiên nào được thêm thiết bị |
| Tiền điều kiện | Quyền `Service.Manage`; danh mục đã có mặt hàng                    |
| Hậu điều kiện  | Khung nghỉ có suất; yêu cầu thiết bị được xử lý                    |
| Kích hoạt      | Trang Dịch vụ, tab "Suất trong khung nghỉ" / "Yêu cầu thiết bị"    |

**Luồng chính — Gắn suất:** 1. tab liệt kê khung nghỉ theo ngày → 2. BTC chọn mặt hàng và chế độ cho một khung → 3. hệ
thống kiểm BR93, BR94, BR111, lưu; khung gồm trong vé thì cấp bù voucher ở nền.
**Luồng chính — Duyệt yêu cầu:** 1. tab liệt kê yêu cầu (phiên, diễn giả, mặt hàng, số lượng), `Pending` lên đầu → 2. BTC
duyệt / từ chối, hoặc "Thêm cho phiên" (BR98).
**Ngoại lệ:** **E1** gắn hàng thuê vào khung nghỉ → 422 `ServiceItemKindMismatch` · **E2** khung có trong đơn đã gửi → 409
`UsedInServiceOrder`.

## 9. UC25, UC26 — Tổng hợp nhu cầu, đặt hàng

| Mục            | Nội dung                                              |
|----------------|-------------------------------------------------------|
| Tác nhân       | Ban tổ chức                                           |
| Mục tiêu       | Đặt đúng số lượng, đúng NCC mà không phải tự cộng tay |
| Tiền điều kiện | Hội nghị `Scheduled` (BR99); quyền `Service.Manage`   |
| Hậu điều kiện  | Mỗi NCC liên quan có một đơn; đơn đã gửi có email     |
| Kích hoạt      | Mục "Đơn dịch vụ" trong sidebar hội nghị              |

**Luồng chính:**
1. BTC mở `/manage/conferences/:id/service-orders`; phần trên là bảng nhu cầu theo ngày (BR100–BR102), mỗi dòng xem được
   cách tính ("đỉnh lúc 09:00: cần 3, có sẵn 2").
2. BTC bấm "Tạo / tính lại đơn" → hệ thống tạo đơn nháp cho từng NCC (BR103).
3. BTC mở một đơn, nhập số dự phòng (BR104), xem tổng tiền dự toán, bấm "Gửi" (BR105).
4. Danh sách đơn hiện trạng thái, "Chờ xác nhận lại", tiến độ giao (3/5 dòng).

**Luồng con:** hủy / xóa đơn (BR106) · xử lý đơn bị từ chối: xem lý do → đổi NCC ở danh mục → tạo đơn mới · tính lại sau
khi có đơn (BR110).
**Ngoại lệ:** **E1** chưa công bố lịch → 422 `ScheduleNotPublished` · **E2** gửi đơn rỗng → 422 `OrderEmpty` · **E3** thao
tác không hợp trạng thái → 422 `InvalidOrderStatus` · **E4** đã giao một phần → 422 `OrderHasDeliveredLines`.

## 10. UC27, UC28 — Nhà cung cấp xử lý và giao hàng

| Mục            | Nội dung                                                     |
|----------------|--------------------------------------------------------------|
| Tác nhân       | Nhà cung cấp                                                 |
| Mục tiêu       | Biết cần giao gì, bao nhiêu, khi nào, ở đâu; báo lại cho BTC |
| Tiền điều kiện | Quyền `ServiceOrder.Fulfill`; có đơn gửi tới mình            |
| Hậu điều kiện  | Đơn `Confirmed` / `Rejected` / `Delivered`                   |
| Kích hoạt      | Link trong email; đăng nhập NCC → `/supplier/orders`         |

**Luồng chính:**
1. NCC mở `/supplier/orders`: đơn cần xử lý (mới, chờ xác nhận lại) lên đầu.
2. Mở đơn (BR107), bấm "Xác nhận" (BR108).
3. Tới ngày, NCC đánh dấu từng dòng "Đã giao" (BR109); xong dòng cuối thì đơn `Delivered`.

**Luồng phụ — Số lượng đổi:** lịch công bố lại → NCC nhận email, mở đơn thấy dòng đổi "6 → 4" → "Xác nhận thay đổi"
hoặc từ chối.
**Ngoại lệ:** **E1** đơn vừa đổi lúc bấm xác nhận → 409 `ConcurrencyConflict` · **E2** giao khi còn thay đổi chờ xác
nhận → 422 `OrderNeedsReview` · **E3** đơn đã hủy → 422 `InvalidOrderStatus` · **E4** đơn của NCC khác → 404.

## 11. API

Quy ước lỗi như G3 mục 10.

**Quản trị viên** — gốc `/api/admin/accounts` (viết tắt `…`), quyền `Account.Manage` — T6.1.

| Method | Route                | Việc                                      |
|--------|----------------------|-------------------------------------------|
| GET    | `…`                  | Danh sách, lọc, phân trang + số chờ duyệt |
| POST   | `…`                  | Tạo Staff / Admin                         |
| POST   | `…/{userId}/approve` | Duyệt                                     |
| POST   | `…/{userId}/reject`  | Từ chối `{ reason }`                      |
| POST   | `…/{userId}/lock`    | Khóa                                      |
| POST   | `…/{userId}/unlock`  | Mở khóa                                   |

**Ban tổ chức** — gốc `/api/manage/conferences/{id}` (viết tắt `…`), quyền `Service.Manage`.

| Method      | Route                                  | Việc                   | Task |
|-------------|----------------------------------------|------------------------|------|
| GET         | `…/suppliers`                          | NCC `Active` để chọn   | T6.2 |
| GET, POST   | `…/service-items`                      | Danh mục, thêm         | T6.2 |
| PUT, DELETE | `…/service-items/{i}`                  | Sửa, xóa               | T6.2 |
| PUT, DELETE | `…/days/{d}/breaks/{b}/service`        | Gắn, gỡ suất           | T6.2 |
| GET, POST   | `…/equipment-requests`                 | Danh sách, BTC tự thêm | T6.2 |
| PUT         | `…/equipment-requests/{q}/review`      | Duyệt / từ chối        | T6.2 |
| GET         | `…/service-demand`                     | Nhu cầu + so với đơn   | T6.3 |
| GET         | `…/service-orders`                     | Danh sách đơn          | T6.3 |
| POST        | `…/service-orders/sync`                | Tạo / tính lại đơn (1) | T6.3 |
| GET, DELETE | `…/service-orders/{o}`                 | Chi tiết; xóa đơn nháp | T6.3 |
| PUT         | `…/service-orders/{o}/lines/{l}/extra` | Số dự phòng            | T6.3 |
| POST        | `…/service-orders/{o}/send`            | Gửi                    | T6.3 |
| POST        | `…/service-orders/{o}/cancel`          | Hủy                    | T6.3 |

- (1) T6.3 làm phần đơn nháp; T6.4 thêm phần đơn đã gửi (BR110).

**Nhà cung cấp** — gốc `/api/supplier/orders` (viết tắt `…`), quyền `ServiceOrder.Fulfill` — T6.4.

| Method | Route                      | Việc                           |
|--------|----------------------------|--------------------------------|
| GET    | `…`                        | Đơn của tôi                    |
| GET    | `…/{o}`                    | Chi tiết                       |
| POST   | `…/{o}/confirm`            | Xác nhận `{ revision }`        |
| POST   | `…/{o}/reject`             | Từ chối `{ revision, reason }` |
| PUT    | `…/{o}/lines/{l}/delivery` | `{ isDelivered }`              |

**Diễn giả, người tham dự** — gốc `/api/me` (viết tắt `…`), chỉ cần đăng nhập.

| Method      | Route                                   | Việc                        | Task |
|-------------|-----------------------------------------|-----------------------------|------|
| GET, POST   | `…/speaking/sessions/{s}/equipment`     | Xem, gửi yêu cầu            | T6.2 |
| PUT, DELETE | `…/speaking/sessions/{s}/equipment/{q}` | Sửa, rút                    | T6.2 |
| PUT         | `…/registrations/{conferenceId}/meals`  | Suất tự chọn `{ breakIds }` | T6.2 |

**Bổ sung API cũ (T6.2):** `POST /api/conferences/{id}/registrations` thêm `optionalBreakIds`; chi tiết hội nghị công khai
thêm suất của từng khung nghỉ; `GET /api/me/registrations/{conferenceId}` thêm suất gồm trong vé + suất đã chọn.

**Mã lỗi mới:**

| code                        | HTTP | Khi nào                                         |
|-----------------------------|------|-------------------------------------------------|
| `CannotLockSelf`            | 422  | QT tự khóa mình (BR87)                          |
| `ServiceItemNameTaken`      | 409  | Trùng tên mặt hàng (BR90)                       |
| `TooManyServiceItems`       | 422  | Quá 30 mặt hàng (BR90)                          |
| `ServiceItemInUse`          | 409  | Xóa mặt hàng đang dùng (BR91)                   |
| `ServiceItemInActiveOrder`  | 409  | Đổi NCC khi có đơn đã gửi (BR91)                |
| `ServiceItemKindMismatch`   | 422  | Sai loại hàng (BR93, BR97)                      |
| `EquipmentAlreadyRequested` | 409  | Trùng yêu cầu trong phiên (BR97)                |
| `RequestAlreadyReviewed`    | 422  | Diễn giả sửa yêu cầu đã xử lý (BR97)            |
| `ScheduleNotPublished`      | 422  | Tổng hợp khi chưa công bố lịch (BR99)           |
| `OrderEmpty`                | 422  | Gửi đơn không có số lượng (BR105)               |
| `InvalidOrderStatus`        | 422  | Thao tác không hợp trạng thái đơn               |
| `OrderHasDeliveredLines`    | 422  | Hủy / từ chối đơn đã giao một phần              |
| `OrderNeedsReview`          | 422  | Giao khi chưa xác nhận thay đổi (BR109)         |
| `UsedInServiceOrder`        | 409  | Xóa / đổi khung nghỉ, ngày có trong đơn (BR111) |

- Lỗi 400 theo dữ liệu: `SupplierNotFound`, `ServiceItemNotInConference`, `BreakNotSelectable`.
- Dùng lại: `NotFound`, `ConferenceFinished`, `InvalidAccountStatus`, `EmailTaken`, `ConcurrencyConflict`,
  `RegistrationNotOpen`.

## 12. Quyền, sự kiện và email

| Quyền mới              | Vai trò     | UC                     |
|------------------------|-------------|------------------------|
| `Account.Manage`       | `Admin`     | UC20                   |
| `Service.Manage`       | `Organizer` | UC21, UC24, UC25, UC26 |
| `ServiceOrder.Fulfill` | `Supplier`  | UC27, UC28             |

UC22, UC23 chỉ cần đăng nhập, handler kiểm đăng ký / lời mời là của người gọi.

| Message (RabbitMQ)                    | Phát khi                    | Consumer G6            |
|---------------------------------------|-----------------------------|------------------------|
| `SendAccountReviewResultEmailMessage` | Duyệt / từ chối tài khoản   | Email kết quả          |
| `SendAccountCreatedEmailMessage`      | QT tạo Staff / Admin        | Email đặt mật khẩu     |
| `RegistrationApprovedMessage` (2)     | Đăng ký được duyệt          | Cấp voucher            |
| `BreakServiceIncludedMessage`         | Khung đổi sang gồm trong vé | Cấp bù voucher         |
| `ScheduleChangedMessage` (2)          | Công bố lịch                | Tính lại đơn hàng thuê |
| `SendSupplierOrderEmailMessage`       | Gửi / đổi / hủy đơn         | Email NCC              |
| `SendOrderRejectedEmailMessage`       | NCC từ chối                 | Email BTC              |

- (2) Có từ G4 / G5, đang gửi email; G6 thêm consumer thứ hai.
- Đây là chỗ thấy rõ lý do dùng RabbitMQ (PROJECT mục 8): một sự kiện `ScheduleChanged` có hai bên nghe độc lập; tính đơn
  lỗi thì email lịch vẫn đi, và ngược lại. G5 không phải sửa dòng nào.
- Mỗi consumer chạy lại được: cấp voucher bỏ qua khung đã có; tính lại lần hai không thấy khác biệt thì không đổi gì.
- Consumer tính theo bản đang `Published` lúc chạy, không theo bản ghi trong message (công bố liên tiếp hai lần vẫn đúng).
- Tạo Staff / Admin có email riêng, không dùng lại `PasswordResetRequested` của G1: email đó ghi "nếu bạn không yêu cầu,
  hãy bỏ qua". Email song ngữ vi + en như các nhóm trước.

## 13. Biểu đồ

Thư mục: `docs/diagrams/`. Đã viết 2026-12-22, **chưa render thử**.

| File                           | Loại       | Nội dung                              |
|--------------------------------|------------|---------------------------------------|
| `g6-uc-dich-vu.puml`           | Ca sử dụng | UC20–UC28 theo tác nhân               |
| `g6-erd-dich-vu.puml`          | ERD        | 5 bảng G6 + các bảng liên quan        |
| `g6-trang-thai-don.puml`       | Trạng thái | Vòng đời `ServiceOrder`               |
| `g6-hd-duyet-tai-khoan.puml`   | Hoạt động  | UC20                                  |
| `g6-hd-chon-suat.puml`         | Hoạt động  | UC22 + cấp voucher                    |
| `g6-hd-yeu-cau-thiet-bi.puml`  | Hoạt động  | UC23 + duyệt ở UC24                   |
| `g6-hd-tong-hop-dat-hang.puml` | Hoạt động  | UC25, UC26                            |
| `g6-hd-ncc-xu-ly-don.puml`     | Hoạt động  | UC27, UC28                            |
| `g6-td-cap-voucher.puml`       | Tuần tự    | Duyệt → outbox → 2 consumer           |
| `g6-td-tong-hop.puml`          | Tuần tự    | Tính nhu cầu, tạo đơn theo NCC        |
| `g6-td-tinh-lai-don.puml`      | Tuần tự    | Công bố lại → tính lại → NCC xác nhận |

## 14. Giao diện

Mockup: `docs/ui/g6-services.html` (đổi sáng / tối, vi / en, máy tính / điện thoại).

`…` = `/manage/conferences/:id`.

| Route                             | Màn hình                                 | Shell |
|-----------------------------------|------------------------------------------|-------|
| `/admin/accounts`                 | Tài khoản: chờ duyệt, danh sách, tạo mới | A     |
| `…/services`                      | Dịch vụ: 3 tab                           | A     |
| `…/service-orders`                | Nhu cầu + danh sách đơn                  | A     |
| `…/service-orders/:orderId`       | Chi tiết đơn (BTC)                       | A     |
| `/supplier/orders`                | Đơn hàng của tôi                         | A     |
| `/supplier/orders/:orderId`       | Chi tiết đơn (NCC)                       | A     |
| `/conferences/:id/register`       | Form đăng ký: thẻ "Suất ăn"              | B     |
| `/me/registrations/:conferenceId` | Sửa suất tự chọn                         | B     |
| `/me/speaking`                    | Ngăn kéo "Thiết bị" ở mỗi phiên          | B     |

- 3 tab trang Dịch vụ: Danh mục · Suất trong khung nghỉ · Yêu cầu thiết bị (số chờ duyệt).
- Sidebar hội nghị thêm **Dịch vụ**, **Đơn dịch vụ** (chấm đỏ khi có đơn bị từ chối hoặc lệch nhu cầu).
- Shell A lần đầu dùng cho QT và NCC: sidebar đổi theo `/admin`, `/supplier`; `roleLandingPaths` sửa `Admin` →
  `/admin/accounts`, `Supplier` → `/supplier/orders`; menu tài khoản thêm lối vào tương ứng.
- Số lượng đổi hiện "6 → 4": số cũ gạch ngang + số mới đậm, có chữ cho trình đọc màn hình, không chỉ dựa vào màu.

## 15. Giới hạn chấp nhận

- Hàng thuê tính theo ngày (bộ / ngày), không theo buổi; giả định thiết bị chuyển được giữa các phòng và chuyển kịp giữa
  hai phiên sát giờ. Máy gắn cố định, không chuyển được thì kết quả có thể thiếu → BTC bù bằng số dự phòng.
- Mỗi khung nghỉ một loại suất (ERD mục 10); suất tự chọn không thu thêm tiền (thanh toán ngoài phạm vi).
- NCC phải có tài khoản được duyệt; diễn giả chỉ yêu cầu được thiết bị có trong danh mục.
- Đơn đã gửi không sửa tay số dự phòng: hủy rồi tạo đơn mới.
- Khung nghỉ / ngày từng nằm trong đơn đã gửi thì không xóa được, kể cả khi đơn đã hủy (giữ lịch sử đơn).
- Đơn `Delivered` không tính lại; nhu cầu phát sinh sau đó chỉ hiện ở cột "lệch".
- Khóa tài khoản NCC không tự hủy đơn đang có; BTC tự hủy và đặt nơi khác.

## 16. Chia task

Giữ đúng 4 task của `plan/README.md`; mỗi task làm **trọn BE + FE** của phần mình, xong là chạy thử được trên giao diện.

| ID   | Việc                                        | Phụ thuộc  | Cỡ  |
|------|---------------------------------------------|------------|-----|
| T6.1 | QT quản lý tài khoản (UC20)                 | D11, T1.2  | Nhỏ |
| T6.2 | Danh mục, suất, voucher, thiết bị (UC21–24) | T4.1, T6.1 | Lớn |
| T6.3 | Tổng hợp nhu cầu + gửi đơn (UC25–26)        | T6.2, T5.2 | Vừa |
| T6.4 | NCC xử lý đơn + tính lại (UC27–28)          | T6.3, T5.4 | Vừa |

- **T6.1** — BE: 6 API, thu hồi phiên khi khóa, email kết quả, quyền `Account.Manage`. FE: trang tài khoản, sidebar
  `/admin`. *Chạy thử:* đăng ký một BTC mới → duyệt → đăng nhập được; khóa → lần làm mới phiên kế tiếp bị đẩy ra.
- **T6.2** — lớn nhất, gõ lại theo 4 nhóm: danh mục → suất khung nghỉ → chọn suất + voucher → yêu cầu thiết bị.
  BE: 3 bảng + 2 cột, quyền `Service.Manage`, consumer cấp voucher, mở rộng API đăng ký, tài khoản mẫu NCC thứ hai
  (thiết bị). FE: trang Dịch vụ, thẻ "Suất ăn" ở form đăng ký, ngăn kéo "Thiết bị" của diễn giả.
  *Chạy thử:* khai danh mục kịch bản B3–B5 → đăng ký → duyệt → có voucher các khung gồm trong vé.
- **T6.3** — BE: bộ tính nhu cầu là lớp thuần (không CSDL) để test bằng ví dụ BR101; `ServiceOrder` + dòng. FE: trang Đơn
  dịch vụ, chi tiết đơn của BTC. *Chạy thử:* kịch bản B15 ra đúng thuê 1 máy chiếu, 6 micro, 1 loa.
- **T6.4** — BE: quyền `ServiceOrder.Fulfill`, `Revision`, consumer `ScheduleChanged`, `PreviousQuantity`, `NeedsReview`.
  FE: trang đơn của NCC, sidebar `/supplier`. *Chạy thử:* xếp lại + công bố → đơn micro 6 → 4, NCC nhận email.
- **Cắt nếu chậm** (plan mục 3): bỏ UC23 (diễn giả yêu cầu; BTC vẫn tự thêm được) → bỏ giao theo dòng. Giữ T6.3.

## 17. Điểm Claude tự chọn

1. **QT tạo được tài khoản Staff / Admin** (BR88). Tên UC20 chỉ ghi "duyệt, khóa / mở", nhưng G1 đã hẹn việc này cho UC20
   và G7 cần nhân viên vận hành thật.
2. **Chỉ đặt hàng sau khi công bố lịch** (BR99), kể cả suất ăn — Huy đồng ý 2026-12-22.
3. **Thiết bị có sẵn khai một con số chung cho cả hội nghị** (BR92, BR101) — Huy chốt 2026-12-22.
4. **NCC chọn từ danh sách** mọi NCC `Active` (BR90), không mời qua email như diễn giả.
