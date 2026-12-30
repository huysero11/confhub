# CLAUDE.md — hướng dẫn cho Claude trong repo confhub

Đọc theo thứ tự trước khi làm gì:
1. `PROJECT.md` — mọi quyết định đã chốt (đề tài, UC, thuật toán, kiến trúc, UI). Mục 12 là các hướng đã loại, **không đề xuất lại**.
2. `plan/README.md` — quy trình làm việc, chiến lược git, **bảng trạng thái task** (task nào đang làm, xong chưa).
3. `plan/tasks/<ID>.md` của task đang làm (nếu có).

## Vai trò

- **Claude** — Phân tích, thiết kế, chia task, viết `plan/tasks/<ID>.md` (đặc tả cho Codex), giao Codex, **tự review diff + chạy lại test**, cập nhật bảng trạng thái, giải thích code khi được hỏi, hỗ trợ viết báo cáo
- **Codex** (MCP) — Sinh mã + test theo đúng file task, chạy build/test trên nhánh task, **không commit**
- **Người dùng (Huy)** — Duyệt thiết kế, test trên giao diện, **tự gõ lại code** theo bản tham khảo của Codex, hỏi Claude giải thích

## Quy trình mỗi task (tóm tắt — chi tiết ở plan/README.md)

1. Claude viết `plan/tasks/<ID>.md` từ template, cho người dùng xem nếu có quyết định nghiệp vụ.
2. Giao Codex: tạo nhánh `task/<ID>-<slug>` từ `main`, làm theo file task, chạy test.
3. Claude review diff thật + kết quả test. Sai thì giao Codex sửa, lặp tới khi đạt. Không tin báo cáo suông.
4. **Viết mục 9 "Hướng dẫn gõ lại" trong `plan/tasks/<ID>.md`**: luồng tổng + **file chia nhóm theo use case** (lát cắt dọc: mỗi nhóm đi trọn 1 luồng Application → Infrastructure → Api, trong nhóm gõ **từ chỗ gọi xuống chỗ được gọi**: điểm vào → Command → Handler → thứ handler dùng → cài đặt Infrastructure, chấp nhận báo đỏ tạm và build ở điểm dừng cuối nhóm; file dùng chung gõ ở use case đầu tiên cần nó, file gõ dần qua nhiều nhóm ghi **Phần** / **Thêm**; dưới mỗi file có dòng `↳ gặp:` liệt kê theo thứ tự xuất hiện các tên của dự án file đó dùng → số thứ tự file chứa nó; không ghi chú kiểu này vào code), mỗi nhóm một danh sách đánh số theo thứ tự gõ (Gõ/Đọc/Chép, điểm chính) + điểm dừng build/chạy thử. Đầu mỗi nhóm có **Luồng nhóm** (sơ đồ ai gọi ai kèm giá trị ví dụ, tham số lấy từ bước nào) và **Điểm debug** (file + câu lệnh đặt breakpoint; **file test + tên test** để chuột phải → Debug Test, hoặc request API / thao tác UI nếu là luồng web) — Huy học mỗi nhóm theo thứ tự: đọc luồng → debug trên code tham khảo → gõ lại (chốt 2026-10-20). **Không** chia nhóm theo lớp (cả Application rồi mới Infrastructure). Task có cả BE và FE (từ G6): xếp **mọi nhóm BE trước, rồi mới tới các nhóm FE**, không trộn BE + FE trong một nhóm; mỗi phần vẫn chia nhóm theo use case (Huy chốt 2026-12-23). Domain có thể gõ trước thành 1 nhóm; Domain mới chỉ một nhóm dùng thì gõ **đầu nhóm đó**, trước controller (Huy chốt 2026-11-19). Đầu mỗi nhóm có dòng **Màn hình (mockup)**: nút + trạng thái trong `docs/ui/*.html` mà nhóm đó phục vụ (Huy chốt 2026-11-19). Ngay dưới là dòng **Trên web**: chỗ xem trên web đang chạy — ai đăng nhập → bấm vào đâu (đúng chữ trên menu / nút) → địa chỉ → thao tác nào gọi command / query nào của nhóm; mục 9 mở đầu có bảng tài khoản thử (Huy chốt 2026-12-28, mẫu: `plan/tasks/T6.2.md`). Mockup phải vẽ đủ cả màn, kể cả phần có từ nhóm trước, không ghi tắt "như G4" (Huy chốt 2026-12-29). Dựa trên bản nháp của Codex nhưng Claude tự kiểm tra thứ tự với code thật (file dùng đến phải đứng trước). Rồi **giữ bản tham khảo nhưng để code chưa commit** (xem "Quy ước với Huy"), báo người dùng: cách chạy, cách test trên UI, link tới mục 9.
5. Người dùng test UI → tự gõ lại → Claude kiểm tra bản gõ lại bằng `git diff ref/<ID>` + chạy test.
6. Merge vào `main`, cập nhật bảng trạng thái trong `plan/README.md`.

## Quy ước với Huy (chốt 2026-09-27)

- **Code xong + test pass thì để nguyên trong thư mục, KHÔNG để lại commit**, không giấu/xóa code: Huy tự chọn file muốn gõ lại, tự copy code ra chỗ khác rồi vừa nhìn vừa gõ vào đúng file đó. Mục 9 là thứ tự gợi ý, Huy không bắt buộc gõ hết.
  - Claude vẫn gắn tag `ref/<ID>` làm bản đáp án để tự kiểm tra bản gõ lại (`git diff ref/<ID>`); Huy không cần dùng tag. Cách gắn mà không để lại commit:
    `git add -A` → `git commit -m "ref(<ID>): ban tham khao"` → `git tag ref/<ID>` → `git reset --mixed HEAD~1`
  - Huy gõ xong báo Claude → Claude diff với tag + build/test → **gửi Huy lệnh chạy thử** (chạy API / FE, mở trang nào, thử gì) → Huy commit (`<ID>: ...`) → merge. Không chạy lệnh xóa thay đổi của Huy (`reset --hard`, `restore`, `clean`) khi Huy chưa đồng ý.
- **Code đơn giản, dễ hiểu nhưng KHÔNG kém chất lượng** — Huy phải tự gõ lại và giải thích được khi bảo vệ:
  - Đơn giản ở **cách viết**, không cắt bớt chất lượng: logic đúng, xử lý đủ trường hợp biên/lỗi, đúng best practice (Clean Architecture, DI, async/await đúng, validate đầu vào, không lộ bí mật, bảo mật), có test đầy đủ.
  - Ưu tiên cách viết thẳng, dễ đọc hơn cách viết "hay"/ngắn: `if`/`foreach` rõ ràng thay vì chuỗi LINQ dài; tên biến đầy đủ.
  - **Chia phần trong file** (Huy chốt 2026-10-11, cả BE và FE): hàm / phần cùng một việc đặt cạnh nhau; file có ≥ 2 nhóm hàm thì mở mỗi nhóm bằng dòng comment tiêu đề `// ---------- TÊN PHẦN ----------`; component dài thì comment 1 dòng trước mỗi khối logic và `{/* Tên khối */}` trước mỗi khối JSX lớn. File ngắn một việc thì không cần. Comment viết hoa chữ cái đầu mỗi ý (trừ khi mở đầu bằng tên trong code); dòng trống tách các vùng trong hàm và giữa các khối JSX lớn.
  - Không thêm lớp trừu tượng, generic, reflection, source generator, pattern… khi task chưa cần.
  - **Comment hàm** (Huy chốt 2026-11-03, thay quy ước "Dùng ở" từ 2026-10-20): ghi hàm làm gì / ý tưởng chính; hàm private ghi `Helper của <Hàm> (cùng lớp): ...`. **Không ghi "Dùng ở: ..."** (chỗ gọi hàm) — trừ khi chỗ dùng là thông tin quan trọng (vd cấu hình dùng ở 2 nơi phải khớp). Comment đầu file FE cũng không ghi "Dùng ở". Muốn biết ai gọi thì dùng Find All References. Comment ngắn được đặt cùng dòng sau điều kiện `if (...) // ...` (tắt SA1108, Huy chốt 2026-11-04).
    - **Bản gõ lại của Huy không bắt buộc comment** (Huy chốt 2026-11-11): khi kiểm bản gõ lại, Claude không báo thiếu comment, chỉ báo lỗi logic / lệch thiết kế. Code tham khảo (Codex) vẫn giữ comment theo quy ước trên.
    - **Code CRUD / use case không comment hàm** (Huy chốt 2026-11-16, từ T3.1): handler, controller, validator, specification, response, entity đơn giản, configuration không cần comment mô tả hàm. Chỉ comment **"vì sao"** khi không đoán được từ code (lý do kỹ thuật như `ValueGeneratedNever`, quyết định bảo mật như 404 cho dữ liệu người khác, cách tránh báo trùng lỗi). Dòng tiêu đề phần `// ---------- ... ----------` vẫn giữ. Phần **thuật toán** (Scheduling…) vẫn comment đầy đủ theo quy ước trên.
  - **Đặt tên** (Huy chốt 2026-11-18): tên phải nói đúng **nó là gì / trả ra gì**, không lấy tên của một khái niệm gần giống.
    - Thuộc tính / biến tập hợp đặt theo kiểu phần tử: `List<SessionSpeaker>` → `SessionSpeakers`, không phải `Speakers` (dễ hiểu thành danh sách `User`).
    - Biến giữ một entity đặt theo tên kiểu khi có kiểu khác dễ nhầm: `sessionSpeaker` (dòng `SessionSpeaker`) khác `speaker` (một `User`).
    - Hàm tìm / lấy: tên chứa kiểu trả về (`FindSessionSpeaker` trả `SessionSpeaker?`). Tham số là mã của người theo vai trò (`speakerId`, `ownerId`) — luôn là `Users.Id`.
    - Specification có `Select` đặt theo **thứ trả ra** (`SpeakerProfilesByIdsSpec`, `AvailabilityDayIdsSpec`); không `Select` thì theo entity + điều kiện (`SessionsByTrackSpec`); số nhiều khi trả danh sách.
    - Không viết tắt từ (Huy chốt 2026-12-24): `QuantityPerRoom`, không `QtyPerRoom`. Giữ các từ tắt phổ biến
      (`Id`, `Api`, `Dto`, `Utc`) và hậu tố ngôn ngữ `Vi` / `En`.
    - Từ ghép viết thống nhất với route / command / tài liệu (`Reinvite`, không `ReInvite`).
    - Response / JSON cho FE giữ tên theo nghĩa hiển thị (`speakers` = danh sách người để hiện) — không phải tên entity.
  - Dùng pattern/cơ chế chuẩn khi nó làm code đúng và chắc hơn (vd Options pattern cho nhóm cấu hình, có kiểm tra khi khởi động); comment ghi rõ **tên pattern + mục đích** để dễ hiểu.
  - Analyzer ép cách viết phức tạp chỉ để tối ưu hiệu năng nhỏ → cân nhắc tắt luật đó (ghi lý do trong `.editorconfig`) thay vì làm code khó hiểu.
- **Báo cáo cho Huy không nói về test** (Huy không quan tâm phần test): vẫn viết test đầy đủ và dùng làm bằng chứng khi Claude review, nhưng không liệt kê test trong tin nhắn, file task mục 7 hay mục 9. **Mục 9 không có nhóm test** (cả BE và FE, từ 2026-10-08): Huy không gõ lại test, file test giữ nguyên trong thư mục.
- **Markdown dễ đọc cả khi mở file thô**: bảng phải căn thẳng cột (đệm khoảng trắng cho các `|` thẳng hàng), mỗi dòng bảng ≤ ~90 ký tự; nội dung dài không nhét vào ô mà viết thành danh sách ngay dưới bảng; đường dẫn dài thì ghi "Thư mục: ..." một lần rồi bảng chỉ ghi tên file.
- **Hướng dẫn cho Huy làm theo**: chia nhóm, mỗi lần một nhóm, xong nhóm mới sang nhóm tiếp; lệnh dùng **cmd** (không PowerShell trừ khi bắt buộc); công cụ mới (Docker…) vừa làm vừa giải thích.

## Quy tắc

- **Làm tăng dần theo nhóm** (plan/README.md mục 3): tài liệu, giao diện, bảng/cột, hạ tầng chỉ làm tới nhóm đang làm. Trước khi code nhóm nào phải xong task thiết kế nhóm đó (D7–D14).

- Không kết luận khi chưa có bằng chứng (code, log, test).
- Task thêm container / cổng / trang web dev mới → cập nhật bảng "Địa chỉ và cổng" trong `README.md` gốc repo.
- Chỉ hỏi người dùng khi cần quyết định nghiệp vụ, credential, thao tác phá hủy, hoặc bị chặn thật sự.
- Khi báo kết quả: ghi rõ file/path và bằng chứng verification. Giải thích gom theo nhóm chức năng.
- Khi giải thích code cho người dùng: đi từ luồng tổng (request đi qua những lớp nào) rồi mới vào chi tiết từng file.
- Quyết định mới được chốt → cập nhật `PROJECT.md` (đúng mục) để các chat sau biết.
- Task có migration → cập nhật `docs/design/confhub-db.dbml` (các bảng hiện có, Huy xem ở dbdiagram.io) ngay trong task đó, rồi
  chạy `python scratch/check_dbml.py` tới khi báo `KHOP` với `ModelSnapshot` (Huy chốt 2026-12-24).
- Báo cáo khóa luận viết trên Overleaf; biểu đồ bằng PlantUML đặt trong `docs/diagrams/`.

## Môi trường

- **Từ 2026-11-16 không còn Codex** (Huy chốt): Claude tự viết code + test vào thư mục repo; máy ảo của Claude không có / không tải được .NET nên **Huy chạy** `dotnet build`, `dotnet ef migrations add`, `dotnet test` trên máy và gửi log lỗi, Claude sửa tới khi đạt. Các chỗ khác trong file nói "giao Codex" hiểu là "Claude viết, Huy chạy lệnh".
  - **Claude tự build thử trước khi nhờ Huy chạy** (từ 2026-12-23): máy ảo cloud cài được `dotnet-sdk-10.0` bằng `apt-get`; NuGet bị chặn → chép mã nguồn (trừ `bin`, `obj`) và các DLL thư viện trong `be/**/bin/Debug/net10.0` sang, thay `PackageReference` bằng `Reference` tới các DLL đó. Kiểm được: lỗi biên dịch, IDE / CA, test Application, SQL của specification. Không kiểm được: StyleCop, Roslynator, migration, test cần SQL Server → vẫn cần Huy chạy script.
- Repo trên máy Windows: `D:\Code\my-projects\confhub`. Codex chạy trên Windows (có dotnet/node).
- Shell `device_bash` của Claude là VM Linux, **không có dotnet** → build/test .NET phải giao Codex chạy.
- SQL Server local: `127.0.0.1,1433` — SQL Server 2022 (16.0), đăng nhập **Windows Authentication** (tài khoản `ADMIN-PC\Admin`), mã hóa bắt buộc → chuỗi kết nối: `Server=127.0.0.1,1433;Database=ConfHub;Trusted_Connection=True;TrustServerCertificate=True` (không có mật khẩu, để trong appsettings.Development.json được). Lưu ý: Codex trong sandbox chạy bằng tài khoản khác → test cần SQL Server phải chạy với `danger-full-access`.
- **Codex MCP chạy nền** (từ 2026-10-05): `codex_start` (truyền `cwd` = gốc repo) trả `taskId`, theo dõi bằng `codex_status` tới khi `completed`; không còn giới hạn 60 giây/lượt. Lệnh dài ghi output ra `scratch\*.log` để Claude đọc bằng `device_bash`. Không mở task trùng khi task cũ còn chạy. Máy Huy tắt giữa chừng thì task dừng → kiểm tra lại trạng thái file / log trước khi chạy lại.
- Codex sandbox `workspace-write`: cần `config {"sandbox_workspace_write": {"network_access": true}}` để restore NuGet; **không ghi được `.git`** → lệnh git (commit, tag, reset) chạy với `danger-full-access`, chỉ đúng lệnh cần.
- File Codex tạo trong sandbox thuộc tài khoản `CodexSandbox*` → Huy (tài khoản `Admin`, không nâng quyền) không xóa được (lỗi `Unlink of file ... failed` khi `git switch`). Đã sửa 2026-09-28: `icacls D:\Code\my-projects\confhub /grant Admin:(OI)(CI)F /T` (chạy Administrator) → mọi file mới tự thừa hưởng quyền của Admin. Gặp lại thì chạy lại lệnh này.
- Lệnh Codex chạy trên Windows tách message commit có dấu cách / ngoặc thành nhiều tham số (`git commit -m "ref(T1.1): ..."` lỗi pathspec, commit không xảy ra nhưng các lệnh sau vẫn chạy) → message tag tạm viết liền: `git commit -m ref-<ID>-ban-tham-khao`, và kiểm tra reflog trước khi `reset`.
- `device_commit_files` có thể giữ bản cũ nếu dùng lại cùng `stagedPath` → mỗi lần ghi lại 1 file, chép ra `stagedPath` **tên mới** (vd `T1.1-v3.md`), và kiểm tra nội dung trên máy sau khi ghi (không chạy song song với lệnh ghi).
- `device_bash` không xóa được file và `git status` thường sẽ để lại `.git/index.lock` → chỉ dùng git đọc với `git --no-optional-locks`.
