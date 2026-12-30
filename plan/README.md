# Kế hoạch & trạng thái task

> "Bộ nhớ chung" giữa các chat. **Task đổi trạng thái → cập nhật mục 3 và nhật ký mục 5.**
> Mẹo: đọc file này ở chế độ xem trước của VS Code (`Ctrl+Shift+V`).

## 0. Đang ở đâu

- **Vừa xong:** T3.1 (BE hội nghị, ngày, khung nghỉ, phòng, track), T3.2 (BE phiên, lời mời diễn giả, giờ rảnh), T3.3 (FE Shell A: hội nghị, ngày, khung nghỉ, phòng), T3.6 (FE BTC: phiên, track, diễn giả), T3.4 (FE diễn giả: lời mời trình bày, tự khai giờ rảnh), T4.1 (BE loại vé, mở đăng ký, xem công khai), T4.4 (BE đăng ký, quan tâm, duyệt, danh sách chờ, email), T4.3 (FE BTC: vé, mở đăng ký, duyệt), T4.2 (FE người tham dự: tìm, chi tiết, đăng ký, đăng ký của tôi), T5.1 (BE chạy xếp lịch nền, xem bản lịch, job trạng thái hội nghị), T5.5 (BE chỉnh tay, công bố, email lịch), T5.4 (BE xếp lại, `Finished` chỉ xem), T5.2 (FE trang Lịch, thẻ Lịch), T5.3 (chương trình có giờ, lịch của tôi, cache Redis), T6.1 (QT quản lý tài khoản, BE + FE), T6.2 (danh mục dịch vụ, suất ăn, voucher, thiết bị, BE + FE)
- **Đang làm:** D6 slide + báo cáo nộp môn Dự án Công nghệ (bản nháp, chờ Huy duyệt)
- **Tiếp theo:** T6.3 (tổng hợp nhu cầu + gửi đơn cho nhà cung cấp) — chờ Claude viết đặc tả `plan/tasks/T6.3.md`
- **Nhánh đang mở:** `task/T6.3-service-orders` (tạo từ `main` sau khi merge T6.2)

## 1. Quy trình một task

```
Claude viết plan/tasks/<ID>.md
   → Codex code + test trên nhánh task/<ID>-<slug>
   → Claude review diff + chạy lại test (lặp tới khi đạt)
   → Claude viết mục 9 "Hướng dẫn gõ lại" (thứ tự file + vai trò + điểm dừng)
   → tag ref/<ID>  (bản tham khảo đã kiểm) rồi bỏ commit: code để nguyên, chưa commit
   → Huy test trên giao diện
   → Huy chọn file muốn gõ lại, tự copy ra chỗ khác rồi gõ lại tại chỗ (thứ tự gợi ý: mục 9), gõ xong mới commit
   → Claude so bản gõ lại với ref/<ID> + chạy test, giải thích khi được hỏi
   → merge vào main, cập nhật bảng trạng thái
```

Task nhỏ thuần cấu hình (như G0) có thể **làm tay**: Claude hướng dẫn từng nhóm lệnh → Huy làm → Claude kiểm tra diff → merge. Không có tag ref.

**Báo cáo tuần cho GVHD** (Google Docs): tab `Tuần N` ghi tổng quan + khoảng ngày (từ … đến …); mỗi task/nhóm task xong trong tuần là một sub-tab riêng (vd `G-0`). Claude soạn Markdown → dán bằng *Edit → Paste from Markdown*.

**Trạng thái:**
- `todo` — chưa bắt đầu
- `spec` — Claude đang viết file task
- `codex` — Codex đang làm
- `review` — Claude đang kiểm
- `ui-test` — Huy test giao diện
- `retype` — Huy đang gõ lại / làm tay
- `done` — đã merge `main`
- `dropped` — bỏ (ghi lý do)

## 2. Chiến lược git

**Một nhánh cho mỗi task**, không chia nhánh theo cả nhóm chức năng: nhánh sống ngắn, merge sớm, ít xung đột.

- **`main`** — chỉ chứa code Huy đã gõ lại và test pass. Luôn chạy được.
- **Nhánh task** — `task/<ID>-<slug>`, ví dụ `task/T1.1-jwt-auth`. Tạo từ `main` mới nhất.
- **Commit** — Codex **không commit**. Chỉ Huy commit (`<ID>: ...`) sau khi gõ lại.
- **Tag `ref/<ID>`** — bản đáp án Claude dùng để kiểm tra bản gõ lại (Huy không cần dùng). Tạo mà không để lại commit (code vẫn hiện màu trong VS Code):
  `git add -A` → `git commit -m "ref(<ID>): ban tham khao"` → `git tag ref/<ID>` → `git reset --mixed HEAD~1`
- **Merge** — `git merge --no-ff --no-edit task/<...>`: luôn có commit merge, lịch sử thấy rõ từng task.

**Xem bản tham khảo khi gõ lại** (không cần copy file ra ngoài):

```bash
git show ref/T1.1:be/src/ConfHub.Api/Program.cs     # xem 1 file bản tham khảo
git diff ref/T1.1 -- be/src/ConfHub.Api/Program.cs  # bản mình gõ khác chỗ nào
git diff ref/T1.1 --stat                             # tổng quan khác biệt cả task
```

VS Code: GitLens → "Compare with…" chọn tag `ref/<ID>`. Muốn copy ra thì đặt ngoài repo hoặc trong `scratch/` (đã gitignore).

**Vì sao vẫn chia nhánh dù task sau chứa code task trước?** Nhánh để cách ly *việc đang dở*:
- `main` luôn chạy được; code đang dở nằm ở nhánh, hỏng thì bỏ nhánh.
- Mỗi nhánh là diff của đúng 1 task → dễ review, giải thích, chụp ảnh cho báo cáo.
- Hai việc độc lập chạy song song được (Huy gõ lại T1.1, Codex sinh T2.1).

Task sau **luôn tách từ `main`** → xây trên code của Huy, không lệch với code Codex.

## 3. Bảng task

- Tái cấu trúc 2026-09-25 theo 57 UC (P1–P5) và ERD đã chốt; **từ đây áp dụng quy tắc mục 4**.
- **Giai đoạn A — Dự án công nghệ** (15 tuần hiện tại: nộp tài liệu + slide). **Giai đoạn B — Code** (chủ yếu ở khóa luận; G0 và G2 có thể làm sớm để thăm dò rủi ro).
- UC tham chiếu `docs/design/use-cases.md`; bảng tham chiếu `docs/design/erd.md`.

### Nguyên tắc: làm tăng dần theo nhóm chức năng (lát cắt dọc)

Mỗi nhóm chức năng đi đủ 4 lớp **cùng lúc**, chỉ trong phạm vi nhóm đó:

- **Tài liệu** — đặc tả UC + biểu đồ hoạt động/tuần tự của đúng các UC trong nhóm (cũng là phần báo cáo).
- **Giao diện** — thiết kế đúng các màn hình của nhóm (`docs/ui/<nhóm>.html`) trước khi code FE.
- **CSDL** — migration chỉ tạo bảng/cột nhóm cần. Nhóm sau thêm cột → migration mới `<ID>_<MoTa>`.
- **Hạ tầng** — service (DI) và container compose thêm ở task đầu tiên dùng đến: Seq ở T0.5, RabbitMQ ở T0.4, Hangfire T5.1, Redis T5.3 (T5.2 chỉ FE), MinIO T8.1.

`erd.md` và `use-cases.md` là **bản đồ tổng**; chi tiết từng nhóm chốt trong task thiết kế của nhóm.

---

### Giai đoạn A — Tài liệu (Claude + Huy, không giao Codex)

Task thiết kế nhóm (D7–D14) chạy trước code; code của nhóm bắt đầu khi task thiết kế nhóm `done`. **Biểu đồ** (`.puml`) vẫn vẽ ngay khi làm nhóm nào, nhưng Huy **kiểm sau** (15 tuần môn học chưa phải nộp biểu đồ) — không chặn code; task thiết kế `done` khi đặc tả + giao diện đủ để code. *Chưa rõ 4 tài liệu môn yêu cầu gì → khi có đề bài/mẫu thì ánh xạ lại.*

| ID  | Việc                                   | Phụ thuộc  | Trạng thái |
|-----|----------------------------------------|------------|------------|
| D1  | ERD tổng                               | –          | done       |
| D2  | Biểu đồ UC                             | –          | done       |
| D3  | ~~Đặc tả UC P1–P3 một lượt~~           | –          | dropped    |
| D4  | ~~Biểu đồ hoạt động/tuần tự một lượt~~ | –          | dropped    |
| D5  | Kiến trúc hệ thống                     | D1         | todo       |
| D6  | Slide trình bày                        | D1, D2, D5 | review     |
| D7  | Thiết kế G1 Tài khoản                  | D1, D2     | done       |
| D8  | Thiết kế G3 Hội nghị, phiên            | D7         | done       |
| D9  | Thiết kế G4 Đăng ký                    | D8         | done       |
| D10 | Thiết kế G5 Xếp lịch                   | D9         | done       |
| D11 | Thiết kế G6 Dịch vụ                    | D10        | done       |
| D12 | Thiết kế G7 Vận hành tại chỗ           | D11        | todo       |
| D13 | Thiết kế G8 Hỏi đáp và AI              | D10        | todo       |
| D14 | Thiết kế G9 Hỗ trợ                     | D12, D13   | todo       |

**Chi tiết:**
- **D1** — ERD tổng (bản đồ): bảng + cột (`erd.md`) → vẽ PlantUML `docs/diagrams/erd.puml` (đã vẽ 2026-09-29, chờ duyệt).
- **D2** — Biểu đồ UC tổng quát + phân rã theo 7 tác nhân (57 UC): `docs/diagrams/uc-*.puml`, kiểu chung `_style.iuml`.
- **D3, D4** — dropped: thay bằng thiết kế theo nhóm D7–D14.
- **D5** — Sơ đồ thành phần, luồng sự kiện, triển khai + khung 3 shell giao diện.
- **D6** — Phụ thuộc thêm các task thiết kế nhóm đã làm.
- **D7–D14** — UC: D7 (UC01–02) · D8 (UC03–08) · D9 (UC09–14) · D10 (UC15–19) · D11 (UC20–28) · D12 (UC29–32) · D13 (UC33–40) · D14 (UC41–47). Mỗi task tạo: `docs/specs/<nhóm>.md` (đặc tả UC) · `docs/diagrams/<nhóm>-*.puml` (hoạt động, tuần tự) · `docs/ui/<nhóm>.html` (giao diện) · cập nhật `erd.md` nếu cột thay đổi.

---

### Giai đoạn B — Code

#### G0 — Nền tảng

| ID   | Việc                                    | Phụ thuộc | Trạng thái |
|------|-----------------------------------------|-----------|------------|
| T0.1 | Git                                     | –         | done       |
| T0.2 | Khung solution backend                  | T0.1      | done       |
| T0.3 | ~~Khung frontend~~                      | –         | dropped    |
| T0.4 | Hạ tầng sự kiện (RabbitMQ, MassTransit) | T0.5      | done       |
| T0.5 | Mẫu nền tảng backend                    | T0.2      | done       |

**Chi tiết:**
- **T0.1** — `.gitattributes`, `.gitignore`, repo GitHub. Huy làm tay. `docker-compose.yml` + Seq đã dời sang T0.5 (khung chưa ghi log; máy Huy chưa có Docker).
- **T0.2** — Huy làm tay **phần khung**: `ConfHub.slnx`, 4 lớp Domain/Application/Infrastructure/Api + `ConfHub.Scheduling`, project reference, `global.json` (SDK 10), `Directory.Build.props` (Nullable, TreatWarningsAsErrors, StyleCop + Roslynator), `.editorconfig`, endpoint `/health` + `tests/ConfHub.Api.IntegrationTests`. Các mẫu code tách sang T0.5.
- **T0.3** — dropped 2026-09-29: G0 chưa có gì dùng tới frontend → chuyển thành **T1.3** trong G1 (làm ngay trước T1.2).
- **T0.4** — Đặc tả: `plan/tasks/T0.4.md`. RabbitMQ vào compose; EF Core + DbContext + SQL Server + migration đầu tiên (chỉ bảng kỹ thuật của MassTransit); MassTransit 8.x + EF Transactional Outbox/Inbox + retry; test chứng minh đường ống. **Không** có gửi mail (sang T1.1).
- **T0.5** — Đặc tả: `plan/tasks/T0.5.md`. BaseEntity + domain event, MediatR 12.x + ValidationBehavior, exception → ProblemDetails, Serilog → Seq, OpenAPI + Scalar; **Docker Compose + Seq**. Không có CSDL: DbContext sang T0.4, Repository/Specification sang T1.1. Quy trình chuẩn Codex → Huy gõ lại.

#### G1 — Tài khoản (P1: UC01, UC02)

| ID   | Việc                           | Phụ thuộc                | Trạng thái |
|------|--------------------------------|--------------------------|------------|
| T1.1 | BE: đăng ký, xác thực email    | D7, T0.2, T0.4, T0.5, D1 | done       |
| T1.2 | FE: đăng ký / đăng nhập        | T1.3, T1.4               | done       |
| T1.3 | FE: khung frontend             | T0.1                     | done       |
| T1.4 | BE: đăng nhập, JWT, phân quyền | T1.1                     | done       |

**Chi tiết:**
- **T1.1** — Tách 2026-09-29 (phần đăng nhập sang T1.4). Nền persistence nhận từ T0.5: IRepository/IReadRepository + Specification, SaveChangesInterceptor (audit), Guid tuần tự. User/Role/UserToken + migration + seed 5 vai trò, danh mục quyền là hằng số. Đăng ký (chọn Người tham dự / BTC / NCC), băm mật khẩu `PasswordHasher<T>`, xác thực email (token băm, hạn 24 giờ, gửi lại có giới hạn), quên mật khẩu. **Nhận từ T0.4 (phương án B):** smtp4dev vào compose + MailKit + consumer gửi email; domain event → publish qua outbox trước `SaveChanges`. Kiểm tra lại: tắt RabbitMQ thì `/health` phải báo `Unhealthy`. Rate limit cho endpoint đăng ký / gửi lại mail.
- **T1.4** — Đăng nhập (chặn `Unverified` / `PendingApproval` / `Locked`), access token JWT 15 phút + refresh token 7 ngày trong cookie `HttpOnly` (xoay vòng, lưu băm trong UserToken), làm mới, đăng xuất (thu hồi). Phân quyền theo permission tự viết: `[MustHavePermission]` + PolicyProvider + AuthorizationHandler, quyền trong claim JWT. Rate limit đăng nhập. Seed tài khoản mẫu cho 5 vai trò (dev) để dùng tới khi có UC20.
- **T1.2** — Đặc tả: `plan/tasks/T1.2.md`. 6 màn hình (đăng ký, kiểm tra email, xác thực email, đăng nhập, quên / đặt lại mật khẩu), header theo trạng thái đăng nhập, khôi phục + tự làm mới phiên; nền gọi API (`lib/apiClient`, `lib/authSession`, TanStack Query, proxy Vite). Chặn route theo quyền + trang 403 → T3.3 (G1 chưa có trang cần đăng nhập).
- **T1.3** — Đặc tả: `plan/tasks/T1.3.md`. Khung frontend (chuyển từ T0.3): Vite React TS, antd v5 token sáng/tối, i18n vi/en, **Shell B** + router (`/`, 404), lint/typecheck/test/build. Shell A dựng ở T3.3, Shell C ở T7.2. Chưa gọi API (T1.2).

#### G2 — Thuật toán bản console (làm sớm, độc lập)

| ID   | Việc                                | Phụ thuộc  | Trạng thái |
|------|-------------------------------------|------------|------------|
| T2.1 | Mô hình dữ liệu + ràng buộc + hàm f | T0.2       | done       |
| T2.2 | Giai đoạn 1 tham lam + Hungarian    | T2.1       | done       |
| T2.3 | Giai đoạn 2 cải thiện cục bộ        | T2.2       | done       |
| T2.4 | Chương trình thực nghiệm            | T2.3, T2.5 | done       |
| T2.5 | Xếp lại hạn chế xáo trộn (thư viện) | T2.3       | done       |
| T2.6 | M4 100 bước + gán lại phòng         | T2.4       | done       |

**Chi tiết:**
- **T2.1** — Đặc tả: `plan/tasks/T2.1.md`. Mô hình dữ liệu, tập mốc T (nhiều ngày + khung nghỉ), ma trận W,
  kiểm tra H1–H5, hàm f chuẩn hóa, bộ sinh dữ liệu có cụm chủ đề. Chỉ trong `ConfHub.Scheduling` + project test.
- **T2.2** — Đặc tả: `plan/tasks/T2.2.md`. Tham lam + Hungarian + M1, M2. Test ví dụ chạy tay f = 35.
- **T2.3** — Đặc tả: `plan/tasks/T2.3.md`. Q1–Q3, khởi động lại (M3R), mô phỏng luyện kim (M4). Test ví dụ C = 5.
- **T2.4** — M1–M4 (+ M3R) × 3 quy mô → CSV chỉ số, phân tích độ nhạy.
- **T2.5** — Tách từ T2.3 (2026-10-27): lịch gốc đã công bố, gỡ phiên hết hợp lệ, xếp lại phần bị gỡ, cải thiện với `f + w₄·D/n`; T5.4 dùng lại.
- **T2.6** — Tách từ kết quả T2.4 (2026-11-03): M4 mặc định 100 bước mỗi mức nhiệt; gán lại phòng toàn lịch (2 thứ tự best-fit, nhận nếu f / f' giảm) ở cuối leo đồi; chạy lại thực nghiệm ra `docs/experiments/T2.6/`.

#### G3 — Hội nghị, phòng, phiên, diễn giả (P1: UC03–UC08)

| ID   | Việc                               | Phụ thuộc  | Trạng thái |
|------|------------------------------------|------------|------------|
| T3.1 | BE: hội nghị, ngày, phòng, track   | D8, T1.4   | done       |
| T3.2 | BE: phiên, diễn giả, giờ rảnh      | T3.1       | done       |
| T3.3 | FE Shell A: hội nghị, ngày, phòng  | T3.2, T1.2 | done       |
| T3.4 | FE diễn giả                        | T3.6       | done       |
| T3.5 | ~~BE: tự dịch tiếng Anh bằng LLM~~ | T3.2       | dropped    |
| T3.6 | FE BTC: phiên, track, diễn giả     | T3.3       | done       |

**Chi tiết:**
- **T3.1** — Conference, ConferenceDay, BreakSlot (chưa có cột dịch vụ), Room, Track; 4 quyền G3 seed cho `Organizer`; route `/api/manage/conferences`. RoomEquipment, ServiceItem dời sang T6.2 (D8). Đặc tả nhóm: `docs/specs/g3-conference.md`.
- **T3.2** — Session (cảnh báo BR30), SessionSpeaker (mời / mời lại / gỡ, phản hồi, email mời qua outbox), SpeakerAvailability (khai theo ngày, BTC sửa thay); route `/api/me/speaking`.
- **T3.3** — Đặc tả: `plan/tasks/T3.3.md`. Shell A + hội nghị của tôi, tạo, tổng quan (sửa, xóa), ngày và khung nghỉ, phòng (phiên, diễn giả tách sang T3.6 — 2026-11-23). **Kèm (dời từ T1.2):** chặn route cần đăng nhập (`/login?returnUrl=`) và cần quyền (`[MustHavePermission]` phía FE đọc `permissions` của người dùng), trang 403 (`docs/ui/g1-account.html` màn "Không đủ quyền"), mục "Trang quản lý" trong menu tài khoản, sửa `roleLandingPaths` cho BTC.
- **T3.4** — Đặc tả: `plan/tasks/T3.4.md`. Lời mời, khai giờ rảnh. Phụ thuộc T3.6 vì dùng chung khung khai giờ rảnh (BTC sửa thay ở T3.6 dựng trước).
- **T3.5** — dropped 2026-11-06: tự dịch tiếng Anh bằng LLM cần dịch vụ trả phí (Gemini miễn phí giới hạn quá thấp) → Huy chọn bắt buộc nhập tiếng Anh (BR17), sửa trong T3.1.
- **T3.6** — Đặc tả: `plan/tasks/T3.6.md`. (tách từ T3.3, 2026-11-23) Track, Phiên (+ drawer phiên: mời / mời lại / gỡ diễn giả), bảng Diễn giả + BTC sửa thay giờ rảnh (modal, component khai giờ rảnh dùng chung với T3.4); thêm mục Phiên, Diễn giả vào sidebar Shell A.

#### G4 — Đăng ký (P1: UC09–UC14)

| ID   | Việc                               | Phụ thuộc | Trạng thái |
|------|------------------------------------|-----------|------------|
| T4.1 | BE: loại vé, mở đăng ký, công khai | D9, T3.2  | done       |
| T4.2 | FE Shell B: tìm hội nghị, đăng ký  | T4.4      | done       |
| T4.3 | FE Shell A: loại vé, duyệt đăng ký | T4.4      | done       |
| T4.4 | BE: đăng ký, quan tâm, duyệt       | T4.1      | done       |

**Chi tiết:**
- Đặc tả nhóm: `docs/specs/g4-registration.md` (mục 16: lý do chia task).
- **T4.1** — Đặc tả: `plan/tasks/T4.1.md`. TicketType (+ `HeldCount` concurrency token), mở / gia hạn / đóng ngay / mở lại đăng ký, trạng thái hiệu lực (BR42), `ConferenceNotDraft`, `RegistrationCloseLocked`, 4 API công khai đọc (danh sách, chi tiết, chương trình, chi tiết phiên), quyền `Ticket.Manage`.
- **T4.4** — Đặc tả: `plan/tasks/T4.4.md`. (tách từ T4.1, 2026-11-30) Registration (chế độ ăn), SessionInterest, giữ chỗ + concurrency, danh sách chờ tự đôn, duyệt / từ chối nhiều dòng, sự kiện RegistrationApproved + email, `TicketTypeInUse`, `interestCount`, quyền `Registration.Manage`.
- **T4.2** — Đặc tả: `plan/tasks/T4.2.md`. Trang chủ (tìm, lọc), chi tiết hội nghị + chương trình, form đăng ký + tick phiên quan tâm, đăng ký của tôi.
- **T4.3** — Thẻ mở đăng ký ở Tổng quan, loại vé, duyệt đăng ký, cột "Quan tâm" ở Phiên.

#### G5 — Xếp lịch trong hệ thống (P1: UC15–UC19)

| ID   | Việc                                         | Phụ thuộc       | Trạng thái |
|------|----------------------------------------------|-----------------|------------|
| T5.1 | BE: chạy xếp lịch nền, xem bản lịch          | D10, T2.6, T4.4 | done       |
| T5.2 | FE Shell A: trang Lịch, thẻ Lịch             | T5.4            | done       |
| T5.3 | BE + FE Shell B: lịch của tôi, giờ công khai | T5.2            | done       |
| T5.4 | BE: xếp lại, `Finished` chỉ xem              | T5.5            | done       |
| T5.5 | BE: chỉnh tay, công bố, email lịch           | T5.1            | done       |

**Chi tiết:**
- Đặc tả nhóm: `docs/specs/g5-scheduling.md` (mục 16: lý do chia task). Thứ tự làm: T5.1 → T5.5 → T5.4 → T5.2 → T5.3.
- **T5.1** — Đặc tả: `plan/tasks/T5.1.md`. Hangfire; `ScheduleVersion` + `ScheduleItem`; dựng bài toán từ CSDL (Guid ↔
  int); job chạy M3 / M3R / M4; API danh sách, chạy, chi tiết (kiểm lại khi đọc), xóa bản; job trạng thái hội nghị;
  xóa phòng / ngày chuyển vị trí về chưa xếp; quyền `Schedule.Manage`.
- **T5.5** — Vị trí gợi ý, đặt / bỏ / ghim; công bố + `ScheduleChanged` → email từng người.
- **T5.4** — Xếp lại (`Rescheduler`), chạy mới khi đã công bố; `Finished` chỉ xem (sửa handler G3 / G4).
- **T5.2** — Lưới + `@dnd-kit/core`, hộp chạy / xếp lại / công bố, các bản, ngăn kéo phiên, thẻ Lịch, mục Lịch.
- **T5.3** — Chương trình công khai có vị trí, lịch của tôi + trùng giờ, mở lại quan tâm, giờ ở lời mời.

**— Hết P1 —**

#### G6 — Dịch vụ đi kèm (P2: UC20–UC28)

| ID   | Việc                                          | Phụ thuộc  | Trạng thái |
|------|-----------------------------------------------|------------|------------|
| T6.1 | QT quản lý tài khoản (UC20)                   | D11, T1.2  | done       |
| T6.2 | Danh mục dịch vụ, voucher, thiết bị (UC21–24) | T4.1, T6.1 | done       |
| T6.3 | Tổng hợp nhu cầu + gửi đơn (UC25–26)          | T6.2, T5.2 | todo       |
| T6.4 | NCC xử lý đơn + tính lại (UC27–28)            | T6.3, T5.4 | todo       |

**Chi tiết:**
- Đặc tả nhóm (nháp, chờ duyệt): `docs/specs/g6-services.md`. Mỗi task làm trọn BE + FE của phần mình (mục 16).
- **T6.1** — Duyệt BTC/NCC, khóa/mở.
- **T6.2** — Danh mục dịch vụ (ServiceItem), số thiết bị có sẵn (`ServiceItem.AvailableQuantity`, thay bảng RoomEquipment), khung nghỉ có suất (`BreakSlot.ServiceItemId`, `IsOptional`), chọn suất → Voucher, yêu cầu thiết bị + duyệt.
- **T6.3** — Cộng (tiêu hao) / đỉnh đồng thời − sẵn có (cho thuê); tạo và gửi đơn theo NCC.
- **T6.4** — NCC cập nhật giao hàng; tính lại khi ScheduleChanged → PreviousQuantity, NeedsReview.

#### G7 — Vận hành tại chỗ (P2: UC29–UC32)

| ID   | Việc                                       | Phụ thuộc | Trạng thái |
|------|--------------------------------------------|-----------|------------|
| T7.1 | Vé + voucher QR (UC29)                     | D12, T6.2 | todo       |
| T7.2 | Shell C: quét check-in, voucher (UC30–31)  | T7.1      | todo       |
| T7.3 | Check-in phòng + dashboard realtime (UC32) | T7.2      | todo       |

**Chi tiết:**
- **T7.2** — Quét check-in cổng, quét voucher chống dùng lại.
- **T7.3** — Check-in cửa phòng + dashboard SignalR, cảnh báo sắp đầy.

**— Hết P2 —**

#### G8 — Hỏi đáp và AI (P3: UC33–UC40)

| ID   | Việc                                   | Phụ thuộc  | Trạng thái |
|------|----------------------------------------|------------|------------|
| T8.1 | Diễn giả tải slide lên MinIO (UC33–34) | D13, T5.2  | todo       |
| T8.2 | Hỏi đáp realtime (UC35, UC37)          | T5.2       | todo       |
| T8.3 | Lớp AI + gom nhóm câu hỏi (UC36)       | T8.2       | todo       |
| T8.4 | Trợ lý RAG theo phiên (UC38)           | T8.1, T8.3 | todo       |
| T8.5 | Đánh giá + tóm tắt phản hồi (UC39–40)  | T8.3       | todo       |

**Chi tiết:**
- **T8.1** — Xem phiên được giao, tải slide + tóm tắt.
- **T8.2** — SignalR group theo phiên, bình chọn, kiểm duyệt.
- **T8.3** — Lớp trừu tượng AI (embedding + LLM).
- **T8.4** — Trích text, chia đoạn, DocumentChunk, ngưỡng tương đồng.

**— Hết P3 —**

#### G9 — Hỗ trợ (P4: UC41–UC47)

| ID   | Việc                                     | Phụ thuộc | Trạng thái |
|------|------------------------------------------|-----------|------------|
| T9.1 | Hồ sơ, hủy đăng ký (UC41–42)             | D14, T4.2 | todo       |
| T9.2 | Thông báo hàng loạt, dashboard (UC43–44) | T7.3      | todo       |
| T9.3 | Vai trò / quyền, tham số (UC45–46)       | T6.1      | todo       |
| T9.4 | Nhận hàng, bàn giao thiết bị (UC47)      | T7.2      | todo       |

#### G10 — Mở rộng (P5: UC48–UC57)

Chỉ chia task khi P1–P4 xong.

#### G11 — Thực nghiệm chính thức

| ID    | Việc                                  | Phụ thuộc  | Trạng thái |
|-------|---------------------------------------|------------|------------|
| T11.1 | Thực nghiệm M1–M4 cho chương đánh giá | T2.6, T5.4 | todo       |

**Chi tiết:**
- **T11.1** — 11 chỉ số, phân tích độ nhạy; bảng + biểu đồ.

---

**Thứ tự cắt giảm nếu chậm:** G10 → G9 → T8.5 → T6.4 (NCC chỉ còn xem đơn).
**Giữ bằng mọi giá:** P1 (G1–G5), T6.3, G7, T8.4, T11.1.

## 4. Quy tắc giữ plan không rối

1. **Không đổi/tái sử dụng mã task.** Task bỏ → `dropped` kèm lý do. Task phát sinh → mã mới cuối nhóm (vd `T3.5`), không chèn số.
2. **Mỗi lúc chỉ 1 task ở `codex`/`review`**, trừ khi 2 task không phụ thuộc nhau (vd G1 và G2).
3. **Chỉ bắt đầu task khi mọi task trong cột Phụ thuộc đã `done`** (đã merge `main`).
4. Đặc tả `plan/tasks/<ID>.md` được Huy duyệt mới giao Codex. Đổi phạm vi → sửa file task trước, rồi mới sửa code.
5. Mọi thay đổi bảng task / quyết định thiết kế → ghi 1 dòng nhật ký; quyết định lâu dài → cập nhật `PROJECT.md`.
6. Cuối mỗi chat: mục 0 và bảng trạng thái phải đúng thực tế (nhánh nào tồn tại, task nào dở).

## 5. Nhật ký

**2026-09-25**
- Dựng khung điều phối (CLAUDE.md, AGENTS.md, plan/). Đã gửi GVHD danh sách UC.
- Bản nháp ERD tổng thể `docs/design/erd.md` (66 bảng, 9 nhóm), chờ chốt Q1–Q7.
- Chốt 57 UC theo ưu tiên P1–P5 (`docs/design/use-cases.md`); ERD còn 48 bảng (39 cho P1–P3). 15 tuần hiện tại là môn Dự án công nghệ: nộp 4 tài liệu + slide, code để giai đoạn khóa luận.
- ERD gộp 3 bảng (RefreshToken→UserToken, Supplier→cột User, RegistrationService→Voucher): 45 bảng, 35 nghiệp vụ cho P1–P3. Đối chiếu 3 khóa luận khóa trước: 11–26 bảng.
- ERD rút còn 36 bảng (26 nghiệp vụ P1–P3): gộp ConferenceDay, ConferenceSpeaker, SessionMaterial, ServiceOffering, Permission, RolePermission, UserRole, ConferenceMember, PollOption.
- ERD: thêm lại ConferenceDay (mỗi ngày khung giờ riêng); bỏ CompanyName/TaxCode/Address/Interests khỏi User (dùng Organization); mô tả từng cột. 37 bảng, ERD nộp môn 27.
- ERD rút cột: chỉ giữ cột có UC/thuật toán dùng, bỏ cột suy ra được (tổng tiền, số phiên đã xếp, EndAt, VoteCount…). Thanh toán ngoài phạm vi; diễn giả phải có tài khoản trước khi được mời.
- Chốt ERD (1 diễn giả/phiên, 36 bảng, nộp môn 26). Tái cấu trúc bảng task: giai đoạn A (D1–D6) + giai đoạn B (G0–G11 theo P1→P5).
- ERD: quay lại cho phép nhiều diễn giả/phiên (SessionSpeaker, slide theo từng diễn giả). 37 bảng, nộp môn 27.
- Rà khung TD.Microservice.ServiceBase → `docs/design/base-reference.md`. Chốt DDD nhẹ + event-driven cho hiệu ứng phụ, .NET 10, MassTransit EF Outbox.
- Thêm bước bắt buộc: mỗi task có mục 9 "Hướng dẫn gõ lại" trước khi tag ref.
- Nguyên tắc làm tăng dần theo nhóm. Thêm D7–D14, D3/D4 dropped. Task code đầu mỗi nhóm phụ thuộc task thiết kế nhóm.

**2026-09-27**
- Bắt đầu G0 phần backend: Huy làm tay T0.1 + khung T0.2 (không Codex, không tag ref; Claude review diff trước khi merge). Khung chạy thử trước với SDK 10.0.112. T0.3 để sau.
- Dời `docker-compose.yml` + Seq khỏi T0.1 (máy chưa có Docker, khung chưa ghi log). Cài .NET 10 SDK 10.0.401.
- T0.1 done: merge `task/T0.1-git` (--no-ff).
- T0.2 (phần khung) done: merge `task/T0.2-be-skeleton`. `dotnet build` pass, `dotnet test` 1/1 pass. Sửa 2 lỗi StyleCop từ code template (SA1512 comment + dòng trống, SA1518 thiếu newline cuối file).
- Tách mẫu nền tảng backend (BaseEntity, Specification, MediatR, ExceptionMiddleware, Serilog→Seq, OpenAPI) + Docker Compose/Seq thành **T0.5** (quy trình Codex chuẩn). T0.4 và T1.1 chuyển phụ thuộc sang T0.5. Đổi định dạng file này cho dễ đọc (bảng ngắn + chi tiết).
- T0.5 → `spec`: viết `plan/tasks/T0.5.md`. Chia phần CSDL: DbContext/SQL Server sang T0.4 (Outbox là thứ đầu tiên cần), Repository/Specification/audit/Guid tuần tự sang T1.1 (aggregate đầu tiên) — đúng nguyên tắc không làm trước.
- Huy duyệt đặc tả T0.5 → `codex`. Huy sẽ tự gõ lại theo mục 9 (chia nhóm file + thứ tự); Docker giải thích từng bước khi test tay. T0.3 để sau.
- T0.5: Codex bị ngắt kết nối sau 60 giây/lượt nên không chạy được lượt dài → Claude viết code, Codex chỉ chạy build/test/git (commit tiền tố `claude(T0.5)`). Build 0 warning; test 14/14 pass. Tắt RCS1194 (exception không cần đủ 3 constructor chuẩn). Viết mục 9, tag `ref/T0.5` → `ui-test`.
- Quy ước mới (ghi vào CLAUDE.md, AGENTS.md): task sau **không để lại commit** — tag `ref/<ID>` rồi `reset --mixed` để code hiện màu trong VS Code; **code đơn giản, dễ hiểu** là ưu tiên số 1. T0.5 đã commit trước quy ước này.
- T0.5 đơn giản hóa (ValidationBehavior, ApiExceptionHandler dùng `foreach`; tắt CA1848, dùng `logger.LogError`), build 0 warning, test 14/14. Gắn lại tag `ref/T0.5` (85eb4dc) rồi `reset --mixed` về `fd8b07d`: code T0.5 để chưa commit. Căn thẳng bảng trong mọi file markdown; thêm quy tắc markdown vào CLAUDE.md.
- Gõ lại: không giấu code; Huy tự chọn file, tự copy ra chỗ khác rồi gõ lại tại chỗ. Tag `ref/<ID>` chỉ để Claude kiểm tra.
- 2026-09-28: T0.5 đổi xử lý lỗi sang `ExceptionHandlingMiddleware` tự viết (`try/catch`, tự ghi JSON), bỏ `IExceptionHandler`/`AddProblemDetails`. Build 0 warning, test 16/16. Ghi nguyên tắc "tự viết hay dùng thư viện" vào PROJECT.md mục 8.
- T0.5 done: Huy test tay (Docker + Seq + Scalar) đạt, gõ lại xong; bản gõ khớp `ref/T0.5` (so từng file, bỏ qua kiểu xuống dòng), build 0 warning, test 16/16. Merge `task/T0.5-be-foundation` vào main.
- Merge T0.5 vào main (78b38b3), đẩy tag `ref/T0.5`. Sự cố: file Codex tạo trong sandbox không xóa được → cấp quyền `Admin:(OI)(CI)F` cho cả repo; ghi vào CLAUDE.md mục Môi trường.
- T0.4 chọn phương án B: T0.4 chỉ làm đường ống sự kiện (EF Core/SQL Server + MassTransit Outbox/Inbox + RabbitMQ); smtp4dev + consumer gửi mail chuyển sang T1.1, nơi đầu tiên dùng tới (ghi vào chi tiết T1.1 để không quên). MassTransit ghim 8.5.10 (Apache-2.0, hỗ trợ net10/EF Core 10).
- Huy duyệt đặc tả T0.4 → `codex`. Tên migration không được có dấu `.` → `T0_4_MassTransitOutbox` (ghi quy ước vào AGENTS.md).
- T0.4 code xong: build 0 warning, test 19/19 (Infrastructure 3 test với SQL Server thật, chạy lại 2 lần ổn định). Sửa: luật `const` PascalCase, `Migrations` là code tự sinh, test chờ tin nhắn bằng vòng kiểm tra. Tag `ref/T0.4` → `ui-test`.
- T0.4 test tay: tắt RabbitMQ `/health` vẫn `Healthy` — health check MassTransit chỉ theo dõi hàng đợi của consumer, T0.4 chưa có consumer. Bỏ bước này khỏi mục 7, chuyển kiểm tra sang T1.1.
- T0.4: cấu hình RabbitMQ đổi sang Options pattern (`RabbitMqOptions`, kiểm tra khi khởi động) theo đề xuất của Huy; chuỗi kết nối giữ `GetConnectionString`. Thêm 3 test cấu hình → 22/22 pass. Quy ước mới: dùng pattern thì comment tên + mục đích (CLAUDE.md, AGENTS.md).
- 2026-09-29 T0.4 done: Huy gõ lại; lần kiểm tra đầu phát hiện 2 lỗi (tên chuỗi kết nối `DefaultConnection` ≠ `ConfHub`; `ConfHubDbContext` thiếu constructor nhận `DbContextOptions`) → 7 test lỗi. Huy sửa, kiểm lại: khác bản đáp án chỉ ở comment/tên biến + thêm `ApplyConfigurationsFromAssembly` (giữ, dùng từ T1.1); build 0 warning, test 22/22. Merge vào main.
- T0.4 merge vào main (827ba62), đẩy tag `ref/T0.4`. T0.3 → `dropped`, chuyển thành T1.3 (khung FE) trong G1 vì G0 không dùng frontend; T1.2 phụ thuộc T1.3. **G0 hoàn tất.**
- G1 bắt đầu. Huy chốt 6 quyết định (ghi PROJECT.md mục 8): tự đăng ký 3 vai trò (BTC/NCC chờ QT duyệt); chặn đăng nhập khi chưa xác thực email; quên mật khẩu làm ở G1; refresh token cookie `HttpOnly`, access token trong bộ nhớ; rate limit thay khóa tài khoản; **tách T1.1** → T1.1 (đăng ký, xác thực email) + **T1.4** (đăng nhập, JWT, phân quyền). T1.2 phụ thuộc T1.4; T3.1 chuyển phụ thuộc sang T1.4.
- D1: vẽ `docs/diagrams/erd.puml` (27 bảng P1–P3, gom 7 gói). D2: `uc-tong-quat.puml` (57 UC, 8 gói phân hệ) + 7 biểu đồ theo tác nhân; UC P5 nét đứt nền xám. Kiểu chung `docs/diagrams/_style.iuml`. Đã render thử bằng PlantUML 1.2025.4, không lỗi.
- D7: `docs/specs/g1-account.md` (15 quy tắc BR01–BR15, đặc tả UC01/UC02, API 9 endpoint, mã lỗi, sự kiện email) + 6 biểu đồ `g1-*.puml` (trạng thái, 3 hoạt động, 2 tuần tự) + mockup `docs/ui/g1-account.html` (8 màn hình, sáng/tối, vi/en). Quyết định kỹ thuật: token email do consumer sinh (sự kiện chỉ mang UserId → token gốc không vào CSDL/outbox); refresh token đã dùng bị gửi lại → thu hồi hết. `User.Organization` cho phép null (bắt buộc với BTC/NCC). D1, D2, D7 → `review` chờ Huy duyệt.
- Huy đồng ý 4/5 điểm cần xem ở D7 (refresh token dùng lại → thu hồi hết; đăng ký báo email đã dùng; quên MK khi chưa xác thực → gửi lại mail xác thực; QT từ chối → `Locked`). Điểm còn lại Huy giao Claude chọn: **giữ phương án consumer sinh token** (so với handler sinh token gửi kèm message: token sẽ nằm trong outbox/RabbitMQ/hàng đợi `_error`). Bổ sung vào `g1-account.md` mục 7: lý do, 4 bước của consumer, cách xử lý khi gửi mail lỗi; ghi PROJECT.md mục 8. T1.1 phải có test chứng minh consumer rollback token khi gửi mail lỗi.
- Quy ước mới (Huy): biểu đồ vẫn vẽ theo nhóm đang làm nhưng Huy kiểm sau, không chặn code. D1, D2, D7 → `done` (biểu đồ chờ Huy kiểm).
- T1.1 → `spec`: viết `plan/tasks/T1.1.md`. Chốt kỹ thuật: Repository Ardalis + publish domain event trong `EfRepository.SaveChangesAsync` (không dùng interceptor vì vòng phụ thuộc DbContext ↔ IPublishEndpoint) → quy ước **ghi dữ liệu nghiệp vụ luôn qua repository**; Guid tuần tự dùng sẵn của EF Core SQL Server; `CreatedAt` qua `AuditInterceptor` + `TimeProvider`; `UserToken` là aggregate riêng; consumer gọi MediatR command (logic ở Application).
- Sửa `g1-account.md` cho khớp code T0.5: mã lỗi PascalCase (`EmailTaken`, `TokenInvalid`…); token sai trả 422 (`DomainException`); bỏ `ResendTooSoon` — gửi lại trong 60 giây thì consumer bỏ qua im lặng (báo lỗi sẽ lộ email có tài khoản); message đổi tên `SendVerificationEmailMessage` / `SendPasswordResetEmailMessage`; email gồm cả vi + en. Cập nhật theo: `g1-hd-dang-ky.puml`, `g1-td-dang-ky.puml`, `g1-td-dang-nhap.puml`, mockup.
- T1.1 code xong trên `task/T1.1-register`: Claude viết code (Codex bị ngắt 60 giây/lượt), Codex chạy `dotnet add package` (Ardalis.Specification 9.3.1, Ardalis.Specification.EntityFrameworkCore 9.3.1, MailKit 4.18.1), build, `migrations add T1_1_Accounts`, test. Build 0 warning; test 68/68 pass, chạy 2 lần ổn định (trong đó có test chứng minh consumer chạy trong transaction: gửi mail lỗi → token bị rollback → thử lại gửi được). Khác đặc tả: `AccountErrorCodes` đặt ở Domain; thêm `EmailTokenIssuer` (bước 2–4 consumer dùng chung); tắt Required ngầm định của ASP.NET Core để lỗi thiếu trường đi qua FluentValidation. Viết mục 9, tag `ref/T1.1` → `ui-test`.
- Thêm `README.md` ở gốc repo: lệnh chạy máy dev + bảng địa chỉ / cổng (API, Scalar, smtp4dev, RabbitMQ, Seq, SQL Server). Task nào thêm container / cổng mới thì cập nhật bảng này.
- Quy ước mục 9 (Huy): nhóm gõ lại theo **use case** (lát cắt dọc qua các lớp), không theo lớp. Viết lại mục 9 của T1.1: nhóm 1 Domain (Huy đã gõ) → 2 Đăng ký → 3 Gửi mail + xác thực → 4 Gửi lại mail → 5 Quên / đặt lại mật khẩu → 6 Rate limit → 7 Test. Sửa theo: CLAUDE.md, AGENTS.md, `_TEMPLATE.md`.
- 2026-10-01 T1.1: Huy gõ xong nhóm 1–2. Rà tên: giữ đổi tên của Huy cho domain event / method (`EmailVerificationRequested`, `RequestEmailVerification()` — cùng mẫu `PasswordResetRequested`); trả lại `SendVerificationEmailMessage` (gửi đi là *email xác thực*) và `TokenPurpose.Refresh` (khớp ERD, không lặp chữ Token); sửa typo `uerId`, `null!` → `null`, lambda `u =>` → `user =>`, `HasLetterAndDigit` về private. Ghi quy ước đặt tên vào `T1.1.md` mục 9 + AGENTS.md. Build 0 warning, test 68/68. Gắn lại tag `ref/T1.1` (501a8af).
- Quy ước mục 9 (Huy): trong mỗi nhóm use case, gõ **từ chỗ gọi xuống chỗ được gọi** (outside-in) để biết tham số được truyền thế nào; chấp nhận báo đỏ tạm, build ở điểm dừng. Viết lại T1.1 mục 9 từ nhóm 3 (tách: 3 gửi mail, 4 xác thực, 5 gửi lại, 6 quên/đặt lại, 7 rate limit, 8 test). Sửa theo: CLAUDE.md, AGENTS.md, `_TEMPLATE.md`.
- Mục 9 (Huy): thêm dòng `↳ gặp:` dưới mỗi file — tên của dự án mà file đó dùng (theo thứ tự xuất hiện) → file chứa nó, để gặp tên nào mở file đó gõ luôn. Ghi ở hướng dẫn, không ghi vào code. Đã thêm cho T1.1 nhóm 3–7.
- 2026-10-04 Đổi tên `SecureToken` → `RandomToken` (rõ nghĩa hơn; không dùng `TokenService` vì T1.4 có JWT và class này là static thuần). `EmailTokenIssuer`: biến kiểu `UserToken` đặt đồng bộ `latestUserToken` / `oldUserTokens` / `newUserToken`, `lifeTime` → `lifetime`, sửa comment cooldown. Gắn lại `ref/T1.1`.
- T1.1: Huy gõ xong nhóm 3. Tách `Infrastructure/DependencyInjection.cs` theo mục (đề xuất của Huy): `Persistence/PersistenceServiceRegistration.cs`, `Messaging/MessagingServiceRegistration.cs`, `Email/EmailServiceRegistration.cs`; file gốc chỉ còn gọi `AddPersistence/AddMessaging/AddEmail`. Giữ route tường minh `[Route("api/auth")]` thay vì `[controller]` (URL là hợp đồng với FE, tên nhiều từ cần kebab-case). Quy ước ghi AGENTS.md.
- T1.1: Huy gõ xong nhóm 4, 5, 7 (nhóm 6 giống nhóm 3–4 nên chỉ đọc). Kiểm tra lần cuối: phát hiện `VerifyEmailCommandHandler` thiếu `SaveChangesAsync` (xác thực không được lưu) → thêm lại; trả tiêu đề email xác thực về song ngữ; đồng bộ tên `userTokenRepository` / `userToken` / `emailTokenIssuer` sang 2 handler đặt lại mật khẩu; sửa 3 comment chưa chính xác. Build 0 warning, test 68/68. Gắn lại `ref/T1.1`. Chờ Huy commit + merge.
- 2026-10-04 T1.1 → `done`: Huy commit `c0ab1e1`, merge `--no-ff` vào `main` (`7fcb61b`). Viết báo cáo tuần G-1 phần 1 (D1, D2, D7, T1.1) cho Huy dán vào Google Docs. Tiếp theo: đặc tả T1.4.
- 2026-10-05 T1.4 → `spec`: viết `plan/tasks/T1.4.md`. Chốt: gói JwtBearer đặt ở Infrastructure (Api dùng lại); `FallbackPolicy` = phải đăng nhập (endpoint công khai ghi rõ `AllowAnonymous`); `me` ở `CurrentUserController` riêng; **không migration**, chưa tạo danh mục quyền (G1 chưa có quyền nghiệp vụ → T3.1); tài khoản mẫu seed lúc khởi động ở Development (`DevSeed`), tạo bằng `User.CreateActive`; thêm mã lỗi `Unauthorized` / `Forbidden` vào `g1-account.md`. Codex kết nối lại bằng tài khoản mới (tool `codex`), thư mục mặc định `C:\Windows\System32` → luôn ghi đường dẫn repo trong prompt.
- T1.4 (Huy): làm `ICurrentUser` (Application) + `HttpCurrentUser` (Api) ngay ở T1.4 thay vì chờ T3.1; `/me` dùng làm mẫu. Phân biệt: `ICurrentUser` = ai đang gọi (từ JWT), repository = dữ liệu User; use case chưa đăng nhập và consumer không dùng.
- 2026-10-05 T1.4: nhánh `task/T1.4-login` đã có sẵn code (tạo 10:32, không qua phiên này). Claude đọc toàn bộ mã nguồn: khớp đặc tả, chưa thấy lỗi. Codex báo `Connection closed` → build/test/`has-pending-model-changes` **chưa chạy lại**; chưa gắn `ref/T1.4`, chưa viết mục 9.
- 2026-10-05 Codex nối lại bằng tool chạy nền (`codex_start` / `codex_status`, truyền `cwd` = gốc repo) → hết giới hạn 60 giây/lượt. T1.4 chạy lại: build lỗi 1 `using` thừa ở `SessionApiTests.cs` (Claude xóa) → build 0 warning / 0 error, test 99/99 (Application 39, Infrastructure 15, Api 45), `has-pending-model-changes`: không đổi model.
- 2026-10-05 T1.4 → `retype`: viết mục 9 (8 nhóm: nền lỗi → đăng nhập → làm mới / đăng xuất → kiểm JWT + `ICurrentUser` + `/me` → permission → rate limit → tài khoản mẫu → test), sửa `g1-td-dang-nhap.puml` (`RefreshSessionCommand`), gắn tag `ref/T1.4`.
- T1.4 mục 9 (Huy nhắc): bỏ nhóm "Nền" — không gom file theo lớp ở đầu. Mã lỗi, `UnauthorizedException`, `ForbiddenException`, nhánh 401 / 403 của middleware chuyển vào nhóm Đăng nhập (ngay sau handler ném chúng); `User.CreateActive` chuyển vào nhóm Tài khoản mẫu (sau `DevAccountSeeder` gọi nó). Còn 7 nhóm, đánh số lại 1–52. Quy tắc cho các task sau: **không có nhóm "nền / chuẩn bị"**, mọi file nằm ở use case đầu tiên dùng nó.
- 2026-10-05 Quyết định (Huy): **bỏ Mapster**. Map tay trên DTO; danh sách dùng `Query.Select` của Specification (từ T3.1). Đã sửa `AGENTS.md`, `base-reference.md`, `T0.5.md`, ghi PROJECT.md mục 12.
- 2026-10-06 T1.4: kiểm bản gõ lại nhóm 1 — sửa `Verify` ngược tham số, `Role.Name` → `Role.Code`, 403 cho chưa xác thực / chờ duyệt, thêm lại băm giả khi email không tồn tại. Rà tên toàn `be/src` (Huy yêu cầu): spec của UserToken theo mẫu `<Entity>By<Khóa>Spec` (`UserTokenByHashSpec`, `ActiveUserTokensSpec`, `LatestUserTokenSpec`); hàm trả exception đặt `Create…Exception()`; `SessionResult.AccessTokenExpiresInSeconds`; `SmtpOptions.UseStartTls` (đổi cả khóa appsettings); `CreateFixedWindowPartition`, `GetRateLimitOptions`; `RefreshTokenCookie.CookiePath` / `BuildCookieOptions`; biến local viết tắt đổi rõ nghĩa. Build 0 warning, test 99/99. Gắn lại `ref/T1.4` (afe9c21).
- Quy ước đặt tên bổ sung: hàm trả về exception / đối tượng mới bắt đầu bằng động từ (`Create…`, `Build…`); biến local không viết tắt (`res`, `x`, `value`, `result` → nói rõ nội dung); chuỗi token gốc luôn có tiền tố `raw` (`rawToken`, `rawRefreshToken`).
- 2026-10-06 T1.4: kiểm bản gõ lại nhóm 2–4. Sửa: thiếu `MapInboundClaims = false` trong `AuthenticationExtensions` (claim `sub` bị đổi tên → `/me` 401); `RevokeAllSessionAsync` → `RevokeAllSessionsAsync`; `userClaim` → `userIdClaim`; `hashedRefreshToken` → `tokenHash` (đồng bộ các handler khác); `CreateSessionExpiredException` về dạng block. Comment của Huy giữ nguyên. Build 0 warning, test 99/99.
- 2026-10-07 T1.4 → `done`: Huy gõ xong nhóm 5–6, Claude kiểm lần cuối bằng diff với `ref/T1.4` (chỉ còn khác comment / cách xuống dòng; sửa 1 thông báo lỗi của `DevAccountSeeder`). Build 0 warning, test 99/99, không đổi model. Huy commit + merge `--no-ff` vào `main`. Viết báo cáo tuần G-1 phần 2 (T1.4). G1 còn T1.3, T1.2.
- 2026-10-07 T1.4 merge vào `main` (`08c4b7b`). T1.3 → `spec`: viết `plan/tasks/T1.3.md`. Chốt phạm vi: chỉ dựng **Shell B** (Shell A → T3.3, Shell C → T7.2 theo nguyên tắc làm tăng dần — khác mô tả cũ "3 shell"); chưa có API client / TanStack Query / proxy (T1.2); phông `@fontsource/be-vietnam-pro`; react-router v7; Vitest + Testing Library; giữ antd v5.
- T1.3 (Huy): chốt kiến trúc FE `page → component → hook → api → lib/apiClient` theo nhóm chức năng (`features/<nhóm>/`), **không có lớp service riêng** (hook TanStack Query thay vai trò đó); mọi file `fe/src` có comment đầu file (là gì, chứa gì, ai dùng); FE cũng theo quy trình gõ lại (mục 9 + tag `ref/<ID>`). Đã ghi vào `T1.3.md` và `AGENTS.md`.
- 2026-10-07 T1.3 → `retype` (làm tay): Huy duyệt đặc tả, chọn **tự làm tay từng bước** như khung BE ở G0 (lần đầu chạm công cụ FE) và dùng **npm** (không yarn / pnpm). Từ T1.2 quay lại quy trình Codex → gõ lại.
- 2026-10-08 T1.3: Huy làm tay xong bước 1–5 và 2 trang của bước 6, nhờ Claude làm nốt. Claude viết `ShellB`, `ShellBHeader`, `router`, `AppProviders`, `main.tsx`, test (Vitest 5.0.3 + Testing Library + jsdom; `mockMatchMedia`, `renderApp`, 8 test / 3 file), README. Codex cài gói + chạy kiểm tra: format / lint / typecheck đạt, test 8/8, build đạt (cảnh báo bundle 722 kB > 500 kB do antd — chia nhỏ khi có nhiều trang). Test chạy chậm (~160 giây, nạp antd vào jsdom). Viết hướng dẫn gõ lại (3 nhóm, 15 mục), gắn tag `ref/T1.3`.
- 2026-10-08 Quy ước (Huy): **mục 9 không có nhóm test** (BE và FE) — Huy không gõ lại test; Huy báo gõ xong thì Claude kiểm rồi **gửi lệnh chạy thử**. Sửa CLAUDE.md, AGENTS.md, `_TEMPLATE.md`, T1.3 mục 9. Cập nhật ghi chú Codex chạy nền (`codex_start` / `codex_status`) trong CLAUDE.md.
- 2026-10-08 T1.3 → `done`: Huy gõ lại nhóm Router + Shell B; Claude kiểm bằng diff với `ref/T1.3` (chỉ khác comment). format / lint / typecheck / build đạt, test 8/8. Huy commit + merge `--no-ff` vào `main`.
- 2026-10-08 T1.3 merge vào `main` (`43cc91d`). Báo cáo tuần G-1 phần 3 (T1.3). T1.2 → `spec`: viết `plan/tasks/T1.2.md`. Chốt: proxy `/api` của Vite thay CORS; access token chỉ trong bộ nhớ; `refreshSession` chỉ 1 request đang bay (StrictMode + xoay vòng refresh token); xác thực email dùng `useQuery` theo token; chặn route + 403 dời sang T3.3; mọi vai trò tạm về `/` sau đăng nhập (`roleLandingPaths`).
- 2026-10-08 Huy duyệt T1.2; chặn route theo quyền + trang 403 chính thức dời sang **T3.3** (ghi vào mô tả T3.3). T1.2 → `codex`.
- 2026-10-08 T1.2: Codex viết bản đầu (36 file mới). Claude review: vòng import `lib/apiClient` ↔ `features/auth/api` (lib không được phụ thuộc features → kiểu phiên + gọi `/auth/refresh` chuyển vào lib), `<Link>` bọc `<Button>`, hook form trộn 3 việc, bootstrap dùng `useQuery` + setState, link gửi lại email sai chỗ ở trang đăng nhập, khóa i18n viết tắt, số 60 000 rải rác, `if` không ngoặc (thêm luật ESLint `curly`). Lượt sửa của Codex bị ngắt giữa chừng (để lại 5 file mất dấu tiếng Việt trong comment) và Codex báo lỗi cả với lệnh thử → Claude tự sửa nốt (tách `useFormErrors` / `useAuthFormRules` / `getErrorMessage`, sửa comment, test), tự chạy kiểm tra trong máy ảo Linux (bản sao `fe` cài gói riêng): đạt hết, test 18/18. Viết mục 9 (6 nhóm, 46 mục), gắn tag `ref/T1.2`. T1.2 → `retype`.
- 2026-10-09 Quyết định (Huy): FE gọi API bằng **axios** (thay `fetch`). Sửa đặc tả T1.2 mục 3 trước, rồi Codex đổi `lib/apiClient.ts` (đối tượng `apiClient` + interceptor gắn token / làm mới phiên khi 401 / đổi lỗi thành `ApiError`), `features/auth/api.ts`, test dùng `axios-mock-adapter`. Ghim `axios@1.20.0`, `axios-mock-adapter@2.1.0`. Claude review + chạy lại: format / lint / typecheck / build đạt, test 25/25. Sửa mục 9 (#1, #6, #19), ghi vào PROJECT.md + AGENTS.md; gắn lại tag `ref/T1.2`.
- 2026-10-11 T1.2: Huy gõ lại xong nhóm 1 (Claude sửa 2 lỗi: `setIsPending(true)`, thiếu `/` ở `"/auth/refresh"` làm treo khi refresh 401; sửa tên `boostrap`). Quy ước mới (Huy): **chia phần trong file** — hàm cùng việc đặt cạnh nhau, dòng comment tiêu đề mỗi phần (ghi CLAUDE.md, AGENTS.md); Codex áp vào 16 file T1.2. Chụp giao diện bằng Chrome cho báo cáo tuần → lộ 2 lỗi nhỏ, đã sửa: lỗi mật khẩu trùng chữ gợi ý (thêm khóa `validation.password`), nền thông báo thành công xám đục ở nền sáng (khai `colorSuccessBg` / `colorSuccessBorder`). Test 25/25. Báo cáo tuần G-1 phần 4 (T1.2). Gắn lại tag `ref/T1.2`.
- 2026-10-14 T1.2: Huy gõ lại xong nhóm 2–3; Claude sửa lỗi bản gõ lại (`description?` của `AuthCard` làm hỏng typecheck; khóa i18n sai `auth.header.forgotPassword`, `auth.checkEmail.senTo`, `auth.checkMail.*`; thiếu khoảng trắng trước email; `confimPassword`; `==` → `===`). Quyết định (Huy): nhóm 4–6 chỉ đọc, không gõ lại. Quy ước comment: viết hoa chữ cái đầu mỗi ý (trừ khi mở đầu bằng tên trong code); dòng trống chia vùng trong hàm và JSX — Codex áp cho 28 file T1.2. format / lint / typecheck / build đạt, test 25/25.
- 2026-10-14 T1.2 → `done`: Huy commit `6ac58d2` + merge `--no-ff` vào `main` (`7e22264`). **G1 hoàn thành.** Báo cáo tuần G-1 phần 4 (T1.2) đã viết.
- 2026-10-15 Báo cáo khóa luận: tạo project Overleaf "Khoa luan ConfHub" (XeLaTeX, khung đủ chương). Viết phần G1 Tài khoản: mục 3.2 (UC01/UC02, BR01–BR15, biểu đồ hoạt động / trạng thái / tuần tự, ERD 3 bảng, API) + mục 4.2 (luồng BE, outbox, JWT + refresh, bảo mật, FE, 9 ảnh giao diện). Biểu đồ PNG ở `docs/diagrams/png/`, thêm `g1-erd-tai-khoan.puml`; ảnh ở `docs/screenshots/g1/`. Biên dịch trên Overleaf: 0 lỗi.
- 2026-10-15 T2.1 → `spec`: viết `plan/tasks/T2.1.md`. Chốt (Huy): diễn giả **chưa khai giờ rảnh = rảnh mọi lúc**; đã khai thì chỉ các khoảng đã khai. Claude chọn: mô hình nhiều ngày + khung nghỉ (khớp ConferenceDay / BreakSlot); chồng giờ = hai khoảng thời gian giao nhau; phòng có thể chưa gán trong `Schedule`; quy mô phiên = `ExpectedSize` hoặc số người quan tâm; chuẩn hóa f theo cận cố định của bài toán (C / tổng đồng quan tâm, B / (số phòng / 2) theo bất đẳng thức Popoviciu, S / sức chứa lãng phí tối đa); id kiểu `int`. Ví dụ 6.5 làm test: C = 35 → 5, S = 164, f ≈ 0,670247 → 0,145247. Chờ Huy duyệt.
- 2026-10-15 Huy duyệt đặc tả T2.1 → `codex`. Thêm `docs/design/scheduling-algorithm.md`: giải thích thuật toán theo giai đoạn 0–7 (dữ liệu, H1–H5, C / B / S, chuẩn hóa, tham lam + Hungarian, cải thiện cục bộ, luyện kim, xếp lại, cold start) với công thức và số liệu ví dụ 6.5.
- 2026-10-15 T2.1: Codex lỗi (mọi lần giao đều `failed` ngay, kể cả yêu cầu trivial) → Huy đồng ý để Claude tự viết. Claude cài .NET SDK 10 trong môi trường làm việc, viết 22 file `ConfHub.Scheduling` + project test `ConfHub.Scheduling.Tests` (13 file, thêm vào `ConfHub.slnx`), build / chạy thử bằng bộ xUnit giả lập trước; sau đó Codex (đã chạy lại được) chạy `dotnet build ConfHub.slnx` (0 warning, có StyleCop + Roslynator) và `dotnet test tests/ConfHub.Scheduling.Tests` (88/88) trên máy Huy. Ví dụ 6.5: C = 35 / 5, S = 164, f = 0,6702465 / 0,1452465. Quyết định mô hình ghi ở PROJECT.md 6.6. T2.1 → `retype` (không có giao diện nên bỏ bước `ui-test`).
- 2026-10-20 Quy ước học code (Huy): mục 9 mỗi nhóm có **Luồng nhóm** (ai gọi ai, tham số từ đâu, giá trị ví dụ) + **Điểm debug** (câu lệnh đặt breakpoint, file test + tên test để Debug Test); học theo thứ tự đọc luồng → debug trên code tham khảo → gõ lại (ghi CLAUDE.md). Thêm "Luồng chạy ví dụ 6.5" vào `docs/design/scheduling-algorithm.md`; comment "Dùng ở / Helper của" cho mọi phương thức `ConfHub.Scheduling`.
- 2026-10-21 T2.1 → `done`: Huy gõ lại nhóm 1–4 (nhóm 5 `Generation/` giữ bản tham khảo); Claude kiểm bằng diff với `ref/T2.1`, sửa qua 3 lỗi bản gõ lại (`CanHost` chạy từ mốc 0 + `_slots[-1]`, thiếu `!` trong `Schedule.Place`, `<=` thay `<` trong `CalculateLoadStdDev`). Build 0 warning, test 88/88. Huy commit `d9a5210` + merge `--no-ff` vào `main` (`301f1f5`). Báo cáo tuần G-2 phần 1 (T2.1) ở `scratch/bao-cao-tuan-G2-phan1-T2.1.md`. Codex lỗi trước đó do hết phiên đăng nhập (`codex login` lại là chạy).
- 2026-10-21 T2.2 → `spec`: viết `plan/tasks/T2.2.md`. Claude chọn: độ ràng buộc = số mốc bắt đầu hợp lệ − số phiên của diễn giả bận nhất (bằng nhau giữ thứ tự đầu vào); chọn mốc bằng f đầy đủ (`Evaluate` trên bản sao), hòa lấy mốc sớm; Hungarian theo **nhóm cùng khoảng thời gian** (phòng đang giữ + phòng trống), hòa thì giữ phòng cũ; M1 = thứ tự đầu vào + mốc / phòng đầu tiên; M2 = tham lam với trọng số (0, 2/3, 1/3); phương pháp trả lịch + phiên chưa xếp (không tự tính f). Tính tay ví dụ 6.5: tham lam C = 35 đúng bảng, M1 và M2 đều ra C = 5. Chờ Huy duyệt.
- 2026-10-21 Huy duyệt đặc tả T2.2 → `codex`.
- 2026-10-21 T2.2: Codex làm lượt 1 (142 test pass, ví dụ 6.5 khớp: tham lam C = 35, M1 / M2 C = 5) nhưng mọi phương pháp chỉ xếp 35–60 % phiên. Claude phân tích: lỗi ở **bộ sinh phòng T2.1** (quy mô phiên tập trung 40–75, phòng chia tỉ lệ cố định → phần lớn phiên chỉ vừa 1 phòng; Large có 4 phòng không phiên nào vừa). Đổi phạm vi (đặc tả 3.5): sức chứa phòng theo phân vị quy mô; đổi `Infeasible` của Hungarian 10^18 → 10^9 (tránh tràn long). Claude chạy thử trước rồi giao Codex lượt 2: build 0 warning, test 147/147; tham lam xếp ≥ 98 %, C trung bình thấp hơn M1 ~35–50 %. Ghi PROJECT.md 6.7. Viết mục 9 (bản đồ + luồng nhóm + điểm debug), gắn tag `ref/T2.2`. T2.2 → `retype`.
- 2026-10-24 T2.2 mục 9: đổi thứ tự nhóm — nhóm 1 là người điều phối `GreedyScheduler`, nhóm 2 gán phòng (`Rooms/`), nhóm 3 M1 / M2 + bộ sinh (Huy: học người điều phối trước, chi tiết sau). Từ nay mục 9 xếp nhóm điều phối lên đầu.
- 2026-10-27 T2.2 → `done`: Huy gõ lại nhóm 1–2 (nhóm 3 M1 / M2 + bộ sinh giữ bản tham khảo, Claude chỉnh `FirstFitScheduler` theo cách viết của Huy). Claude kiểm bằng diff với `ref/T2.2` + chạy lại: sửa 4 lỗi bản gõ lại — `BuildGroupSessionIds` lấy khoảng giờ của phiên đang thử thay vì phiên đã đặt (sinh 1 vi phạm H3 ở Medium seed 1), `ValidateSessionOrder` duyệt nhầm tập vừa dựng thay vì `sessionOrder`, `HungarianAlgorithm.Solve` thiếu kiểm null, `p` / `way` kiểu `long` → `int`; giữ tên `CalculateDegree` của Huy (sửa test theo). Build 0 warning, test 147/147. Báo cáo tuần G-2 phần 2 ở `scratch/bao-cao-tuan-G2-phan2-T2.2.md`.
- 2026-10-27 Huy commit `5ca6cd9` + merge `--no-ff` vào `main` (`8130a83`), đã push.
- 2026-10-27 T2.3 → `spec`: viết `plan/tasks/T2.3.md`. Claude chọn: Q1 lấy K = 3 phiên đóng góp cao nhất; dời dùng lại kiểm + Hungarian của tham lam; hoán đổi đổi cả mốc lẫn phòng với phiên không chồng giờ (khớp bảng 6.5: C ↔ B nhận, A ↔ D bị H4); leo đồi chọn bước tốt nhất; khởi động lại 10 lần (giữ lịch nhiều phiên nhất rồi f nhỏ nhất); luyện kim Θ₀ = 0,05, α = 0,95 mỗi 20 bước, dừng Θ < 1e-4 rồi leo đồi; thêm M3R. **Tách** xếp lại + phạt xáo trộn sang task mới **T2.5** (T2.4 phụ thuộc thêm T2.5). Chờ Huy duyệt.
- 2026-10-27 Huy duyệt đặc tả T2.3 → `codex`.
- 2026-10-27 T2.3: Codex viết đủ 9 file + 8 file test rồi lỗi (các lần giao sau đều `failed` ngay). Claude review code (khớp đặc tả; 9 file cũ chỉ thêm comment "Dùng ở:"), build + chạy đủ test bằng bản giả lập xUnit: pass hết (~220 trường hợp, ~1 phút). Ví dụ 6.5: leo đồi đúng 1 bước C ↔ B, C = 35 → 5. Đo Small / Medium / Large seed 1–3 (mục 6.1 đặc tả): M3 giảm C 20–32 % so với tham lam, M3R 33–43 %, M4 mặc định thường trùng M3 (dò tham số ở T2.4). Ghi PROJECT.md 6.8, viết mục 9. Chưa gắn `ref/T2.3`: cần build có StyleCop trên máy Huy. T2.3 → `retype`.
- 2026-10-27 T2.3: Huy build trên máy báo SA1515 (`Schedule.cs`, comment "Dùng ở:" ngay sau khối `/* */`) → Claude chuyển dòng lên trên, bỏ 2 dòng "Dùng ở: T2.3" chung chung, đổi các file mới / dòng Codex chèn từ LF sang CRLF. Huy chạy lại: build 0 warning, test pass.
- 2026-10-29 T2.3 → `done`: Huy gõ lại `ConflictContribution`, `NeighborhoodMoves`, `LocalSearch`, `SimulatedAnnealing`, `RestartScheduler` (các file khác giữ bản tham khảo; không gắn `ref/T2.3`, Claude so với bản đã review). Claude sửa 6 lỗi bản gõ lại: `Calculate` đổi thành private `CalculateContributions` (test và T2.4 gọi `Calculate` → lỗi biên dịch); `TryMove` thiếu chặn phiên chưa đặt / dời về mốc cũ (phiên chưa xếp bị thêm vào lịch); luyện kim chấm `currentSchedule` thay vì lịch lân cận và so Δ với f tốt nhất thay vì f hiện tại (M4 thành bước ngẫu nhiên không có tiêu chí Metropolis); `temperature >` thay `>=`; M3R chạy `RestartCount + 1` lần và không cập nhật `bestPlacedCount` khi gặp lần tốt hơn; bổ sung comment "Dùng ở / Helper của". Chạy lại: 220/220 pass (bản Huy trước khi sửa: 4 test fail).
- 2026-10-29 Huy commit `7d1f8bc` + merge `--no-ff` vào `main` (`9fce756`), đã push.
- 2026-10-29 T2.5 → `spec`: viết `plan/tasks/T2.5.md`. Claude chọn: D = số phiên (có ở cả lịch gốc và bài toán mới) chưa xếp / khác mốc / khác phòng, f' = f + w₄·D/n, w₄ = 0,5; 4 bước: giữ phiên còn hợp lệ (ghim trước, thứ tự nhập) → tham lam xếp tiếp trên lịch đang giữ (`GreedyScheduler.Complete`, chọn mốc theo f') → nhường chỗ một bậc (gỡ 1 phiên không ghim chồng giờ, chỉ nhận khi xếp được cả hai) → leo đồi với f'; phiên ghim không bị dời / đổi phòng; thêm `ChangeScenario` (mất phòng, diễn giả bận một ngày) cho test và T2.4. Ví dụ tính tay trên 6.5 (Hoa chỉ rảnh 10h): D = 2, f' = 0,9202465; ghim C → B chưa xếp, f' = 0,2823944. Chờ Huy duyệt.
- 2026-10-29 Huy duyệt đặc tả T2.5 → `codex` (Codex chạy lại được).
- 2026-10-29 T2.5: Codex viết 6 file mới + sửa 16 file cũ (7 file chỉ thêm comment "Dùng ở") + 4 file test mới, thêm test vào 7 file test cũ; build 0 warning, test 268/268 (Debug 3 phút 9 giây, Release 1 phút 7 giây). Ví dụ 3.6 khớp đúng số. Claude review code (khớp đặc tả) và sửa nhỏ: `ChangeScenario` từ chối dữ liệu không kèm nguyện vọng (trước đó im lặng dựng ma trận rỗng), gom dòng "Dùng ở" của `Schedule.TryGetPlacement` lên trên khối ví dụ, giảm `RestartSchedulerTests` dữ liệu sinh từ seed 1–5 xuống 1–3 (phần chậm nhất của bộ test). Chạy lại bằng xUnit giả lập: 266/266, ~40 giây Release. Đo (mục 6.1): mất phòng → xếp lại dời 12–19 phiên so với chạy lại M3 27–97. Ghi PROJECT.md 6.9, viết mục 9. Codex lỗi ở lần build kiểm cuối nên chưa gắn `ref/T2.5`. T2.5 → `retype`.
- 2026-11-03 T2.5 → `done`: Huy gõ lại `Rescheduler` (các file khác giữ bản tham khảo; không gắn `ref/T2.5`, Claude so với bản đã review). Claude sửa 1 lỗi bản gõ lại: `KeepValidSessions` thiếu `continue` sau khi ghi phiên bị gỡ, nên phiên hết hợp lệ vẫn bị đặt vào lịch giữ lại (14/17 test `ReschedulerTests` fail: lịch đầu vi phạm, phòng không tồn tại); bổ sung comment "Dùng ở / Helper của" + tiêu đề phần, sửa comment nói `KeepValidSessions` phụ thuộc `ChangeScenario`. Chạy lại: 266/266 pass.
- 2026-11-03 Huy commit + merge T2.5 vào `main` (`6a001b1`). Quy ước mới (Huy): bỏ comment "Dùng ở" (chỗ gọi hàm), chỉ ghi nội dung hàm hoặc "Helper của …"; ghi CLAUDE.md + AGENTS.md. Claude xóa "Dùng ở" trong `ConfHub.Scheduling` + test (50 file; hàm chỉ có "Dùng ở" thì đổi phần mô tả trong ngoặc thành comment nội dung, constructor bỏ hẳn) và 22 file `fe/src` (giữ ý quan trọng, vd StrictMode, BR08); giữ `JwtOptions` (cấu hình dùng ở 2 nơi phải khớp).
- 2026-11-03 Huy commit + merge bỏ "Dùng ở" (`def0e60`). T2.4 → `spec`: viết `plan/tasks/T2.4.md` (nhánh `task/T2.4-experiments`). Claude chọn: chỉ số tính trên dữ liệu sinh 1–8, 10 (9 và 11 cần dữ liệu thật → T11.1); thư viện `Evaluation/` (MetricsCalculator, gán phòng tham lam làm mốc cho chỉ số 10) để T11.1 dùng lại; console `be/tools/ConfHub.Experiments` chạy 5 thực nghiệm (phương pháp, trọng số, lưới Θ₀ × bước của M4, xếp lại × w₄, phòng) × 3 quy mô × seed 1–10, ghi CSV + `summary.md` (trung bình ± độ lệch chuẩn) vào `docs/experiments/T2.4/`. Chờ Huy duyệt.
- 2026-11-03 Huy duyệt đặc tả T2.4 → `codex`. Báo cáo tuần G-2 phần 4 (T2.5) ở `scratch/bao-cao-tuan-G2-phan4-T2.5.md`.
- 2026-11-03 T2.4: Codex làm lượt 1 (build 0 warning, 283/283 test, số mục 3.4 khớp; methods / weights / annealing / rooms chạy đủ 10 seed, 0 vi phạm) nhưng dừng ở kịch bản "diễn giả bận ngày 0": Small seed 1 chọn diễn giả chỉ rảnh ngày 0 → `ChangeScenario` từ chối. Claude sửa đặc tả 3.1 ý 4: chỉ chọn diễn giả còn giờ rảnh ở ngày khác, không còn ai thì `skipped`. Giao Codex lượt 2.
- 2026-11-03 T2.4: Codex lượt 2 chọn diễn giả còn ngày rảnh khác; chạy đủ 5 thực nghiệm seed 1–10 (110 s, 0 ca `skipped`), build 0 warning, 283/283 test. Claude review code (`Evaluation/` khớp đặc tả; console chỉ điều phối), chạy lại 17 test mới bằng bản giả lập: pass. Kết luận ghi PROJECT.md 6.10: giả thuyết đạt (M3 giảm C 48–54 % so với M1, 0 vi phạm); M4 mặc định ≈ M3, 100 bước mỗi mức nhiệt tốt hơn rõ; xếp lại dời 12–18 phiên so với 28–89 khi chạy lại; **gán phòng tham lam toàn lịch cho S nhỏ hơn phòng của M3** (Hungarian chỉ tối ưu trong nhóm cùng khoảng + hoán đổi Q3 đổi luôn phòng). Hai đề xuất chờ Huy chốt. Viết mục 9. T2.4 → `retype`.
- 2026-11-03 Huy chốt làm cả 2 đề xuất của T2.4 → task mới **T2.6** (phụ thuộc T2.4; T11.1 đổi phụ thuộc T2.4 → T2.6). T2.6 → `spec`: viết `plan/tasks/T2.6.md`. Claude chọn: gán lại phòng chạy một lần ở cuối `LocalSearch.Improve` (nên M3, M3R, M4, xếp lại đều có; tham lam đứng riêng không), 2 thứ tự (giờ bắt đầu; quy mô giảm dần) mỗi phiên lấy phòng nhỏ nhất đủ chỗ, phiên ghim giữ phòng, chấm bằng bộ chấm của leo đồi (f hoặc f'), chỉ nhận khi giảm; tách phần best-fit dùng chung với `GreedyRoomBaseline`. Chờ Huy duyệt.
- 2026-11-03 T2.4 → `done` không gõ lại riêng (Huy): phần gõ của T2.4 (`Program`, `MethodExperiment`, `MetricsCalculator`, `GreedyRoomBaseline`) gộp vào mục 9 của T2.6, vì T2.6 sửa `GreedyRoomBaseline`; không gắn `ref/T2.4`. Huy duyệt T2.6 → `codex` sau khi T2.4 merge.
- 2026-11-03 Huy commit + merge T2.4 (`c38db70`). T2.6: Codex hết lượt dùng → Huy để Claude tự viết. Sửa đặc tả 3.1 ý 2 khi code: gán lại phòng nằm **trong** vòng leo đồi (vòng nào hết phép dời / hoán đổi tốt hơn thì thử; nhận thì đi tiếp), để chạy từng vòng và chạy một lần cho cùng kết quả. Claude viết `Rooms/BestFitRoomAssigner`, `Rooms/RoomReassigner`, chuyển `RoomBaselineResult` sang `Rooms/`, sửa `LocalSearch`, `ImprovementOptions` (100 bước), `GreedyRoomBaseline`; 3 file test mới. Chạy bằng xUnit giả lập: 293/293 pass (283 test cũ pass nguyên, chỉ sửa test giá trị mặc định 20 → 100). Viết mục 9 (gồm phần gõ lại của T2.4). Chờ Huy build có StyleCop + chạy lại thực nghiệm.
- 2026-11-03 Huy chạy lại thực nghiệm ra `docs/experiments/T2.6/` (155 s, mọi lịch 0 vi phạm). Claude ghi PROJECT.md 6.10 ý 8: M4 giờ ngang M3R mà nhanh ~3 lần; phòng của M3 ngang gán tham lam (Large S 1117 → 1045); xếp lại dời thêm ~1 phiên. T2.6 → `retype`.
- 2026-11-04 Huy gõ lại `BestFitRoomAssigner`, `RoomReassigner` (chuyển `OrderByStart`, `OrderBySizeDescending` sang `RoomReassigner` — hợp lý hơn: chọn thứ tự là chiến lược của bên gán lại). Claude kiểm: logic đúng (phiên ghim duyệt thẳng `lockedSessionIds`, cùng kết quả); sửa chỗ gọi trong `GreedyRoomBaseline` và `BestFitRoomAssignerTests`, thêm comment nội dung cho 2 hàm public, viết hoa vài comment. Quy ước mới (Huy): cho phép comment cùng dòng sau điều kiện → tắt SA1108 trong `be/.editorconfig`, ghi CLAUDE.md. Chạy lại: 293/293 pass.
- 2026-11-04 T2.6 → `done` (Huy): chưa gõ lại 3 file của T2.4 (`MetricsCalculator`, `Program`, `MethodExperiment`) — để sau, khi cần cho T11.1. Huy commit + merge.
- 2026-11-04 Huy commit `439e15d` + merge `--no-ff` vào `main` (`3f6d8ae`), đã push (lần đầu GitHub lỗi 500, push lại được). Build 0 warning, test 293/293 (Debug 3 phút 36 giây — vượt ngưỡng 3 phút, giảm seed test M4 khi cần). **G2 xong phần thư viện thuật toán** (T2.1–T2.6); còn báo cáo tuần G-2 cho T2.3, T2.4, T2.6 và phần báo cáo thuật toán trên Overleaf.
- 2026-11-04 Overleaf: Huy đăng nhập lại MCP. Claude viết chương 5 `chapters/05-xep-lich-thuc-nghiem.tex` (mô hình + H1–H5 + f chuẩn hóa; tham lam + Hungarian; leo đồi Q1–Q3 + gán lại phòng; M3R, M4; ví dụ 6.5; xếp lại; thực nghiệm 8 bảng số từ `docs/experiments/T2.6/`, đã đối chiếu `summary.md`). Biên dịch Overleaf thành công, không lỗi. Viết báo cáo tuần G-2 phần 5 (T2.4), phần 6 (T2.6). Mục "Bài toán xếp lịch hội nghị" ở chương 2 còn `\chuaviet`.
- 2026-11-05 Viết báo cáo tuần G-2 phần 3 (T2.3) → G-2 đủ 6 phần. Overleaf: viết chương 2 mục "Bài toán xếp lịch hội nghị" (phát biểu, NP-khó, bảng 5 công trình quy hoạch nguyên, lý do chọn heuristic, tô màu đồ thị và khoảng thời gian, Hungarian, leo đồi / khởi động lại / luyện kim, xáo trộn tối thiểu) + 12 tài liệu tham khảo (đã kiểm tra thông tin xuất bản qua tìm kiếm). Biên dịch thành công. Các mục kiến trúc / công nghệ của chương 2 viết khi xong nhóm tương ứng.
- 2026-11-05 Bắt đầu G3. Kiểm tra Codex: chạy được (`main` sạch, dotnet 10.0.401, node 22.21.1). D8 → `spec`. Huy chốt 4 điểm: thiết bị sẵn có tại phòng + ServiceItem + cột dịch vụ của BreakSlot **dời sang G6 (T6.2)** (P1 còn 17 bảng); **BTC sửa được giờ rảnh thay diễn giả**; **`_En` tùy chọn**; **track tùy chọn** (`Session.TrackId` null). Ghi PROJECT.md mục 3, sửa `erd.md`, `erd.puml`, `use-cases.md`.
- 2026-11-05 D8 → `review`: `docs/specs/g3-conference.md` (BR16–BR40, đặc tả UC03–UC08, 2 bảng trạng thái, 34 endpoint dưới `/api/manage/conferences` + `/api/me/speaking`, 18 mã lỗi, 4 quyền, email mời qua outbox) + 12 biểu đồ `g3-*.puml` (ERD, 2 trạng thái, 5 hoạt động, 4 tuần tự; render thử PlantUML 1.2025.4 không lỗi) + mockup `docs/ui/g3-conference.html` (7 màn Shell A + 2 màn Shell B, sáng / tối, vi / en, điện thoại; chạy thử Chromium không lỗi console). Claude chọn: tạo hội nghị bằng khoảng ngày + giờ mặc định; ≥ 1 ngày, ≤ 14 ngày; mọi giờ bội số 15 phút; tối đa 5 track, 5 diễn giả / phiên; BTC khác → 404; đã từ chối thì chỉ BTC mời lại; mọi ngày "Cả ngày" → xóa hết giờ rảnh, cấm mọi ngày "Không tham gia"; cảnh báo phiên khó xếp do BE tính; một múi giờ `Asia/Ho_Chi_Minh`. Chờ Huy duyệt.
- 2026-11-05 D8 sửa theo Huy: trang Diễn giả mỗi dòng một cặp (diễn giả, phiên), thêm cột Lời mời, gộp ô bằng `rowSpan`; giờ rảnh mỗi ngày một dòng; "Mời lại", "Rút lui", "Nhận lời / Từ chối" là nút nhỏ (thao tác gắn trạng thái), Sửa / Xóa / Gỡ giữ dạng link; tag và chip dùng chung bo góc nhỏ, bo góc 3 mức theo token. Đặc tả mục 13 ghi 2 quy tắc này. Mã lỗi: `DayDateTaken` đổi 409 → 422 (bất biến trong aggregate), thêm `TooManyDays`, `DayInPast`, `RegistrationCloseInPast`; BR19 / kiểm `ConferenceNotDraft` để task tạo chuyển trạng thái (G4, G5) làm.
- 2026-11-05 D8 → `done` (Huy duyệt, chuyển sang T3.1). T3.1 → `spec`: viết `plan/tasks/T3.1.md` (nhánh `task/T3.1-conferences`). Claude chọn: `Conference` là aggregate chứa ngày + khung nghỉ (sửa qua aggregate), `Room`, `Track` là aggregate riêng; value object `TimeRange` map bằng complex property EF (2 cột `StartTime`, `EndTime`); `VenueClock` (múi giờ `Venue:TimeZoneId`) đưa `today` / `nowUtc` vào aggregate nên validator không dùng đồng hồ; hội nghị người khác → 404 qua `ConferenceAccess.EnsureOwned`; route `/api/manage/conferences/...` với 4 controller; request record riêng cho body có id trong route; JSON giờ `"HH:mm"`; seed 3 quyền cho `Organizer` trong migration `T3_1_Conferences` (`Speaker.Manage` để T3.2). Chờ Huy duyệt.
- 2026-11-05 Huy commit D8 + đặc tả T3.1 (`285fd20`), duyệt T3.1 → `codex`.
- 2026-11-05 T3.1: Codex viết bản đầu (Domain, 19 use case, 4 controller, 5 bảng, migration `T3_1_Conferences`, test); log: build 0 warning, test Infrastructure 23/23, Api 61/61; lượt cuối Codex `failed` lúc viết báo cáo (code đủ trên đĩa, báo cáo ở `scratch/T3.1-report.md`). Từ đó mọi lượt giao Codex đều `failed` ngay (kể cả lệnh `git rev-parse`) → Huy chọn để Claude tự sửa. Claude sửa: comment constructor EF, comment riêng cho 5 configuration / 8 spec / 10 validator / `GetMyConferencesQueryHandler`; dòng trống chia vùng trong 19 handler và `Conference.Create`; `TimeRules.ConferenceDayEnd` gom 3 quy tắc giờ của ngày (không báo trùng `DayTooShort` khi đã `EndNotAfterStart`); query handler dùng `IReadRepository`; đổi tên `RoomConferenceIdsByOwnerSpec` → `RoomConferenceIdsSpec`. Có thử bỏ Guid v7 để EF sinh Id nhưng hoàn tác: aggregate cần tìm entity con theo Id trước khi lưu → giữ Guid v7 + `ValueGeneratedNever` (comment ghi lý do). Chưa build lại được (môi trường Claude không có .NET, Codex lỗi) → chờ Huy chạy build / test.
- 2026-11-05 T3.1: Huy chạy lại trên máy: build lỗi 2 SA1515 (Claude chèn comment ngay sau dòng code ở `BreakSlotConfiguration`, `ConferenceDayConfiguration`) → Claude thêm dòng trống. Lần 2: build đạt; Application + Scheduling 424/424, Api 61/61; `has-pending-model-changes`: không đổi model. Claude viết mục 9 (nhóm 0 Domain → 1 tạo hội nghị → 2 xem / sửa / xóa → 3 ngày → 4 khung nghỉ → 5 phòng + danh sách của tôi → 6 track; 83 mục), gắn tag `ref/T3.1` (`5866943`, chạy git trong máy ảo vì Codex lỗi) rồi `reset --mixed`. T3.1 → `ui-test`.
- 2026-11-06 T3.1 thử tay: CSDL dev `ConfHub` chưa áp migration `T3_1_Conferences` (token BTC không có quyền → 403) → Codex (đã chạy lại được) chạy `dotnet ef database update`; bổ sung bước này vào mục 7 `T3.1.md`. Claude chạy kịch bản mục 7 + ca lỗi bằng trình duyệt tích hợp (fetch trong trang Scalar): 35/35 bước đúng (201 / 204 / 400 `Validation` / 409 `RoomNameTaken`, `TrackNameTaken` / 422 `BreakOverlap`, `BreakOutsideDay`, `DayDateTaken`, `DayInPast`, `TooManyTracks` / 403 / 401 / 404); `roomCount = 3`, phòng sắp theo sức chứa, track theo thứ tự tạo, hạn đăng ký trả `2026-12-01T16:59:00Z`. Hội nghị thử đã xóa.
- 2026-11-06 Quyết định (Huy): giao diện EN không được trống → `_En` vẫn cho nhập tay, **để trống thì tự dịch bằng LLM** (BR41). Ghi đặc tả G3 (BR17, BR41, mục 2, 11, 15), PROJECT.md mục 3, 5, 9, `erd.md`. Thêm task **T3.5** (phụ thuộc T3.2, vì cần cả tiêu đề / tóm tắt phiên); T3.3 đổi phụ thuộc T3.2 → T3.5. Code T3.1 không đổi (cờ + dịch thêm ở T3.5).
- 2026-11-06 Huy đổi quyết định: không tự dịch (dịch vụ LLM không miễn phí; Claude so sánh OpenAI / Gemini / Claude API: Gemini miễn phí bị siết còn ~5 lượt / phút, Claude API không có embedding) → **bắt buộc nhập tiếng Anh**: tên hội nghị, tên track, tiêu đề phiên bắt buộc cả vi + en; mô tả, tóm tắt tùy chọn nhưng đủ cặp (`TranslationRequired`). T3.5 → `dropped`, T3.3 phụ thuộc lại T3.2. Sửa đặc tả G3 (BR17, bỏ BR41), PROJECT.md mục 3, 9, 12, `erd.md`, mockup. T3.1 sửa code theo (`NameEn` không null, migration sinh lại vì chưa merge).
- 2026-11-06 T3.1 sửa theo BR17 mới (Codex, Claude review diff từng file): `Conference.NameEn`, `Track.NameEn` không null (Domain, command, request, response, configuration `IsRequired`); validator bắt buộc `NameEn`; thêm `Application/Conferences/BilingualRules.cs` (`TranslationOf` → `TranslationRequired`) cho cặp mô tả. CSDL dev lùi về `T1_1_Accounts`, sinh lại migration `20261106094218_T3_1_Conferences` (2 cột `NameEn` NOT NULL). Build 0 warning; test 550/550 (172 Application, 23 Infrastructure, 62 Api, 293 Scheduling); không còn thay đổi model. Cập nhật mục 7, 9 `T3.1.md` (#12 gồm `BilingualRules.cs`), gắn lại tag `ref/T3.1`.
- 2026-11-06 Claude chạy lại mục 7 `T3.1.md` + ca lỗi song ngữ trên API thật (trình duyệt tích hợp): 42/42 bước đúng. Phát hiện 2 quy tắc trả mã mặc định của FluentValidation (FE chưa có câu dịch) → Claude tự sửa: `Capacity` (thêm / sửa phòng) → `CapacityRange`, `EndDate < StartDate` → `EndDateBeforeStart`; quy tắc chỉ "bắt buộc" giữ `NotEmptyValidator` (FE có từ G1). Build 0 warning, test Application + Api pass; gắn lại `ref/T3.1`.
- 2026-11-11 Huy gõ lại T3.1 nhóm 0 (Domain). Claude so với `ref/T3.1`: 3 lỗi logic trong `Conference.cs` (`Create` mất `EnsureFutureDeadline`, `AddDay` dùng `>` thay `>=` → cho ngày thứ 15, `ConvertTime` thay `ConvertTimeToUtc` → lệch 7 giờ khi so hạn đăng ký), `Track.cs` thiếu `MaxPerConference`, `ConferenceDay` constructor `public`, `TimeRange` `set` thay `init`, `IReadOnlyList` làm test vướng CA1826 → Claude sửa theo yêu cầu của Huy. Build 0 warning, Application tests pass. Quyết định: bản gõ lại không bắt buộc comment (ghi CLAUDE.md). T3.1 → `retype`.
- 2026-11-16 Huy xem hết T3.1, gõ lại 18 file. Claude so với `ref/T3.1`: `ManageConferencesController.CreateConference` thiếu `await` trước `sender.Send` (vẫn biên dịch vì `Task.Id` là int → trả `Location` sai, body là `Task`) → sửa; còn lại chỉ khác cách xuống dòng / tên biến. Quyết định (Huy): code CRUD / use case không comment hàm, chỉ giữ comment "vì sao" (ghi CLAUDE.md) → Claude xóa 82 dòng comment ở 51 file T3.1, giữ comment của Huy (sửa lại 2 comment mô tả sai trong `GetMyConferencesQueryHandler`, `RoomConferenceIdsSpec`).
- 2026-11-16 T3.1 → `done`: Huy chạy build + test rồi commit, merge `task/T3.1-conferences` vào `main` (Codex lỗi khởi động 2 lần liên tiếp nên Claude không tự chạy được bước kiểm cuối).
- 2026-11-16 T3.2 → `spec`: viết `plan/tasks/T3.2.md` (nhánh `task/T3.2-sessions`). Claude chọn: `Session` là aggregate chứa lời mời (`SessionSpeaker`), mời / mời lại phát `SpeakerInvited` → email qua outbox; `SpeakerAvailability` mỗi dòng một aggregate, đổi lựa chọn từng ngày ↔ dòng bằng `AvailabilityPlan` (Domain, static); lưu cả bộ bằng `IRepository.ReplaceRangeAsync` mới (xóa + thêm, 1 lần lưu — BR39); 4 endpoint giờ rảnh (BTC + diễn giả) dùng chung `SpeakerAvailabilityService`, chỉ khác bước kiểm quyền; khoảng rảnh ngoài giờ ngày / thiếu ngày → 400 (kiểm ở service theo dữ liệu hội nghị), chồng / mọi ngày không tham gia → 422; `Sessions.TrackId` FK NoAction (SQL Server không cho 2 đường xóa theo); cảnh báo BR30 tính bằng `SessionWarnings` + `ConferenceDay.LongestFreeMinutes`; bổ sung phần T3.1 để lại (`TrackInUse`, BR25, BR26, số đếm danh sách hội nghị, `availabilityCount` của ngày). Chờ Huy duyệt.
- 2026-11-16 Huy duyệt T3.2. Codex không còn dùng được → **Claude tự code** trên nhánh `task/T3.2-sessions` (máy ảo của Claude không có / không tải được .NET → không tự build được; Huy chạy build, sinh migration `T3_2_Sessions`, chạy test rồi gửi lỗi). Đã viết: Domain (`Session`, `SessionSpeaker`, `SessionWarnings`, `SpeakerAvailability`, `AvailabilityPlan`, `ConferenceDay.LongestFreeMinutes`), 16 use case, 3 controller, 3 configuration, consumer email mời, `IRepository.ReplaceRangeAsync`, bổ sung T3.1 (`TrackInUse`, BR25, BR26, số đếm danh sách, `availabilityCount`), test Application / Infrastructure / Api. Cập nhật T3.2.md (tên lớp dùng chung thực tế) và đặc tả G3 mục 10 (response bổ sung). T3.2 → `review`.
- 2026-11-17 T3.2: Huy chạy `scratch\t32-check.cmd` qua 3 vòng; Claude sửa lỗi analyzer (CA1309 sắp tên bằng `string.CompareOrdinal`, CA1716 đổi thư mục controller diễn giả `Me` → `Speaking`, SA1122, SA1512, SA1118) và test outbox (đổi sang consumer rỗng + `Harness.Consumed` như T1.1). Kết quả: build 0 warning; Application 231/231, Infrastructure 28/28, Api 81/81; migration `T3_2_Sessions` đã áp dụng, `has-pending-model-changes` không đổi; xóa hội nghị có phiên gắn track chạy đúng (rủi ro FK NoAction đã kiểm). Viết mục 9 (nhóm 0 Domain → 1 thêm phiên → 2 xem / sửa / xóa → 3 danh sách + cảnh báo → 4 mời + email → 5 mời lại / gỡ → 6 khai giờ rảnh → 7 lời mời của tôi → 8 bảng diễn giả BTC → 9 bổ sung T3.1; 94 mục), gắn tag `ref/T3.2` (`a023629`) rồi `reset --mixed`. T3.2 → `ui-test`.
- 2026-11-17 Claude chạy kịch bản mục 7 của T3.2 trên Scalar (API đang chạy ở máy Huy): mọi bước đúng mong đợi, email mời tới smtp4dev. Huy để test giao diện sau (T3.3 / T3.4).
- 2026-11-18 Quyết định (Huy): (1) BTC gỡ diễn giả đang `Pending` / `Accepted` → gửi email báo gỡ qua outbox (`SpeakerRemoved` → `SendSpeakerRemovedEmailMessage`); gỡ người đã từ chối vẫn được (dọn danh sách, trả chỗ trong giới hạn 5) nhưng không báo. (2) Khai mọi ngày "Cả ngày" vẫn lưu mỗi ngày 1 dòng (trước đây xóa hết → giao diện báo "chưa khai" ngay sau khi khai); "không có dòng nào" chỉ còn nghĩa chưa khai. Sửa đặc tả G3 (BR35, BR37, mục 11), PROJECT.md mục 3, 3 biểu đồ, T3.2.md (mục 2–5, mục 9 nhóm 0, 5, 6: 99 mục). Huy đang gõ `Session.cs` nên Claude không ghi đè file đó: tạo bản tham khảo mới bằng git plumbing (không đụng thư mục làm việc), dời tag `ref/T3.2` → `18ede68` (bản cũ giữ ở `ref/T3.2-v1`), xuất ra `scratch\t32-ref` để Huy build / test bằng `scratch\t32b-check.cmd`. T3.2 → `retype`.
- 2026-11-18 Huy gõ xong nhóm 0–2. Claude kiểm: `FindSpeaker` so nhầm `speaker.Id` (đã sửa trước đó), `ReInviteSpeaker` lệch chỗ gọi → đổi lại `ReinviteSpeaker`, spec mới thêm `sealed`. Đổi tên theo Huy: `Session.Speakers` → `SessionSpeakers`, `FindSpeaker` → `FindSessionSpeaker`, biến giữ `SessionSpeaker` → `sessionSpeaker`, `UsersByIdsSpec` → `SpeakerProfilesByIdsSpec` (cả code của Huy lẫn bản tham khảo, 2 file migration tự sinh sửa chuỗi navigation). Ghi quy ước đặt tên vào CLAUDE.md. Tag `ref/T3.2` → `e25a1f9` (bản trước ở `ref/T3.2-v2`); kiểm bằng `scratch\t32c-check.cmd`.
- 2026-11-18 Kết quả `t32c-check`: thư mục làm việc build 0 cảnh báo; Application 231/231, Infrastructure 29/29; model không đổi; test Api bị ngắt giữa chừng (Ctrl+C) → chạy lại. Bản tham khảo build mới (restore lần đầu) lỗi NU1902 / NU1903: MimeKit 4.18.1 kéo `System.Security.Cryptography.Pkcs` 10.0.0 có 2 lỗ hổng công bố 2026-10-13 (GHSA-846f-f764-76mx, GHSA-2fmv-rv2c-59x7; vá ở 10.0.13) → ghim `System.Security.Cryptography.Pkcs` 10.0.13 trong `ConfHub.Infrastructure.csproj` (bỏ khi MailKit lên bản mới). Tag `ref/T3.2` → `953dc43`; kiểm lại bằng `scratch\t32d-check.cmd`.
- 2026-11-19 Mục 9 T3.2: thêm dòng **Màn hình (mockup)** đầu mỗi nhóm (nút + trạng thái trong `docs/ui/g3-conference.html`); nhóm 6 đưa Domain giờ rảnh (`SpeakerAvailability`, `AvailabilityMode`, `DayAvailabilityChoice`, `AvailabilityPlan`) lên đầu nhóm (#60–62). Ghi 2 quy ước này vào CLAUDE.md (bước 4 quy trình).
- 2026-11-19 Đổi tên theo Huy (quy ước đặt tên): biến / tham số chứa `SpeakerAvailability` không gọi là `rows` / `row` nữa → `availabilities` / `availability` (`oldAvailabilities`, `newAvailabilities`, `dayAvailabilities`, `allAvailabilities`, `speakerAvailabilities`); `AvailabilityPlan.ToRows` → `ToAvailabilities`. Sửa cả code Huy đã gõ lẫn bản tham khảo; tag `ref/T3.2` cập nhật.
- 2026-11-23 T3.2 → `done`: Huy xem hết các nhóm (gõ lại nhóm 0–2 và một phần nhóm 6, còn lại đọc và hỏi). Claude so thư mục làm việc với `ref/T3.2`: chỉ khác cách viết ở 7 file Huy gõ (tên tham số, comment, dòng trống, chuỗi `.Where().Select()`), không thiếu / thừa file. Kiểm cuối `scratch\t32-final-check.cmd`: build 0 cảnh báo, model không đổi so với migration, Application 231/231, Infrastructure 29/29, Api 82/82. Huy commit `9c317d8` + merge `--no-ff` vào `main` (`4886080`); Claude kiểm: `main` sạch, nhánh đã merge. Báo cáo tuần G-3 phần 1 (T3.1), phần 2 (T3.2) ở `scratch/bao-cao-tuan-G3-phan*.md`.
- 2026-11-23 T3.3 → `spec`. Huy chốt **tách T3.3**: T3.3 = Shell A, chặn route (đăng nhập + quyền) + trang 403 (`/forbidden`, Shell B), mục "Trang quản lý", `roleLandingPaths` BTC → `/manage/conferences`, 5 màn (Hội nghị của tôi, Tạo, Tổng quan, Ngày và khung nghỉ, Phòng); task mới **T3.6** = Track, Phiên, mời diễn giả, bảng Diễn giả + sửa thay giờ rảnh; T3.4 phụ thuộc T3.6. Claude chọn trong đặc tả: thêm `dayjs` vào `package.json` (đang chỉ có gián tiếp qua antd); hạn đăng ký gửi kèm `+07:00`, nhận UTC, hiển thị theo giờ nơi tổ chức (hằng `VENUE_UTC_OFFSET_MINUTES` khớp `Venue:TimeZoneId`); mọi mutation invalidate khóa cha `["conferences"]`; số liệu Tổng quan tính từ 3 query có sẵn (chi tiết, phòng, phiên) — không thêm API; form Tổng quan có thêm 2 ô mô tả (mockup thiếu, API sửa có); khung nghỉ chồng kiểm ở FE để báo tên khung bị chồng. Chờ Huy duyệt.
- 2026-11-25 Huy duyệt T3.3 → Claude tự code trên nhánh `task/T3.3-fe-shell-a` (chạy format / lint / typecheck / test / build trong máy ảo: bản sao `fe` + `npm ci` riêng). Xong: chặn route + 403, Shell A, 5 màn (Hội nghị của tôi, Tạo, Tổng quan, Ngày và khung nghỉ, Phòng), thêm `dayjs`. Thử thật trên trình duyệt tích hợp (API + `npm run dev` ở máy Huy) phát hiện và sửa: lịch antd vẫn tiếng Anh (lỗi từ T1.3: `antd/locale/vi_VN` là CommonJS → import `antd/es/locale`); đăng nhập không về được `returnUrl` (`AuthCard` `guestOnly` chuyển `/` trước `useLogin` → chuyển về cùng đích); đăng xuất ở trang quản lý bị đưa sang `/login` (`clearSessionByLogout` + `isSessionEndedByLogout`); nút link màu xanh dương → `colorLink` = màu chính; ô giờ phải bấm OK → `needConfirm={false}`; hộp nhập liệu `maskClosable={false}` + Enter là lưu; tiêu đề ngày bị cắt ở màn hẹp. `useFormErrors` thêm `options` (`fieldNames`, `codeFields`). Backend chưa có mã `ConferenceNotDraft` / `ConferenceFinished` (G3 luôn `Draft`) → FE chỉ ẩn nút xóa. Kết quả: format, lint 0 cảnh báo, typecheck, test 42/42 (8 file), build đạt. Viết mục 9 (5 nhóm theo use case, 66 mục), gắn tag `ref/T3.3`. T3.3 → `ui-test`.
- 2026-11-25 Huy chạy `scratch\t33-check.cmd` trên máy: format, lint, typecheck, build đạt; test 40/42: (1) 1 test chặn route quá 5 giây (máy Windows chạy chậm hơn, cả bộ ~200 giây) → thêm thời gian chờ 30 giây cho các test giao diện G3; (2) ngày tiếng Anh lệch 1 ngày khi test trước đổi múi giờ máy (Windows giữ múi giờ cũ cho `Intl`) → `dateText.ts` định dạng ngày không giờ theo UTC (`toUtcDate`, `timeZone: "UTC"`), test kiểm thêm ở nhiều múi giờ. Gắn lại tag `ref/T3.3`.
- 2026-11-25 Huy chạy lại `scratch\t33-check.cmd`: format, lint, typecheck, build đạt; test 42/42 (8 file, ~255 giây trên máy Windows). Chờ Huy thử giao diện (mục 7) và gõ lại (mục 9).
- 2026-11-26 T3.3 → `done`: Huy xem hết 5 nhóm (đọc + hỏi: `AuthCard` / `<Navigate>` chuyển trang trong effect, cách viết form + rule trả `Promise`, `useFormErrors`, thanh thời gian ngày, state `breakModal`), chỉ sửa comment đầu `useFormErrors.ts`. Claude so thư mục làm việc với `ref/T3.3`: chỉ khác comment đó và nhật ký này; chạy lại format, lint, typecheck, test 42/42 đạt. Dời `.git/index.lock` rỗng do lệnh đọc git của Claude để lại sang `.git/stale-index-lock-t33` (Huy xóa được). Huy commit `e286eef` + merge `--no-ff` vào `main` (`c0a6cdb`); Claude kiểm: `main` sạch, nhánh đã xóa.
- 2026-11-26 T3.6 → `spec`: viết `plan/tasks/T3.6.md` (nhánh `task/T3.6-fe-sessions`). Claude chọn: 2 feature mới `features/sessions` (track, phiên) và `features/speakers` (mời / mời lại / gỡ, bảng diễn giả, giờ rảnh); màu track = biến CSS `--track-1..5` sáng / tối trong `global.css` (PROJECT.md mục 9), theo thứ tự tạo; câu cảnh báo BR30 ghép số ở FE (quy mô / phòng lớn nhất, thời lượng); thêm phiên xong drawer chuyển sang sửa để mời ngay; `AvailabilityEditor` không tự gọi API (T3.4 dùng lại); kiểu `…Summary` của T3.3 thay bằng kiểu đầy đủ; mọi mutation invalidate `["conferences", id]`; không thêm API. Chờ Huy duyệt.
- 2026-11-27 Huy duyệt T3.6 → Claude tự code trên nhánh `task/T3.6-fe-sessions`: `features/sessions` (track + màu `--track-1..5`, bảng phiên + cảnh báo có số, lọc / tìm, ngăn kéo thêm / sửa / xóa phiên), `features/speakers` (mời / mời lại / gỡ trong ngăn kéo, bảng diễn giả gộp dòng theo người, hộp sửa thay giờ rảnh với `AvailabilityEditor` dùng chung cho T3.4); Tổng quan dùng hook mới, bỏ kiểu `…Summary`. Thử thật trên trình duyệt tích hợp (dữ liệu tạo bằng API rồi xóa): phát hiện Enter trong ô chọn giờ gửi cả form khi giờ chưa nhận → nút Lưu của khung giờ rảnh không phải submit, bỏ nút submit ẩn ở hộp ngày / khung nghỉ (T3.3); lỗi "chồng" của khoảng kia không tự hết → `dependencies` sang các khoảng cùng ngày; ngăn kéo phủ hết màn nhỏ; cột ngắn không xuống dòng. Kết quả máy ảo: format, lint 0 cảnh báo, typecheck, test 51/51 (10 file), build đạt. Viết mục 9 (6 nhóm, 46 mục), gắn tag `ref/T3.6`. T3.6 → `ui-test`.
- 2026-11-29 T3.6 → `done`: Huy thử giao diện theo mục 7 và xem hết 6 nhóm mục 9 (hỏi: state `trackModal` / `sessionDrawer` mở / đóng hộp, ngăn kéo mở từ `onRow`, lưu giờ rảnh xong vẽ lại nhờ `setQueryData` + `invalidateQueries`, khác nhau giữa cache của query và mutation), chỉ thêm vài dòng trống trong `SessionsPage.tsx`. Claude so thư mục làm việc với `ref/T3.6`: chỉ khác các dòng trống đó và nhật ký này; chạy lại format, lint, typecheck, test 51/51, build đạt. Huy commit `8d4ff8d` + merge `--no-ff` vào `main` (`0644443`); Claude kiểm: `main` sạch, nhánh đã xóa.
- 2026-11-29 T3.4 → `spec`: viết `plan/tasks/T3.4.md` (nhánh `task/T3.4-fe-speaking`). Claude chọn: feature mới `features/speaking` (cùng tên phía backend); khóa cache `["speaking", …]` tách khỏi của BTC, phản hồi / lưu giờ rảnh xong làm mới thêm `["conferences", id]` (BTC tự mời mình được — BR32); màu track theo `colorIndex` backend trả (`getTrackColorByIndex`); hỏi xác nhận cả khi Từ chối (không tự nhận lại được), không chỉ Rút lui; lưu giờ rảnh không cảnh báo thì về danh sách, có cảnh báo BR40 thì ở lại; bỏ "Ban tổ chức: …" của mockup vì API không trả tên BTC (không thêm API); `AvailabilityEditor` dùng nguyên. Chờ Huy duyệt.
- 2026-11-29 Huy duyệt T3.4 (bỏ tên BTC trên dòng phiên) → Claude tự code trên nhánh `task/T3.4-fe-speaking`: `features/speaking` (lời mời gom theo hội nghị, nhận lời / từ chối / rút lui có hỏi xác nhận, nhắc khai giờ rảnh; màn khai dùng `AvailabilityEditor`), mục "Lời mời trình bày" trong menu tài khoản, `getTrackColorByIndex`. Thử thật trên trình duyệt tích hợp (dữ liệu tạo bằng API rồi xóa): mục 7 bước 1–10, 12 đúng; phát hiện `Segmented` của khung khai giờ rảnh (T3.6) tràn khỏi thẻ trên điện thoại → màn < sm xếp dọc. Kết quả máy ảo: format, lint 0 cảnh báo, typecheck, test 60/60 (11 file), build đạt. Viết mục 9 (3 nhóm, 22 mục), gắn tag `ref/T3.4`. T3.4 → `ui-test`.
- 2026-11-29 Huy chạy `scratch\t34-check.cmd`: format, lint, typecheck, build đạt; test 59/60 — test chặn route của T3.3 hết 1 giây chờ mặc định của `findBy…` khi trang còn đang tải (máy Windows chạy cả bộ ~190 giây) → `test/setup.ts` đặt `asyncUtilTimeout` 5 giây. Máy ảo chạy lại 60/60. Gắn lại tag `ref/T3.4`.
- 2026-11-29 Huy chạy lại `scratch\t34-check.cmd`: format, lint, typecheck, test 60/60, build đạt. T3.4 → `done`: Huy xem mục 9 (hỏi: state `reminder` của `MySpeakingPage`), không sửa code; Claude so thư mục làm việc với `ref/T3.4`: trùng khớp. G3 xong phần code (T3.1–T3.4, T3.6). Huy commit `563408a` + merge `--no-ff` vào `main` (`864df56`); Claude kiểm: `main` sạch, nhánh đã xóa.
- 2026-11-29 Báo cáo G3: báo cáo tuần G-3 phần 3 (T3.3), 4 (T3.6), 5 (T3.4) ở `scratch/bao-cao-tuan-G3-phan*.md`. Overleaf: chương 3 mục "Nhóm chức năng Quản lý hội nghị" (phạm vi + biểu đồ UC mới `g3-uc-hoi-nghi.puml`, BR16–BR40, đặc tả UC03–UC08, 5 biểu đồ hoạt động, 2 trạng thái, 4 tuần tự, ERD, cách lưu thời gian, bảng 34 API, mã lỗi); chương 4 mục "Cài đặt nhóm chức năng Quản lý hội nghị" (khối nghiệp vụ, `TimeRange`, quyền + chủ sở hữu, giờ nơi tổ chức, cảnh báo, outbox email mời, lưu giờ rảnh, giao diện, 16 ảnh chụp, kiểm thử); thêm tài liệu Evans DDD. Overleaf gói miễn phí giới hạn biên dịch 10 giây → mọi biểu đồ (G1 + G3) đổi sang PDF vector (`docs/diagrams/pdf/`, render PlantUML → SVG → PDF, phông Liberation Serif), biên dịch đầy đủ ~6 giây. Ảnh chụp ở `docs/screenshots/g3/` (dữ liệu mẫu: hội nghị "Hội nghị Công nghệ Xanh 2027" tạo bằng API, giữ lại để demo). PDF màn hình gửi thầy: `scratch/ConfHub-G3-giao-dien.pdf`.
- 2026-11-30 D9 → `review`. Huy chốt 4 điểm (ghi PROJECT.md mục 3): chế độ ăn thu ở form đăng ký G4; `Pending` giữ chỗ
  trong số vé; danh sách chờ tự đôn theo thứ tự; xóa phiên đã có người quan tâm được, kèm cảnh báo. Viết
  `docs/specs/g4-registration.md` (BR41–BR61, đặc tả UC09–UC14, 2 bảng trạng thái, 18 endpoint công khai / người tham
  dự / BTC, 12 mã lỗi mới, 2 quyền `Ticket.Manage` / `Registration.Manage`, 2 message email) + 11 biểu đồ `g4-*.puml`
  (UC, ERD, 2 trạng thái, 4 hoạt động, 3 tuần tự; render thử PlantUML 1.2025.4 không lỗi) + mockup
  `docs/ui/g4-registration.html` (5 màn Shell B + 4 màn Shell A, sáng / tối, vi / en, điện thoại; chạy thử Chromium không
  lỗi console). `erd.md` mục 5: tên loại vé song ngữ, `HeldCount`, `TicketCode` null tới khi duyệt, `CheckedInAt` dời G7.
  Claude chọn: mở / gia hạn / đóng ngay / mở lại đăng ký đặt ở UC09 (quyền `Conference.Manage`), hết hạn tính khi đọc
  (chưa có job tới T5.1), phiên quan tâm khóa khi đóng đăng ký, duyệt / từ chối nhiều dòng bỏ qua dòng đã đổi trạng thái.
  Đề xuất tách T4.1 (BE) thành T4.1 (vé, mở đăng ký, xem công khai) + **T4.4** (đăng ký, quan tâm, duyệt, email) — chờ Huy
  duyệt trước khi sửa bảng G4.
- 2026-11-30 Huy xem giao diện D9, đồng ý → D9 `done`, chia task theo đề xuất: T4.1 (vé, mở đăng ký, công khai) + task
  mới **T4.4** (đăng ký, quan tâm, duyệt, email); T4.2, T4.3 phụ thuộc T4.4. T4.1 → `spec`: viết `plan/tasks/T4.1.md`
  (nhánh `task/T4.1-ticket-types`). Claude chọn: `TicketType` ở `Domain/Registrations/` (T4.4 thêm `Registration`
  cùng chỗ), mã lỗi G4 ở `RegistrationErrorCodes`; trạng thái hiệu lực là hàm tĩnh `Conference.EffectiveStatus` dùng
  ở mọi response (riêng lọc SQL `filter=open` lặp lại quy tắc, có comment); một endpoint `registration/open` cho mở /
  gia hạn / mở lại; "Đóng ngay" làm tròn hạn xuống phút; `HeldCount` khai concurrency token ngay ở T4.1; API công khai
  chưa đọc người gọi (phần "của tôi" để T4.4); thêm quy tắc không xóa loại vé cuối khi đã mở (ghi vào BR44). Chờ Huy
  duyệt.
- 2026-11-30 Huy duyệt T4.1 → Claude tự code trên nhánh `task/T4.1-ticket-types` (Codex thử lại vẫn lỗi đăng nhập):
  Domain `TicketType`, `RegistrationErrorCodes`, `Conference` (trạng thái hiệu lực, mở / đóng, `EnsureCanDelete`,
  khóa hạn); 10 use case (4 loại vé, mở, đóng, 4 công khai); 3 controller; `TicketTypeConfiguration` (`HeldCount`
  concurrency token), seed `Ticket.Manage`; sửa 6 file G3 (trạng thái hiệu lực, xóa, `registrationCloseAt` ở danh
  sách); test Application / Infrastructure / Api. `TicketType.Id` do EF sinh như `Room` (sửa đặc tả mục 3). Viết mục 9
  (6 nhóm, 64 mục, mỗi nhóm ghi nút / trạng thái trong `docs/ui/g4-registration.html`). Chờ Huy chạy
  `scratch\t41-check.cmd` (build, migration `T4_1_TicketTypes`, test).
- 2026-11-30 T4.1: lần chạy đầu `t41-check` lỗi 4 analyzer (CA1716 namespace `Controllers.Public` → đổi `Controllers/Browse`;
  IDE1006, SA1122, SA1204 ở 2 file test) → Claude sửa. Chạy lại: build 0 cảnh báo; migration `T4_1_TicketTypes`
  (bảng + seed `Ticket.Manage`); Application 266/266, Infrastructure 31/31, Api 96/96; model không đổi. Gắn tag
  `ref/T4.1` (`40f2400`) rồi `reset --mixed`. Thêm `Claude outputs/confhub-g4.dbml` (bảng G4 + bảng liên quan).
  T4.1 → `ui-test`.
- 2026-12-01 T4.1 → `done`: Huy xem hết 6 nhóm mục 9 (hỏi: `GetPublicConferencesQueryHandler` — đếm phiên / giá thấp
  nhất theo lô bằng `Dictionary` thay vì truy vấn từng hội nghị), không sửa code. Claude so thư mục làm việc với
  `ref/T4.1`: chỉ khác nhật ký này. Dời `.git/index.lock` rỗng do lệnh git của Claude để lại sang
  `.git/stale-index-lock-t41`. Huy commit + merge `--no-ff` vào `main`.
- 2026-12-01 Huy commit `39249f0` + merge `--no-ff` vào `main` (`49f5efd`), đã push `main` và tag `ref/T4.1`; Claude kiểm:
  `main` sạch, nhánh đã xóa. T4.4 → `spec`: viết `plan/tasks/T4.4.md` (nhánh `task/T4.4-registrations`). Claude chọn:
  `SessionInterests` khóa theo **`RegistrationId`** thay `UserId` (cùng dữ liệu vì mỗi người 1 đăng ký / hội nghị,
  nhưng phiên quan tâm thành một phần aggregate `Registration`; G5 nối sang `Registrations` lọc `Approved`);
  FK `SessionInterests.RegistrationId`, `Registrations.TicketTypeId` NoAction (tránh 2 đường xóa); mã vé 20 hex do
  Domain sinh; `Registration.User` navigation chỉ đọc (tìm / hiện họ tên ở danh sách BTC); `ICurrentUser.TryGetUserId`
  cho API công khai có token tùy chọn; đăng ký đặt ở controller riêng (`AllowAnonymous` của `ConferencesController`
  thắng `[Authorize]` ở action); `DbUpdateConcurrencyException` → 409 `ConcurrencyConflict` trong `EfRepository`;
  `WaitlistPromoter` không tự lưu (handler lưu một lần); sửa loại vé đổi 204 → 200 `{ promotedCount }`. Chờ Huy duyệt.
- 2026-12-01 Huy duyệt đặc tả T4.4 → Claude code (Huy chạy `scratch\t44-check.cmd`). Lần 1 lỗi 3 analyzer (IDE0005
  using thừa, SA1512 ×2) → sửa. Lần 2: build 0 cảnh báo; migration `T4_4_Registrations` (2 bảng + seed
  `Registration.Manage`); Application 293/293, Infrastructure 37/37, Api 110/110; model không đổi. Quyết định khi code:
  FK `SessionInterests.RegistrationId` cấu hình `ClientCascade` (CSDL vẫn NO ACTION, EF tự xóa dòng bị bỏ khi sửa quan
  tâm / từ chối — `NoAction` thuần báo lỗi "quan hệ bắt buộc bị cắt"); `TicketTypeInUse` do handler ném (cần đếm bảng
  đăng ký); `RegistrationCounts` đếm theo lô (đăng ký / chờ theo loại vé, quan tâm theo phiên bằng `SelectMany`). Cập
  nhật `erd.md` mục 5, spec G4 mục 2, `g4-erd-dang-ky.puml`, `confhub-g4.dbml` (`SessionInterests.RegistrationId`).
  Mục 9: 9 nhóm, 90 mục, mỗi nhóm ghi màn trong `docs/ui/g4-registration.html`. Gắn tag `ref/T4.4` rồi
  `reset --mixed`. T4.4 → `ui-test`.
- 2026-12-02 T4.4 → `done`: Huy xem hết 9 nhóm mục 9 (hỏi: `SetInterests`, `seatHeld` / `requireApproval` do handler
  tính, `WaitlistPositions`, các handler của tôi / BTC, `TryGetUserId`, sao quan tâm gọi `PUT …/interests` — phần FE ở
  T4.2), không sửa code. Claude so thư mục làm việc với `ref/T4.4`: code giống hệt. Dời `.git/index.lock` rỗng do lệnh
  git của Claude để lại sang `.git/stale-index-lock-t44`. Huy commit + merge `--no-ff` vào `main`.
- 2026-12-03 Claude kiểm `main` sau merge T4.4 (`43062c2`, đã push, tag `ref/T4.4` trên GitHub, nhánh đã xóa). Huy chọn
  làm T4.3 trước T4.2 (BTC tạo vé, mở đăng ký thì phía người tham dự mới có dữ liệu thử). T4.3 → `spec`: viết
  `plan/tasks/T4.3.md` (nhánh `task/T4.3-fe-registrations`). Claude chọn: `features/ticketTypes`,
  `features/registrations` (phía BTC), mở / đóng đăng ký ở `features/conferences`; thẻ "Đăng ký tham dự" đặt trên
  hàng số liệu Tổng quan; bộ lọc màn Đăng ký giữ trên URL; chỉ chọn được dòng `Pending` / `Waitlisted`; Badge sidebar
  dùng chung lần tải tab "Chờ duyệt"; tab Danh sách chờ giữ thứ tự thời điểm đăng ký của backend (lọc loại vé để xem
  đúng hàng chờ) — sửa đặc tả G4 mục 9. Chờ Huy duyệt.
- 2026-12-03 Huy duyệt T4.3 ("làm theo mockup") → Claude tự code trên nhánh `task/T4.3-fe-registrations`:
  `features/ticketTypes` (bảng, hộp thêm / sửa có giá khóa + báo trước số người được xếp chỗ, xóa),
  `features/registrations` (5 ô số liệu, tab + lọc + tìm giữ trên địa chỉ trang, bảng chọn nhiều dòng, Duyệt / Từ
  chối có xác nhận, Badge sidebar dùng chung lần tải), thẻ "Đăng ký tham dự" ở Tổng quan (Nháp / Đang nhận / Đã
  đóng, một hộp chọn hạn cho mở / gia hạn / mở lại), ô hạn khóa khi đã mở (form vẽ lại theo `key` để không gửi hạn
  cũ → `RegistrationCloseLocked`), cột Quan tâm + câu xóa phiên; tách `getFirstDayStart`. Thử bằng trình duyệt
  Playwright trong máy ảo cloud (FE thật + API giả trả dữ liệu mẫu): sửa trùng id ô hạn giữa hộp và form (`name`
  của Form), nhãn Danh sách chờ đổi viền màu chính, câu khóa hạn nêu cả "Mở lại". Kết quả máy ảo: format, lint 0
  cảnh báo, typecheck, test 73/73 (14 file), build đạt. Sửa đặc tả G4 mục 9 (thứ tự tab Danh sách chờ). Viết mục 9
  (5 nhóm, 41 mục), gắn tag `ref/T4.3`. T4.3 → `ui-test`.
- 2026-12-03 Huy chạy `scratch\t43-check.cmd`: format, lint, typecheck, build đạt; test 71/73 — 2 test cũ không sửa ở
  T4.3 quá giờ (i18n quá 5 giây mặc định, phòng quá 30 giây) khi máy Windows chạy 14 file song song (~250 giây) →
  `vite.config.ts` thêm `maxWorkers: "50%"`, `testTimeout: 30_000`. Máy ảo chạy lại 2 file đạt. Gắn lại tag `ref/T4.3`.
- 2026-12-03 Huy chạy lại: vẫn 71/73 — test phòng và test sửa giờ rảnh (diễn giả) quá 30 giây (số ghi riêng ở từng
  test), cả bộ ~290 giây; các test khác cũng 20–28 giây → máy chậm, không phải lỗi code. Bỏ `maxWorkers` (không
  nhanh hơn), bỏ số giờ ghi riêng ở 47 test (`}, 30_000)` / `60_000`), dùng một `testTimeout: 60_000` chung trong
  `vite.config.ts`. Máy ảo: format, lint, typecheck, test 73/73 đạt. Gắn lại tag `ref/T4.3`.
- 2026-12-03 Huy chạy lại (tắt API, dev server): format, lint, typecheck, build đạt; test 73/73 (14 file, 125 giây).
- 2026-12-03 Huy: "chạy thử lỗi hết trên trình duyệt, làm FE liên tục, xem sau". Claude thử T4.3 trên trình duyệt với
  API thật (hội nghị thử "Hội nghị thử T4.3"): vé thêm / sửa / trùng tên, mở / đóng / mở lại đăng ký, tìm, duyệt,
  từ chối (đôn người chờ), email smtp4dev, khóa giá, cột Quan tâm, EN, nền tối → đúng; sửa 1 lỗi giao diện: thẻ đếm
  ngược ở `RegistrationCard` xuống dòng khi cửa sổ hẹp (`Col md={6}` → `lg={6}`).
- 2026-12-03 T4.2 code tiếp trên thư mục còn T4.3 chưa commit (nhánh `task/T4.2-fe-attendee`) → `ui-test`. Thử trên
  trình duyệt với tài khoản mới `t42.user1@confhub.local`: khách xem, nút đăng ký → đăng nhập → quay lại form, đăng ký
  vé hết chỗ → danh sách chờ vị trí 1, sao quan tâm, sửa chế độ ăn / phiên, BTC đóng đăng ký → sao khóa + chỉ xem (đã
  mở lại tới 17:00 08/01/2027), 404, EN, nền tối, màn điện thoại. Sửa khi thử: hết vé chưa ai chờ ghi "Hết vé" (khóa
  `_zero`), tiêu đề thẻ ở Chi tiết đăng ký bỏ số thứ tự, ô tìm phiên vào trong thẻ (màn hẹp che tiêu đề), sao dùng màu
  chính như mockup, `colorPrimaryBg` khai rõ trong theme (antd tự sinh ra xám đục — ảnh hưởng cả mục menu Shell A và
  thanh chọn dòng màn Đăng ký). BTC tự đăng ký hội nghị của mình → backend báo lỗi rõ (để nguyên). Máy ảo: format,
  lint, typecheck, build, test 99/99 (16 file). Tag `ref/T4.2` = T4.3 + T4.2.
- 2026-12-03 Huy chạy `scratch\t42-check.cmd` (gồm cả T4.3): format, lint, typecheck, build đạt; test 99/99 (16 file,
  176 giây).
- 2026-12-03 T4.3, T4.2 → `done`: Huy không gõ lại, commit thẳng bản tham khảo (gấp). Tách 2 commit: `T4.3` = cây
  `ref/T4.3` (gắn lại, thêm sửa `lg={6}` của `RegistrationCard`), `T4.2` = phần còn lại (= `ref/T4.2`); merge
  `--no-ff` lần lượt vào `main`.
- 2026-12-03 Báo cáo G4: báo cáo tuần G-4 phần 1 (thiết kế G4 + T4.1), 2 (T4.4), 3 (T4.3), 4 (T4.2) ở
  `scratch/bao-cao-tuan-G4-phan*.md`. Overleaf: chương 3 mục "Nhóm chức năng Đăng ký tham dự" (UC09–UC14, BR41–BR61,
  4 biểu đồ hoạt động, 2 trạng thái, 3 tuần tự, ERD, bảng 18 API, 12 mã lỗi); chương 4 mục "Cài đặt nhóm chức năng
  Đăng ký tham dự" (2 khối nghiệp vụ, khóa lạc quan `HeldCount`, `WaitlistPromoter`, `TryGetUserId`, mã vé + outbox,
  giao diện, 18 ảnh chụp, kiểm thử). Biểu đồ render lại với phông Liberation Serif cả lúc PlantUML dàn chữ (trước chỉ
  đổi phông ở SVG → chữ đậm bị hở) → `docs/diagrams/pdf|png/g4-*`; ảnh JPG ở `docs/screenshots/g4/` (JPG cho nhanh
  biên dịch). Đổi nhãn trùng G1: `fig:hd-dang-ky-tham-du`, `fig:td-dang-ky-tham-du`. Biên dịch Overleaf thành công
  8,5 giây (giới hạn gói miễn phí 10 giây — nhóm sau cần cân nhắc). Dữ liệu mẫu cho ảnh: hội nghị "Hội nghị Công
  nghệ Xanh 2027" đã mở đăng ký tới 17:00 05/03/2027, 2 loại vé (Vé thường 3 vé, Vé sinh viên 1 vé), 5 đăng ký
  (attendee, supplier đã duyệt; staff bị từ chối; admin được đôn lên chờ duyệt; `t42.user1` danh sách chờ).
- 2026-12-03 D10 → `review`. Huy chốt 4 điểm (ghi PROJECT.md mục 3): công bố cần mọi phiên đã xếp + 0 vi phạm; phiên
  quan tâm mở lại sau khi công bố; email lần đầu cho mọi người đã duyệt + diễn giả, công bố lại chỉ người bị ảnh
  hưởng; kéo thả vào chỗ vi phạm vẫn lưu, tô đỏ, chặn công bố. Viết `docs/specs/g5-scheduling.md` (BR62–BR85, đặc tả
  UC15–UC19, 2 bảng trạng thái, 10 API BTC + 4 API bổ sung, 9 mã lỗi mới, quyền `Schedule.Manage`, sự kiện
  `ScheduleChanged` → email từng người, chạy nền Hangfire) + 13 biểu đồ `g5-*.puml` (UC, ERD, 2 trạng thái, 5 hoạt
  động, 4 tuần tự; render thử PlantUML 1.2025.4 không lỗi) + mockup `docs/ui/g5-scheduling.html` (trang Lịch 14 trạng
  thái: lưới giờ × phòng, kéo thả ô xanh / đỏ, vi phạm, chạy, các bản, công bố, xếp lại; thẻ Lịch ở Tổng quan;
  chương trình công khai theo ngày; lịch của tôi + trùng giờ; lời mời có giờ; sáng / tối, vi / en, khung điện thoại;
  chạy thử Chrome không lỗi console). `erd.md` mục 4: `ScheduleItem` lưu `ConferenceDayId` + `StartTime` thay
  `StartAt`, `UnplacedReason` JSON mã; `ScheduleVersion` thêm `Number`, `Method`, `PublishedAt`. Sửa chú thích G3 mục
  14, G4 BR42 / BR48 / BR55 / BR57 trỏ sang G5. Đề xuất chia task (mục 16): T5.1 BE chạy + xem, **T5.5** BE chỉnh tay +
  công bố + email, T5.4 BE xếp lại + dữ liệu đổi, T5.2 FE Shell A, T5.3 BE + FE lịch của tôi — chờ Huy duyệt trước khi
  sửa bảng G5.
- 2026-12-04 Huy duyệt D10 ("ok làm đi") → D10 `done`. Bảng G5 sửa theo đề xuất: T5.1 BE chạy + xem, **T5.5** (mới) BE
  chỉnh tay + công bố + email, T5.4 BE xếp lại + `Finished` chỉ xem, T5.2 FE Shell A, T5.3 BE + FE lịch của tôi
  (T5.2 đổi phụ thuộc T5.1 → T5.4, T5.3 → T5.2). Khi đặc tả T5.1 sửa spec G5: `Finished` chỉ do job ghi (không tính
  khi đọc — cần ngày cuối); xóa phòng / ngày chuyển vị trí về chưa xếp làm ngay ở T5.1 (khóa ngoại NO ACTION sẽ chặn
  xóa); BR82 dời sang T5.4. Tạo nhánh `task/T5.1-run-schedule` (từ `main`, mang theo tài liệu D10 chưa commit).
- 2026-12-04 T5.1 → `spec` → `review`: viết `plan/tasks/T5.1.md` (không có quyết định nghiệp vụ mới — mọi điểm nghiệp
  vụ đã chốt ở D10) rồi Claude code luôn. Domain `ScheduleVersion` / `ScheduleItem` (Id Guid v7, `ValueGeneratedNever`),
  `Conference.EnsureCanSchedule` + `RefreshStatus`; Application `Schedules/` (chạy, job, chi tiết kiểm lại theo dữ liệu
  hiện tại, danh sách, xóa, job trạng thái; `SchedulingModel` ánh xạ Guid ↔ int; Application tham chiếu
  `ConfHub.Scheduling`); Infrastructure Hangfire (`BackgroundJobs:Enabled`, job không tự thử lại, lỗi → log + `Failed`
  ở scope mới), 2 configuration (`ScheduleVersions.ConferenceId` NoAction, `ScheduleItems.SessionId` Cascade, phòng /
  ngày NoAction), seed `Schedule.Manage`; xóa phòng / ngày chuyển vị trí lịch về chưa xếp; README thêm `/hangfire`;
  test Application (4 lớp) + Api (`ScheduleApiTests`, hàng đợi giả). Chờ Huy chạy `scratch\t51-check.cmd` (thêm gói
  Hangfire, build, migration `T5_1_Schedules`, test).
- 2026-12-05 T5.1: `t51-check` lần 2 lỗi 2 analyzer (CA1711 tên kiểu kết thúc bằng `Queue` → `IScheduleRunQueue` đổi thành
  `IScheduleRunDispatcher`, kéo theo `HangfireScheduleRunDispatcher`, `RecordingScheduleRunDispatcher`; CA1720
  `UnplacedReasons.Single` → `FromCode`). Lần 3: build 0 cảnh báo, migration `T5_1_Schedules`, 2 test chưa theo code
  mới (quyền Organizer thêm `Schedule.Manage`; test job trạng thái tua đồng hồ 31 ngày làm token hết hạn → đọc cột
  `Status` trong CSDL thay vì gọi API). Lần 4: Application 321/321, Infrastructure 37/37, Api 119/119, model không đổi.
- 2026-12-06 T5.1 → `ui-test`: thử thật trên trình duyệt tích hợp (`scratch\run-api.cmd`; Docker chưa bật nên RabbitMQ
  lỗi — không ảnh hưởng G5) với hội nghị "Hội nghị thử T4.3" (thêm 2 phòng thử, đóng đăng ký ngay): còn mở đăng ký →
  422; chạy `{}` → 202 + `Location`, bấm lần hai → 409; job ra `Draft` M4 2/2 phiên, 0 vi phạm (322 ms); M3 cũng ra
  `Draft`; tổng trọng số ≠ 1 → 400 `WeightSum`; xóa phòng đang có phiên → 204, 2 phiên về chưa xếp `RoomRemoved`; xóa
  bản → 204; `/hangfire` 11 job thành công, 0 lỗi, `conference-status` chạy mỗi phút. Để lại 1 bản `Draft` cho T5.2.
  Viết mục 9 (8 nhóm theo use case, 71 mục). Gắn tag `ref/T5.1` rồi `reset --mixed`. T5.5 chờ T5.1 `done` (phụ thuộc).
- 2026-12-07 T5.1 sửa theo góp ý của Huy (giá trị trả về không ai dùng, tên lệch nghĩa): `UnplaceRoom` / `UnplaceDay`,
  `Conference.RefreshStatus`, `RefreshConferenceStatusesCommand` thôi trả số / `bool` (chỉ test dùng); đổi tên
  `draftCount` → `draftOrFailedCount`, `trackList` / `tracks` → `tracks` / `trackResponses` (+ `dayResponses`,
  `roomResponses`, `itemResponses`, `CreateItemResponses`), `SchedulingInput.Interests` → `InterestPairs`,
  `SchedulingModel.Interests` → `InterestEntries` (+ biến dạng thư viện `schedulingDays`…), `objectiveWeights` /
  `objectiveResult`, `childVersions`. Cập nhật mục 3, mục 9 T5.1. `t51-check`: build 0 cảnh báo, Application 321/321,
  Infrastructure 37/37, Api 119/119, model không đổi. `Claude outputs/confhub-db.dbml` cập nhật tới `T5_1_Schedules`.
- 2026-12-08 T5.1 → `done`: Huy xem hết 8 nhóm mục 9 (hỏi: `ScheduleWeights.Default` static, các bước `RunScheduleCommandHandler`
  / `ExecuteScheduleRunCommandHandler` / `GetScheduleVersionQueryHandler`, Hangfire `Enqueue` và worker gọi
  `ScheduleRunJob`, `SchedulingModel` đổi dữ liệu Guid ↔ số, dựng `SchedulingProblem` + Hungarian, FK NoAction khi xóa
  phòng / ngày, job định kỳ `conference-status`, vì sao chạy nền và Hangfire thay vì RabbitMQ), không sửa code. Claude so
  thư mục làm việc với `ref/T5.1`: chỉ khác phần đổi tên ngày 2026-12-07 → gắn lại `ref/T5.1` theo code mới. Huy commit +
  merge `--no-ff` vào `main`.
- 2026-12-08 T5.5 → `spec` → `review`: viết `plan/tasks/T5.5.md` (không có quyết định nghiệp vụ mới — đã chốt ở D10) rồi
  Claude code trên nhánh `task/T5.5-edit-publish`. Domain: `ScheduleVersion` thêm chỉnh tay (`EnsureEditable`,
  `PlaceSession`, `UnplaceSession`, `SetLocked`, `UpdateScore`) + `Publish` / `Supersede` + sự kiện `SchedulePublished`;
  `Conference.MarkScheduled`. Application: gợi ý ô (`ConstraintChecker.CheckPlacement` — một nguồn quy tắc với thuật
  toán), đặt / bỏ xếp / ghim, công bố (kiểm lại BR73; lưu hai lần trong một giao dịch vì unique index "một bản
  Published" — thêm `IRepository.RunInTransactionAsync`), `publishCheck`, `PublishAudienceCalculator` (phiên đổi vị
  trí + người nhận BR75), tách `ScheduleVersionDetailBuilder` khỏi handler GET của T5.1, `SchedulingModel.ToSchedule`.
  Email: `SchedulePublished` → `ScheduleChangedMessage` → `ScheduleChangedEmailConsumer` → mỗi người một
  `SendScheduleEmailMessage` → email song ngữ. Không có migration. `t55-check` lần 1: CA1305 (`StringBuilder.Append($"…")`),
  lần 2: SA1204 ở test → sửa; lần 3: build 0 cảnh báo, Application 331/331, Infrastructure 37/37, Api 125/125.
- 2026-12-09 T5.5 → `ui-test`: thử thật trên trình duyệt tích hợp (Docker bật) với "Hội nghị thử T4.3": 66 ô gợi ý
  (60 hợp lệ); đặt "AI" đè "Tài chính xanh" → lưu, H3 + H2, công bố → 422; ngoài giờ / phòng lạ → 400; đặt lại, ghim,
  công bố → `Published`, hội nghị `Scheduled`, sửa → 422; smtp4dev nhận 3 email "Chương trình đã công bố". Phát hiện H2
  bị báo 3 lần (thư viện báo theo từng mốc 15 phút) → `ScheduleEvaluator` gộp vi phạm trùng (sửa T5.1) + test.
  `t55-check`: Application 332/332, Infrastructure 37/37, Api 125/125. Để lại Bản 1 đã công bố cho T5.3. Viết mục 9
  (6 nhóm theo use case, 49 mục). Gắn tag `ref/T5.5` rồi `reset --mixed`.
- 2026-12-09 T5.5 → `done`: Huy hỏi các bước `PlaceSessionCommandHandler`, `GetPlacementOptionsQueryHandler`,
  `PublishScheduleVersionCommandHandler`, `PublishAudienceCalculator`, luồng email lịch (2 consumer, gửi cả diễn giả),
  `ScheduleEmailContextLoader`; chưa gõ lại (sẽ đọc lại toàn bộ sau khi xong giao diện chính). Claude so với `ref/T5.5`:
  chỉ thêm 1 dòng comment của Huy ở `ScheduleItem.cs` + mục 13 đặc tả G5 (đặt sang ngày khác: ô chọn trong ngăn kéo,
  kéo lên tab ngày) → không cần chạy lại check. Huy commit + merge `--no-ff` vào `main`.
- 2026-12-09 T5.4 → `spec` → `review`: viết `plan/tasks/T5.4.md` (không có quyết định nghiệp vụ mới) rồi Claude code
  trên nhánh `task/T5.4-reschedule`. Xếp lại: `POST …/{v}/reschedule` → bản `Running` chép vị trí + ghim đã chọn từ
  bản gốc (`ScheduleVersion.StartReschedule`) → job gọi `Rescheduler` (T2.5); chi tiết bản thêm `basePlacement`,
  `disruptedCount` (dùng lại `FindChangedSessionIds`). Tách `ScheduleRunStarter` (BR62) dùng chung chạy mới / xếp lại.
  BR82: `Conference.EnsureNotFinished` ở 39 handler sửa (BTC, diễn giả, người tham dự). BR78: `publishedSessionCount`
  cho phòng và ngày. BR76: duyệt / từ chối được khi `Scheduled`. Không có migration.
- 2026-12-10 T5.4 → `ui-test`: `t54-check` lần 1 lỗi SA1512 (dòng tiêu đề phần + dòng trống ở test) → sửa; lần 2:
  build 0 cảnh báo, Application 336/336, Infrastructure 37/37, Api 129/129, model không đổi. Thử thật với "Hội nghị
  thử T4.3": thêm khung nghỉ 09:00–10:00 ngày 20/01 → Bản 1 có H5; xếp lại ghim "AI trong nông nghiệp" → Bản 2
  (`disruptedCount` 1, "Tài chính xanh" 09:00 → 08:00, phiên ghim giữ chỗ); công bố → Bản 1 `Superseded`, smtp4dev
  nhận email "Chương trình có thay đổi". Để lại dữ liệu đó cho T5.2. Viết mục 9 (5 nhóm, 28 mục). Gắn tag
  `ref/T5.4` rồi `reset --mixed`.
- 2026-12-10 T5.4 → `done`: Huy hỏi `StartReschedule`, `EnsureUsableAsBase`; chưa gõ lại (đọc lại toàn bộ sau khi xong
  giao diện chính). Claude so thư mục với `ref/T5.4`: giống hệt. Huy commit + merge `--no-ff` vào `main`.
- 2026-12-10 T5.2 → `spec` → `review`: viết `plan/tasks/T5.2.md` (không có quyết định nghiệp vụ mới) rồi Claude code
  trên nhánh `task/T5.2-schedule-page`. Thêm gói `@dnd-kit/core`. Trang `/manage/conferences/:id/schedule` (quyền
  `Schedule.Manage`): chọn bản, chạy (hỏi lại 2 giây khi đang chạy), lưới giờ × phòng (phiên chồng giờ chia làn),
  cột chưa xếp + lý do, ngăn kéo phiên (đặt / ghim / bỏ xếp), kéo thả (cả sang ngày khác bằng rê lên tab — mọi ngày
  đều vẽ, ẩn ngày khác, vì @dnd-kit hủy lần kéo khi khối nguồn biến mất), thả vào chỗ vi phạm vẫn lưu + Hoàn tác,
  công bố, xếp lại, các bản. Thẻ Lịch ở Tổng quan, chấm đỏ ở mục Lịch khi bản công bố có vi phạm / phiên chưa có giờ,
  cảnh báo số phiên đã công bố khi xóa phòng / ngày. Redis dời sang T5.3 (cache chương trình công khai).
- 2026-12-10 T5.2 → `ui-test`: Claude chạy thử trên trình duyệt tích hợp (hội nghị "Hội nghị thử T4.3"): xếp lại từ
  Bản 2 → Bản 3 rồi xóa, kéo thả trong ngày / sang ngày / vào chỗ vi phạm, ngăn kéo, công bố bị chặn, thẻ Tổng quan,
  chấm đỏ (thêm khung nghỉ tạm rồi xóa), cảnh báo xóa ngày, giao diện điện thoại. `t52-check`: format, lint,
  typecheck, test, build đạt lần đầu. Viết mục 9 (6 nhóm, 43 mục). Gắn tag `ref/T5.2` rồi `reset --mixed`.
- 2026-12-10 T5.2 → `done`: Huy xem trang Lịch; chưa gõ lại (đọc lại toàn bộ từ phần thuật toán sau khi xong T5.3).
  Claude so thư mục với `ref/T5.2`: giống hệt. Huy commit + merge `--no-ff` vào `main`.
- 2026-12-10 T5.3 → `spec` → `review`: viết `plan/tasks/T5.3.md`. Huy chốt cache: Redis, hết hạn 60 giây, công bố xóa
  ngay (không xóa ở từng handler G3) — ghi PROJECT mục 8. Redis vào `docker-compose.yml` (cổng 6379). Claude code:
  `PublicProgramLoader` (cache-aside) dùng chung cho chương trình, lịch của tôi, lời mời; API
  `GET /api/me/registrations/{id}/agenda`; phiên quan tâm sửa được khi `Scheduled` (BR76); FE chương trình theo ngày /
  track, tab Lịch của tôi, giờ phòng ở lời mời. `t53-be-check` lần 1: restore lỗi NU1903 — lỗ hổng mới công bố hôm nay
  ở `Microsoft.Bcl.Cryptography` 10.0.2 (kéo theo từ JwtBearer, không do T5.3) → ghim 10.0.16 trong Infrastructure.
- 2026-12-10 T5.3 → `ui-test`: lần 2 build 0 lỗi; App 336, Api 135 (6 test mới) đạt; Infrastructure lỗi 4 test cũ
  `VenueOptionsTests` thiếu `Cache:Redis` → thêm; FE 1 test cũ quá giờ khi chạy song song BE (tăng chờ lên 20 giây
  cho test "đăng nhập → quay lại") → kiểm lại đạt hết. Claude tạo "Hội nghị thử T5.3" (2 phòng, 2 track, 4 phiên,
  nghỉ trưa; tài khoản mẫu người tham dự quan tâm 3 phiên, trình bày 1 phiên) rồi công bố; chạy thử trên trình duyệt:
  lịch của tôi trước / sau công bố, 1 cặp trùng, bỏ sao sau công bố, theo ngày / theo track, lời mời có giờ, điện
  thoại; lần đọc thứ hai lấy từ Redis (6 ms, 1 truy vấn). Viết mục 9 (5 nhóm, 35 mục). Gắn tag `ref/T5.3`.
- 2026-12-13 T5.3 → `done`: Huy cho commit (đọc lại toàn bộ sau). Claude so thư mục với `ref/T5.3`: giống hệt. Huy
  commit + merge `--no-ff` vào `main`. **G5 xong.**
- 2026-12-13 Báo cáo G5: báo cáo tuần G-5 phần 1 (D10 + T5.1), 2 (T5.5), 3 (T5.4), 4 (T5.2), 5 (T5.3) ở
  `scratch/bao-cao-tuan-G5-phan*.md`. 13 biểu đồ G5 render PDF + PNG (`docs/diagrams/pdf|png/g5-*`). Dữ liệu mẫu
  "Hội nghị Đô thị thông minh 2027" (2 ngày, 3 phòng, 3 track, 10 phiên, 4 diễn giả, 4 người tham dự; Bản 1 chỉnh
  tay → thay thế, Bản 2 xếp lại đang công bố, Bản 3 nháp M3; khung nghỉ "Lễ ký kết hợp tác" tạo vi phạm), giữ lại để
  demo. 22 ảnh chụp ở `docs/screenshots/g5/` + PDF gửi thầy `docs/screenshots/g5/ConfHub-G5-anh-chup-man-hinh.pdf`.
  Overleaf: chương 3 mục "Nhóm chức năng Xếp lịch" (UC15–UC19, quyền, BR62–BR85, 5 hoạt động, 2 trạng thái, 4 tuần
  tự, ERD, API, mã lỗi); chương 4 mục "Cài đặt nhóm chức năng Xếp lịch" (khối bản lịch, Hangfire, kiểm lại dùng chung
  `ConstraintChecker`, công bố lưu 2 lần + email theo người, cache-aside Redis, giao diện, 22 ảnh, kiểm thử).
  Biên dịch thành công, 0 lỗi, 8,6 giây (gần giới hạn 10 giây của gói miễn phí). Ghi chú: Docker tắt thì Redis lỗi
  làm trang chương trình chậm 11–20 giây (mỗi lần Get/Set chờ hết giờ) → gợi ý sau: bỏ qua Redis một lúc sau lỗi.
- 2026-12-18 Nộp môn Dự án Công nghệ: Overleaf project mới "Bao cao Du an Cong nghe ConfHub"
  (https://www.overleaf.com/project/6b25390e5f850f8dff0a0563, clone từ khóa luận rồi sửa): bìa "Báo cáo Dự án Công
  nghệ"; viết Tóm tắt, Lời cảm ơn, Lời cam đoan (nháp, có ghi dùng công cụ AI), Mở đầu, Chương 1, mục 2.1–2.3, bảng
  57 UC (3.1), sơ đồ thành phần TikZ (4.1), Kết luận; đổi "khóa luận" → "đề tài"/"báo cáo". PDF 6,6 MB (< 10 MB).
  Biên dịch lần đầu quá 10 giây → chạy 1 lần với `\PassOptionsToPackage{draft}{graphicx}` rồi bỏ; các lần sau 4,5 giây.
  D6 → `review`: bản nháp slide 16 trang (artifact Slides "ConfHub – Thuyết trình Dự án Công nghệ"). Chưa render được
  `uc-tong-quat.puml` (chạy PlantUML tải về bị chặn) → báo cáo dùng bảng 57 UC thay biểu đồ tổng quát.
- 2026-12-18 Đổi tên đề tài (PROJECT.md mục 1) + áp quy định viết KLTN của bộ môn: bìa 2 project Overleaf; caption hình
  có dấu chấm (`textformat=period`, cả khóa luận); báo cáo môn: viết lại Tóm tắt, thêm mục 1.3 "Tác nhân và chức năng
  chính", giải thích "tối ưu" ở 1.4, viết lại 2.1–2.3 (lý do chọn từng công nghệ so với lựa chọn khác, gộp tiểu mục
  ngắn), "và cs." → "và cộng sự", tài liệu web có link + ngày truy cập. Slide 18 trang: tên đề tài mới, thêm "Đóng góp
  của em" và "Kiểm thử". Còn thiếu so với quy định (chờ Huy quyết): đặc tả UC dạng bảng Actor / System, biểu đồ lớp,
  đặc tả cột từng bảng, đoạn mã tiêu biểu + bảng ca kiểm thử ở chương 4.
- 2026-12-18 Báo cáo môn làm đủ theo hướng dẫn KLTN + rút gọn (Huy: "chọn UC tiêu biểu, màn hình tiêu biểu"):
  chương 3 còn 10 UC tiêu biểu (UC01, 03, 08, 05, 12–13, 14, 15, 16, 17, 19), mỗi UC bảng đặc tả 2 cột Tác nhân /
  Hệ thống + hoạt động + tuần tự; bỏ bảng BR, API, trạng thái; thêm biểu đồ lớp tầng Domain (vẽ bằng gói pgf-umlcd
  trong `chapters/03-lop.tex`, không qua PlantUML) và đặc tả cột 16 bảng (`03-dac-ta-bang.tex`, sinh từ
  ModelSnapshot, script `scratch/dacn/gen_tables.py`). Chương 4 viết lại: cấu trúc thư mục, 3 đoạn mã tiêu biểu
  (đăng ký giữ chỗ, outbox, job Hangfire), 10 hình giao diện, 12 ca kiểm thử, đóng góp. PDF 2,5 MB, 111 trang (12 trang
  đầu đánh số La Mã). Bản khóa luận chưa đổi (chỉ bìa + caption hình).
- 2026-12-22 D11 → `spec`: viết nháp `docs/specs/g6-services.md` (BR86–BR112, UC20–UC28, API, 14 mã lỗi, 3 quyền).
  Huy chốt 4 điểm (ghi PROJECT.md mục 3): đơn tính lại tự động khi công bố lại lịch, suất ăn BTC bấm tay; NCC từ chối
  được cả đơn kèm lý do; giao hàng đánh dấu theo từng dòng; BTC nhập số dự phòng từng dòng. Đề xuất ban đầu
  7 task, Huy thấy nhiều → giữ đúng T6.1–T6.4, mỗi task trọn BE + FE. Huy đồng ý chỉ đặt hàng sau khi công bố lịch;
  thiết bị có sẵn làm cách đơn giản: một con số chung cho cả hội nghị, bỏ bảng `RoomEquipment` (còn 5 bảng mới).
- 2026-12-22 D11 → `review`: tạo nhánh `task/T6.1-accounts` từ `chore/doc-lai-p1`. Huy chốt thiết bị dùng chung mọi phòng.
  Sửa ví dụ sai số ở PROJECT mục 2, `scenario.md` B17 (máy chiếu 3 → 2 thành micro 6 → 4; máy chiếu thuê 1 → 0). Cập nhật
  `erd.md`, `erd.puml`, số bảng ở `use-cases.md` (P2 còn 23, đủ 57 UC là 36). Mockup `docs/ui/g6-services.html`: 9 màn, 25
  trạng thái, sáng / tối, vi / en, điện thoại; chạy thử Chrome không lỗi console. 11 biểu đồ `g6-*.puml` viết xong,
  Claude đối chiếu với đặc tả + cú pháp biểu đồ cũ, **chưa render thử**. `erd.puml` cũ từ G3–G5 → sửa 5 bảng theo
  `ModelSnapshot` (SessionSpeaker, ScheduleVersion, ScheduleItem, TicketType, SessionInterest).
- 2026-12-22 D11 → `done`: Huy cho làm ("giao diện có lỗi thì chỉnh sau cũng được"). T6.1 → `spec` → `review`: viết
  `plan/tasks/T6.1.md` (không có quyết định nghiệp vụ mới) rồi Claude code BE + FE. BE: `User` thêm `Approve`, `Reject`,
  `Lock`, `Unlock`, `CreateByAdministrator`; API `/api/admin/accounts`; 2 email mới; quyền `Account.Manage` cho Admin
  (migration `T6_1_AccountManagement`, Huy sinh bằng script). FE: `features/accounts`, khung `/admin`. Đổi so với đặc tả
  nháp: email cho tài khoản được tạo tách khỏi email đặt lại mật khẩu, link 24 giờ (BR88, mục 12). FE đã kiểm ở máy
  Claude (format, lint, typecheck, test, build đạt); BE **chưa build**, chờ log của Huy.
- 2026-12-22 T6.1 → `ui-test`: Huy chạy `t61-be-check`: build 0 cảnh báo, migration đã áp vào CSDL dev, App 353/353,
  Infrastructure 40/40, Api 141/142. Test lỗi là test cũ của T5.3 (`AgendaBeforePublishListsInterestsWithoutTimes`): đồng hồ
  test đứng yên → các phiên cùng `CreatedAt`, SQL Server xếp theo đuôi Id ngẫu nhiên → sửa test tra theo Id, chờ chạy
  lại. Huy đồng ý email tạo tài khoản riêng (link 24 giờ). Viết mục 9 (4 nhóm, 67 mục), gắn tag `ref/T6.1`.
- 2026-12-23 T6.1: chạy lại nhóm test vừa sửa đạt 13/13. Huy yêu cầu mục 9 xếp BE trước, FE sau (như G1–G5) → sắp lại
  thành 8 nhóm: 1–4 backend, 5–8 giao diện, vẫn 67 mục; ghi quy ước vào `CLAUDE.md` cho T6.2–T6.4.
- 2026-12-23 T6.1: Huy thấy tên `SendAccountReviewedEmail…` khó hiểu → đổi thành `SendAccountReviewResultEmail…` (email kết
  quả duyệt: một lệnh cho cả duyệt và từ chối). Cập nhật đặc tả, mục 9, gắn lại tag `ref/T6.1`; chờ build lại.
- 2026-12-23 T6.1 → `done`: sau khi đổi tên email, build + nhóm test tài khoản đạt 13/13. Huy xem qua FE, cho commit; thư mục
  giống hệt `ref/T6.1`. Merge kèm 5 commit của `chore/doc-lai-p1` (có viết lại `HungarianAlgorithm`) → chạy
  `ConfHub.Scheduling.Tests` trước khi merge.
- 2026-12-23 Huy commit T6.1 (`0f3cc1a`) + merge `--no-ff` vào `main` (`7d684d3`), đã push. Claude kiểm: `main` khớp
  `ref/T6.1`. T6.2 → `spec`: tạo nhánh `task/T6.2-services`, viết `plan/tasks/T6.2.md`. Không có quyết định nghiệp vụ mới;
  đổi tên `BreakServiceChangedMessage` → `BreakServiceIncludedMessage` cho đúng nghĩa. Làm BE trước, đạt rồi mới làm FE.
- 2026-12-23 Huy duyệt T6.2; giữ suất tự chọn **không phụ thu** (giá mặt hàng là tiền BTC trả NCC, không hiện cho người tham
  dự). T6.2 → `review`: Claude code BE — `ServiceItem`, `SessionEquipmentRequest`, `Voucher` (trong `Registration`), suất
  trong khung nghỉ, 2 consumer cấp voucher, 4 controller, quyền `Service.Manage`, tài khoản mẫu `supplier2@confhub.local`.
  **Chưa build**, chờ log.
- 2026-12-23 T6.2: `t62-be-check` lần 1 lỗi CS1503 (`EnsureNotRequestedAsync` nhận sai kiểu repository) → sửa. Claude build
  thử được ở máy ảo (SDK từ apt, DLL từ `bin`): cả solution 0 lỗi, App 373/373, bảng và SQL đúng đặc tả. Chờ Huy chạy lại.
- 2026-12-24 T6.2 → `ui-test`: log của Huy đạt hết (build, migration `T6_2_Services` đã áp vào CSDL dev, App 373/373,
  Infrastructure 43/43, Api 149/149). Claude làm FE: trang Dịch vụ 3 tab, thẻ Suất ăn ở form đăng ký + Đăng ký của tôi,
  ngăn kéo Thiết bị của diễn giả, số voucher ở hộp xóa khung / ngày. FE đạt format, lint, typecheck, test 135/135, build; đã
  xem các màn bằng dữ liệu giả ở máy tính + điện thoại, chưa chạy với API thật. `formatThousands`, `parseThousands` chuyển
  sang `ticketTypes/priceText.ts` để dùng chung. Mục 9: 8 nhóm (1–4 BE, 5–8 FE), 87 mục, tag `ref/T6.2`.
- 2026-12-24 T6.2: Huy thử giao diện, thấy phải vào hẳn tab Yêu cầu thiết bị mới biết có yêu cầu → thêm dòng "Cần xử lý" ở thẻ
  hội nghị (đăng ký + yêu cầu thiết bị chờ duyệt) và số ở mục Dịch vụ của menu; `GET /api/manage/conferences` trả thêm 2 số
  đếm, không đổi CSDL. Chuông thông báo vẫn để G9. Claude kiểm ở máy ảo: build 0 lỗi, App 373/373, FE 136/136; test Api chờ
  Huy chạy `scratch\t62-recheck.cmd`. Mục 9 còn 8 nhóm, thành 90 mục; gắn lại tag `ref/T6.2`.
- 2026-12-24 T6.2: `t62-recheck` đạt (build 0 cảnh báo, Api 41/41 nhóm hội nghị + dịch vụ). Huy thấy `QtyPerActiveRoom` viết tắt →
  đổi thành `QuantityPerActiveRoom` ở mọi nơi (Domain, API, FE, mã lỗi `QuantityPerRoomRange`, ERD, đặc tả). T6.2 chưa commit
  nên sửa thẳng migration `T6_2_Services`; CSDL dev đổi tên cột bằng `scratch\t62-rename-column.ps1`, giữ dữ liệu. Ghi quy ước
  "không viết tắt từ" vào `CLAUDE.md`. Gắn lại tag `ref/T6.2`.
- 2026-12-24 T6.2: `t62-rename` đạt (build, đổi tên cột, model khớp migration, Api 7/7, Infrastructure 3/3 nhóm dịch vụ). Huy yêu cầu
  một file DBML cập nhật theo task → chuyển `Claude outputs/confhub-db.dbml` (dừng ở T5.1) sang `docs/design/confhub-db.dbml`,
  bổ sung T6.2: 22 bảng (19 nghiệp vụ + 3 outbox), 34 khóa ngoại, khớp `ModelSnapshot`. Ghi quy ước vào `CLAUDE.md`.
- 2026-12-24 T6.2: Huy thấy chữ "Active" thừa → `QuantityPerActiveRoom` thành `QuantityPerRoom` (tên chỉ nói mỗi phòng cần mấy
  cái; đếm phòng đang có phiên cùng lúc là việc của phép tính nhu cầu T6.3, ghi comment ở `ServiceItem`). Chờ Huy chạy lại
  `scratch\t62-rename.cmd`. Gắn lại tag `ref/T6.2`.
- 2026-12-28 T6.2: `t62-rename` lần 2 đạt (`QuantityPerRoom`). Huy thấy `BreakSlot.IsOptional` dễ hiểu nhầm là khung nghỉ tự chọn →
  `IsServiceOptional` (API trang quản lý: `isServiceOptional`); `isOptional` của suất ăn (`meals`) và của yêu cầu gắn suất giữ
  nguyên vì đã rõ nghĩa. Rà tên cột của cả 22 bảng, đề xuất đổi thêm ở `ScheduleVersions`, `ScheduleItems`, chờ Huy chốt.
  Gắn lại tag `ref/T6.2`; chờ chạy lại `scratch\t62-rename.cmd`.
- 2026-12-28 Huy chốt đổi thêm 2 nhóm cột cũ cho trùng tên với code: `ScheduleVersions.W1/W2/W3` → `ConflictWeight`, `LoadWeight`,
  `WasteWeight`; `Registrations.AllergyFlags` → `Allergies` (migration `T6_2_RenameColumns`). Giữ `LoadStdDev`,
  `ScheduleItems.VersionId`, `DurationMs`. Đã sửa ERD, DBML, đặc tả G4–G6. Chờ Huy chạy `scratch\t62-rename.cmd`.
- 2026-12-28 T6.2: `t62-rename` đạt trọn bộ (migration `T6_2_RenameColumns` chỉ có `RenameColumn`, model khớp, Infrastructure 43/43,
  Api 149/149). Huy yêu cầu dùng một tên cho cả luồng → `isOptional` còn lại ở request, command, tham số, `MealResponse` và FE
  đổi hết thành `isServiceOptional`; không đụng CSDL. Gắn lại tag `ref/T6.2`.
- 2026-12-28 Mục 9 T6.2: mỗi nhóm thêm phần **Trên web** (tài khoản → chỗ bấm → địa chỉ → thao tác gọi lệnh nào) bên cạnh
  mockup; ghi quy ước vào `CLAUDE.md` cho các task sau.
- 2026-12-29 Mockup `docs/ui/g6-services.html` vẽ đủ các màn của T6.2: form đăng ký (loại vé, suất ăn, phiên quan tâm), Đăng ký
  của tôi, Lời mời trình bày như bản đang chạy; thêm màn Hội nghị của tôi (dòng "Cần xử lý") và Ngày và khung nghỉ (hộp xóa nêu
  số voucher). 11 màn, 29 trạng thái. Mục 9 T6.2 ghi thêm trường nào của form vào trường nào của request.
- 2026-12-30 T6.2 → `done`: Huy xem hết BE, tạm bỏ qua FE, cho commit. Claude kiểm: BE chỉ khác `ref/T6.2` ở comment Huy thêm
  (3 file); DBML khớp model; build 0 cảnh báo, Application 373/373, FE 136/136, lint + typecheck đạt. Thêm `start-dev.cmd` ở gốc
  repo (bật Docker, API, giao diện bằng một lần bấm) + hướng dẫn trong `README.md`.
