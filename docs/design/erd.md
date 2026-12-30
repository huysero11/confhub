# ERD — thiết kế cơ sở dữ liệu (T0.4)

> Trạng thái: **đã chốt 2026-09-25**. Đã vẽ `docs/diagrams/erd.puml` (P1–P3, 27 bảng nghiệp vụ) 2026-09-29.
> Khớp 57 UC trong `use-cases.md`.
> **Nguyên tắc:** chỉ tách bảng khi có quan hệ 1–N / N–N thật hoặc vòng đời riêng; **chỉ giữ cột mà một UC hoặc thuật toán thực sự dùng**. Cột suy ra được từ dữ liệu khác thì không lưu.

## 0. Quy ước chung

| Quy ước | Nội dung |
|---|---|
| Cột mặc định | Mọi bảng có `Id` (Guid) và `CreatedAt` — không liệt kê lại. Bảng nối N–N dùng khóa ghép, không có `Id` |
| Song ngữ | Chỉ nội dung công khai do BTC nhập: tên/mô tả hội nghị, tên track, tiêu đề/tóm tắt phiên có cặp `_Vi` / `_En`. **Tên / tiêu đề: cả `_Vi` và `_En` bắt buộc; mô tả / tóm tắt: tùy chọn nhưng đủ cặp** (Huy chốt 2026-11-06) |
| Enum | Lưu dạng chuỗi |
| Mã QR | Chuỗi ngẫu nhiên khó đoán, không dùng Id → chống làm giả |
| Bí mật | Mật khẩu, token chỉ lưu bản băm |

Kiểu dữ liệu: **Guid** (khóa), **chuỗi**, **số nguyên**, **số thực**, **tiền** (decimal), **ngày**, **giờ**, **thời điểm** (ngày + giờ), **logic** (true/false), **vector** (mảng số thực, varbinary).

---

## 1. Người dùng (P1 — 4 bảng)

**User** — tài khoản mọi tác nhân
| Cột | Kiểu | Mô tả |
|---|---|---|
| Email | chuỗi, unique | Đăng nhập, nhận email thông báo |
| PasswordHash | chuỗi | Mật khẩu đã băm |
| FullName | chuỗi | Họ tên |
| RoleId | FK → Role | Vai trò |
| Organization | chuỗi, null | Đơn vị công tác; bắt buộc với BTC/NCC (D7); với nhà cung cấp là tên công ty. Hiện cạnh tên diễn giả, trên đơn hàng |
| Bio | chuỗi, null | Giới thiệu ngắn về diễn giả, hiện ở trang chi tiết phiên |
| Status | enum | `Unverified` (chưa xác thực email) · `PendingApproval` (BTC/NCC chờ QT duyệt) · `Active` · `Locked` |

> "Diễn giả" không phải vai trò: là người được gán vào phiên qua bảng SessionSpeaker.

**Role** — vai trò
| Cột | Kiểu | Mô tả |
|---|---|---|
| Code | chuỗi, unique | `Attendee` · `Organizer` · `Supplier` · `Staff` · `Admin` |
| Name | chuỗi | Tên hiển thị |
| Permissions | chuỗi (JSON) | Danh sách mã quyền, vd `["Schedule.Run"]`. Danh mục quyền là hằng số trong code |

**UserToken** — refresh token, token xác thực email
| Cột | Kiểu | Mô tả |
|---|---|---|
| UserId | FK → User | |
| Purpose | enum | `Refresh` · `VerifyEmail` · `ResetPassword` |
| TokenHash | chuỗi | Băm của token |
| ExpiresAt | thời điểm | Hết hạn |
| UsedAt | thời điểm, null | Đã dùng / thu hồi; khác null = hết hiệu lực |

**OutboxMessage** — bảng kỹ thuật, không vẽ vào ERD nghiệp vụ. **Thực tế dùng bảng Outbox/Inbox do MassTransit EF Outbox tự tạo** (xem `base-reference.md`); mô tả dưới đây là ý nghĩa khái niệm
| Cột | Kiểu | Mô tả |
|---|---|---|
| Type | chuỗi | Tên sự kiện, vd `RegistrationApproved` |
| Payload | chuỗi (JSON) | Dữ liệu sự kiện, ghi cùng giao dịch với thay đổi nghiệp vụ |
| ProcessedAt | thời điểm, null | Đã đẩy lên RabbitMQ; null = chưa |

---

## 2. Hội nghị, phòng, dịch vụ (P1 — 4 bảng · P2 — 1 bảng)

> D8 (2026-11-05): RoomEquipment, ServiceItem và 2 cột dịch vụ của BreakSlot (`ServiceItemId`, `IsServiceOptional`) dời sang **G6 (T6.2)** — G3–G5 chỉ cần tên phòng + sức chứa. Chi tiết G3: `docs/specs/g3-conference.md`.
>
> D11 (2026-12-22): **bỏ RoomEquipment** — số thiết bị có sẵn khai chung cho cả hội nghị ở `ServiceItem.AvailableQuantity`; tên mặt hàng song ngữ. Chi tiết G6: `docs/specs/g6-services.md`.

**Conference**
| Cột | Kiểu | Mô tả |
|---|---|---|
| Name_Vi/En, Description_Vi/En | chuỗi | Tên, mô tả |
| Venue | chuỗi | Địa điểm |
| RegistrationCloseAt | thời điểm | Hạn đăng ký; hết hạn mới chạy xếp lịch |
| RequireApproval | logic | Đăng ký cần BTC duyệt hay tự động duyệt |
| Status | enum | `Draft` · `RegistrationOpen` · `RegistrationClosed` · `Scheduled` (đã công bố lịch) · `Finished` |
| OwnerId | FK → User | BTC phụ trách |

**ConferenceDay** — từng ngày tổ chức
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId | FK | |
| Date | ngày | Unique (ConferenceId, Date) |
| StartTime, EndTime | giờ | Khung giờ riêng của ngày đó → sinh tập mốc T (bước 15 phút), ràng buộc **H5** |

**BreakSlot** — khung nghỉ
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceDayId | FK | |
| Name | chuỗi | vd "Nghỉ trưa", "Tea break chiều" |
| StartTime, EndTime | giờ | Không xếp phiên vào khoảng này |
| ServiceItemId | FK, null | (G6) Suất phục vụ trong khung; null = nghỉ không kèm dịch vụ |
| IsServiceOptional | logic | (G6) `false`: suất gồm trong vé, tự tạo voucher. `true`: người tham dự tự chọn (UC22) |

**Room**
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId | FK | |
| Name | chuỗi | vd "P101" |
| Capacity | số nguyên | Số chỗ → ràng buộc **H4**, chi phí Hungarian |

**ServiceItem** — danh mục dịch vụ của hội nghị (P2, G6)
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId | FK | |
| Name_Vi/En | chuỗi | vd "Suất ăn trưa" / "Lunch" — cả hai bắt buộc (BR17, D11) |
| Kind | enum | `Consumable` (tính theo người) · `Rental` (tính theo số phòng chạy đồng thời) |
| UnitPrice | tiền | Đơn giá dự toán |
| QuantityPerRoom | số nguyên, null | Chỉ hàng thuê: mỗi phòng đang có phiên cần bao nhiêu (vd micro = 2) |
| AvailableQuantity | số nguyên, null | Chỉ hàng thuê: tổng số đã có sẵn, các phòng dùng chung → trừ đi khi tính số cần thuê (D11) |
| SupplierId | FK → User | Nhà cung cấp mặt hàng này → dùng để tách đơn theo NCC |

---

## 3. Phiên, diễn giả (P1 — 4 bảng)

**Track** — nhóm chủ đề
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId | FK | |
| Name_Vi/En | chuỗi | vd "Công nghệ". Màu trên lưới lịch gán theo thứ tự track, không lưu |

**Session** — phiên: một khối thời gian liền trong một phòng (60–90 phút), gồm một hoặc nhiều diễn giả trình bày cùng chủ đề
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId | FK | |
| TrackId | FK, null | Track tùy chọn (D8); null = "Chưa phân track", màu xám trên lưới lịch |
| Title_Vi/En, Abstract_Vi/En | chuỗi | Tiêu đề, tóm tắt công khai |
| DurationMinutes | số nguyên | Thời lượng (60, 90…) |
| ExpectedSize | số nguyên, null | Quy mô BTC nhập tay. Null → thuật toán tự ước lượng từ số người quan tâm (**H4**) |

**SessionSpeaker** — diễn giả của phiên (Session N–N User)
| Cột | Kiểu | Mô tả |
|---|---|---|
| SessionId, SpeakerId | FK, khóa ghép | SpeakerId → User. Người được mời phải có tài khoản |
| InvitationStatus | enum | `Pending` · `Accepted` · `Declined`. Ràng buộc **H1** xét mọi diễn giả `Accepted` của phiên: không ai được trình bày 2 phiên chồng giờ |
| SlideKey | chuỗi, null | Khóa tệp slide **của diễn giả này** trên MinIO |
| SlideSummary | chuỗi, null | Tóm tắt do diễn giả nhập, bắt buộc khi tải slide — nguồn cho trợ lý AI |

**SpeakerAvailability** — thời gian diễn giả tham gia được
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceDayId, SpeakerId | FK | |
| StartTime, EndTime | giờ | Một khoảng rảnh; mỗi người nhiều khoảng → ràng buộc **H5** |

---

## 4. Xếp lịch (P1 — 2 bảng)

> D10 (2026-12-03): vị trí lưu theo `ConferenceDayId` + `StartTime` (thay `StartAt`), lý do chưa xếp là JSON mã; thêm `Number`, `Method`, `PublishedAt`. Chi tiết G5: `docs/specs/g5-scheduling.md`.

**ScheduleVersion** — một phiên bản lịch (mỗi lần chạy / xếp lại)
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId | FK | |
| Number | số nguyên | Số thứ tự bản trong hội nghị (Bản 1, 2…); unique (ConferenceId, Number) (D10) |
| BaseVersionId | FK → ScheduleVersion, null | Khác null = lần **xếp lại**: bản gốc để phạt xáo trộn |
| Method | enum | `LocalSearch` (M3) · `Restart` (M3R) · `Annealing` (M4) · `Reschedule` (D10) |
| ConflictWeight, LoadWeight, WasteWeight | số thực | Trọng số w1 (xung đột), w2 (cân bằng tải), w3 (lãng phí chỗ) dùng cho lần chạy này (phục vụ phân tích độ nhạy) |
| Status | enum | `Running` · `Failed` · `Draft` · `Published` · `Superseded`. Mỗi hội nghị tối đa 1 bản `Published` và 1 bản `Running` (unique có lọc) |
| PublishedAt | thời điểm, null | Lúc công bố (D10) |
| DurationMs | số nguyên | Thời gian chạy thuật toán |
| ConflictCount | số nguyên | **C** — lượt xung đột nguyện vọng (lúc lưu gần nhất) |
| LoadStdDev | số thực | **B** — độ lệch tải |
| WastedSeats | số nguyên | **S** — sức chứa lãng phí |
| Objective | số thực | **f** sau chuẩn hóa |

> Số phiên đã xếp, số phiên bị xáo trộn, vi phạm: tính từ ScheduleItem khi đọc, không lưu. Ma trận W: tính từ SessionInterest (đăng ký `Approved`) mỗi lần chạy / kiểm lại.

**ScheduleItem** — vị trí một phiên trong phiên bản
| Cột | Kiểu | Mô tả |
|---|---|---|
| VersionId, SessionId | FK | Unique (VersionId, SessionId) |
| ConferenceDayId | FK, null | Ngày — vị trí đi theo ngày khi BTC đổi ngày tháng (D10, thay `StartAt`) |
| StartTime | giờ, null | Giờ bắt đầu (giờ địa phương); kết thúc = StartTime + thời lượng |
| RoomId | FK, null | Phòng. Ba cột ngày / giờ / phòng cùng null (**chưa xếp**) hoặc cùng có |
| UnplacedReason | chuỗi (JSON), null | Mã → số mốc bị chặn, vd `{"H1":6,"H5":30}`; `RoomRemoved` / `DayRemoved` khi xóa phòng / ngày (D10) |
| IsLocked | logic | BTC ghim; thuật toán xếp lại không được dời / đổi phòng |

---

## 5. Đăng ký, check-in (P1: 3 bảng · P2: 1 bảng)

> D9 (2026-11-30): TicketType tên song ngữ + `HeldCount` (concurrency token giữ chỗ); `TicketCode` sinh khi được duyệt (null trước đó); `CheckedInAt` tạo ở G7. Chi tiết G4: `docs/specs/g4-registration.md`.

**TicketType** — loại vé (P1)
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId | FK | |
| Name_Vi/En | chuỗi | vd "Vé thường" / "Regular ticket" — cả hai bắt buộc (BR17, D9) |
| Price | tiền | Giá (thanh toán nằm ngoài phạm vi) |
| Quota | số nguyên | Số vé tối đa; hết thì đăng ký vào danh sách chờ |
| HeldCount | số nguyên | Số chỗ đang giữ (`Approved` + `Pending`). Suy ra được nhưng lưu làm concurrency token để hai người không giành được cùng một chỗ cuối (D9, BR52) |

**Registration** — đăng ký tham dự (P1)
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId, UserId, TicketTypeId | FK | Unique (ConferenceId, UserId) |
| Status | enum | `Pending` · `Approved` · `Rejected` · `Waitlisted` · `Cancelled`. Thứ tự chờ theo CreatedAt (từng loại vé). `Pending` cũng giữ chỗ (D9) |
| DietType | enum | `Regular` (mặn) · `Vegetarian` (chay) |
| Allergies | số nguyên | Dị ứng dạng cờ bit: 1 hải sản, 2 đậu phộng, 4 sữa, 8 gluten |
| TicketCode | chuỗi, null | Chuỗi trên QR vé; sinh khi được duyệt, unique khi khác null (D9) |
| CheckedInAt | thời điểm, null | Check-in cổng; null = chưa đến. Tạo ở G7 (T7.2) |

**SessionInterest** — phiên quan tâm (P1)
| Cột | Kiểu | Mô tả |
|---|---|---|
| RegistrationId, SessionId | FK, unique ghép | Lưu thưa, thuộc aggregate Registration (T4.4: đổi từ UserId). Đầu vào ma trận **W** (lọc đăng ký `Approved`) và ước lượng quy mô |

**SessionCheckIn** — vào phòng từng phiên (P2)
| Cột | Kiểu | Mô tả |
|---|---|---|
| SessionId, RegistrationId | FK, khóa ghép | Đếm "96/100", cảnh báo sắp đầy; so với quy mô ước lượng → chỉ số (9). Thời điểm = CreatedAt |

---

## 6. Dịch vụ đi kèm (P2 — 4 bảng)

> D11 (2026-12-22): đơn có `Number`, `SentAt`, `Revision`, trạng thái `Rejected` + `RejectReason`; dòng đơn có `ExtraQuantity`, `DeliveredAt`, thay `Variant` bằng `DietType` + `Allergies`. `Voucher.RedeemedAt` tạo ở G7. Chi tiết G6: `docs/specs/g6-services.md`.

**SessionEquipmentRequest** — diễn giả yêu cầu thiết bị
| Cột | Kiểu | Mô tả |
|---|---|---|
| SessionId, ServiceItemId | FK | |
| Quantity | số nguyên | Số lượng cần thêm |
| Status | enum | `Pending` · `Approved` · `Rejected`; chỉ `Approved` được cộng vào tổng hợp |

**Voucher** — suất dịch vụ của từng người
| Cột | Kiểu | Mô tả |
|---|---|---|
| RegistrationId, BreakSlotId | FK | Unique (RegistrationId, BreakSlotId) |
| Code | chuỗi, unique | Chuỗi trên QR voucher |
| RedeemedAt | thời điểm, null | Đã đổi lúc nào; quét lại báo "đã sử dụng lúc 11:42". Loại suất (chay/mặn) lấy từ Registration khi quét |

**ServiceOrder** — đơn gửi nhà cung cấp
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId, SupplierId | FK | SupplierId → User |
| Number | số nguyên | Số thứ tự đơn trong hội nghị (Đơn 1, 2…); unique (ConferenceId, Number) (D11) |
| Status | enum | `Draft` · `Sent` · `Confirmed` · `Rejected` · `Delivered` · `Cancelled`. Mỗi (hội nghị, NCC) tối đa 1 đơn khác `Rejected` / `Cancelled` (unique có lọc) |
| NeedsReview | logic | Bật khi tính lại làm số lượng của đơn đã gửi thay đổi → NCC xác nhận lại |
| Revision | số nguyên | Tăng khi số lượng đổi; concurrency token để NCC không xác nhận nhầm số chưa thấy (D11) |
| SentAt | thời điểm, null | Lúc gửi NCC (D11) |
| RejectReason | chuỗi, null | Lý do NCC từ chối (D11) |

**ServiceOrderLine** — dòng chi tiết đơn
| Cột | Kiểu | Mô tả |
|---|---|---|
| OrderId, ServiceItemId | FK | |
| ConferenceDayId | FK | Ngày sử dụng |
| BreakSlotId | FK, null | Với suất ăn: khung nghỉ nào |
| DietType, Allergies | enum null, số nguyên | Biến thể suất ăn (cùng kiểu với Registration): chay, mặn không hải sản… (D11, thay `Variant`) |
| Quantity | số nguyên | Số lượng tổng hợp tự động |
| ExtraQuantity | số nguyên | Số dự phòng BTC nhập; số đặt = Quantity + ExtraQuantity (D11) |
| PreviousQuantity | số nguyên, null | Số lượng trước lần tính lại → hiện "3 → 2" cho NCC |
| UnitPrice | tiền | Đơn giá chốt lúc gửi (giá danh mục có thể đổi sau) |
| DeliveredAt | thời điểm, null | NCC đánh dấu đã giao dòng này; giao đủ thì đơn `Delivered` (D11) |

> Tổng tiền đơn = tổng dòng, không lưu. Nhu cầu tổng hợp là phép tính, không lưu bảng.

---

## 7. Hỏi đáp, AI, đánh giá (P3 — 4 bảng)

**DocumentChunk** — đoạn tài liệu cho trợ lý AI
| Cột | Kiểu | Mô tả |
|---|---|---|
| SessionId | FK | Truy vấn luôn lọc theo phiên (gồm slide của mọi diễn giả trong phiên) |
| Content | chuỗi | Nội dung đoạn (từ slide hoặc tóm tắt) |
| Embedding | vector | So cosine với câu hỏi |

**Question**
| Cột | Kiểu | Mô tả |
|---|---|---|
| SessionId, AuthorId | FK | |
| Content | chuỗi | Nội dung |
| Status | enum | `Visible` · `Hidden` (BTC ẩn) · `Answered` |
| ClusterLabel | chuỗi, null | Nhãn nhóm (AI-2), vd "Chi phí triển khai" |
| Embedding | vector | Dùng để gom nhóm |

**QuestionVote**
| Cột | Kiểu | Mô tả |
|---|---|---|
| QuestionId, UserId | FK, khóa ghép | Mỗi người bình chọn 1 câu tối đa 1 lần; số phiếu = đếm dòng |

**Feedback**
| Cột | Kiểu | Mô tả |
|---|---|---|
| ConferenceId, UserId | FK | |
| SessionId | FK, null | Null = đánh giá cả hội nghị |
| Rating | số nguyên (1–5) | Số sao |
| Comment | chuỗi, null | Nhận xét → AI-3 tóm tắt (kết quả cache, không lưu) |

---

## 8. Hỗ trợ (P4 — 3 bảng)

| Bảng | Cột | Mô tả |
|---|---|---|
| Notification | UserId, Title, Body, ReadAt | Thông báo trong app (UC43). ReadAt null = chưa đọc |
| SystemSetting | Key, Value | Tham số QT cấu hình (UC46), vd trọng số mặc định |
| EquipmentHandover | RoomId, ServiceItemId, ExpectedQuantity, ActualQuantity, StaffId | Bàn giao thiết bị vào phòng (UC47). Lệch số → cảnh báo BTC |

## 9. Mở rộng (P5 — 6 bảng)

| Bảng | Cột | UC |
|---|---|---|
| Poll | SessionId, Question, Options (JSON), Status | UC48, UC49 |
| PollVote | PollId, UserId, OptionIndex | UC48 |
| SupplierProduct | SupplierId, Name, UnitPrice | UC52 |
| Incident | ConferenceId, RoomId, ReportedById, Description, Status | UC54 |
| StaffTask | ConferenceDayId, AssigneeId, Title, StartTime, EndTime, Status | UC55 |
| Complaint | ReporterId, Content, Status, Resolution | UC57 |

Các UC P5 khác cần thêm cột khi làm tới: UC51 thêm `ActualQuantity` vào ServiceOrderLine; UC53 thêm `Rating` vào ServiceOrder.

---

## 10. Tổng hợp

| Mức | Bảng cộng dồn |
|---|---|
| P1 | 17 |
| P1–P2 | 23 |
| P1–P3 | 27 (**26 bảng nghiệp vụ** vẽ ERD nộp môn, bỏ OutboxMessage) |
| P1–P4 | 30 |
| Đủ 57 UC | 36 |

### Giới hạn chấp nhận (mục "Hạn chế và hướng phát triển" của báo cáo)
| Giới hạn | Hướng mở rộng |
|---|---|
| Mỗi hội nghị 1 BTC; nhân viên vận hành không gắn theo hội nghị | Thêm bảng ConferenceMember |
| Thiết bị có sẵn dùng chung mọi phòng, không khai theo phòng | Thêm bảng RoomEquipment (phòng, mặt hàng, số lượng) |
| Mỗi khung nghỉ phục vụ 1 loại suất | Tạo 2 khung nghỉ trùng giờ, hoặc tách bảng ServiceOffering |
| Thanh toán vé nằm ngoài phạm vi | Tích hợp cổng thanh toán |
| Diễn giả phải có tài khoản trước khi được mời | Mời qua email kèm link đăng ký |

## 11. Quyết định đã chốt (2026-09-25)

| # | Nội dung |
|---|---|
| Q2 | Diễn giả không khai lịch rảnh → coi như rảnh toàn bộ, giao diện nhắc khai |
| Q3 | Một phiên có nhiều diễn giả (bảng SessionSpeaker); mỗi diễn giả tải slide riêng |
| Q5 | Phòng khai theo từng hội nghị |
| Q6 | Quan tâm gắn với User; tính W chỉ lấy đăng ký `Approved` |
| Q7 | Giữ Track (màu + chú thích trên lưới lịch) |
| Q8 | Chấp nhận 4 giới hạn ở mục 10 |
