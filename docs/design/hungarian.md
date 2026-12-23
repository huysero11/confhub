# Gán phòng bằng Hungarian — giải thích bằng ví dụ 3×3

> Tài liệu để Huy học và bảo vệ. Cài đặt: `be/src/ConfHub.Scheduling/Rooms/
> HungarianAlgorithm.cs`, test: `HungarianAlgorithmTests`. Bối cảnh dùng nó:
> `scheduling-algorithm.md` giai đoạn 3 và `GroupRoomAssigner`.
> Cách giải thích ở đây là "so sánh các chuỗi dời chỗ" (dễ hình dung hơn thế vị u/v);
> tổng chi phí tối ưu giống hệt cách cài bằng thế vị.

## 1. Bài toán

Có n phiên cùng một khung giờ (n hàng) và m phòng (m cột), n ≤ m. Mỗi phiên phải có
đúng một phòng, mỗi phòng nhiều nhất một phiên. Ô `cost[i][j]` là chi phí khi đặt
phiên i vào phòng j. Cần chọn cách gán để **tổng chi phí nhỏ nhất**.

Trong `GroupRoomAssigner`: chi phí = (sức chứa − quy mô) × 1000, cộng 1 nếu phiên phải
đổi phòng; ô không dùng được (phòng quá nhỏ…) có chi phí `Infeasible`.

## 2. Ví dụ 3 hàng × 3 cột

```
          P1   P2   P3
Phiên A    3    8    0
Phiên B    6    7    5
Phiên C    6    9    1
```

**Tham lam theo hàng không đủ.** A chọn ô nhỏ nhất P3 (0). B muốn P3 (5) nhưng đã bị
chiếm, đành lấy P1 (6). C muốn P3 (1) cũng bị chiếm, P1 (6) cũng bị chiếm, đành lấy
P2 (9). Tổng 0 + 6 + 9 = **15**. Cách tốt nhất là A→P1 (3), B→P2 (7), C→P3 (1), tổng
**11** (đã so với cả 6 hoán vị). Tham lam sai vì mỗi hàng chỉ nhìn ô của mình, không
nhìn việc "nhường" cho người khác.

## 3. Ý tưởng: thêm từng hàng, mỗi lần tìm chuỗi dời chỗ rẻ nhất

Giữ một phương án tối ưu cho các hàng đã xếp. Thêm hàng mới x:

- x chọn một cột j1. Nếu j1 trống thì xong.
- Nếu j1 đang có chủ y1, y1 phải dời sang cột j2. Nếu j2 trống thì xong.
- Nếu j2 có chủ y2, y2 dời sang j3… cứ thế đến khi gặp cột trống.

Đây là một **chuỗi dời chỗ**. Tổng chi phí tăng thêm của chuỗi:

```
cost[x][j1]
  + (cost[y1][j2] - cost[y1][j1])      y1 rời j1 sang j2
  + (cost[y2][j3] - cost[y2][j2])      y2 rời j2 sang j3
  + ...
```

Số hạng đầu là x vào j1. Mỗi số hạng sau là "người bị đuổi đổi cột thì tổng đổi bao
nhiêu" (bỏ chi phí cột cũ, cộng chi phí cột mới). Chọn chuỗi có tổng nhỏ nhất, kết thúc
ở một cột trống.

Có quá nhiều chuỗi để liệt kê (như hoán vị), nên ta chỉ giữ **một chuỗi rẻ nhất cho
mỗi cột** (mục 4). Làm vậy đúng vì phần đi tiếp từ cột j chỉ phụ thuộc chủ hiện tại của
j, không phụ thuộc cách đã đến j.

## 4. Các mảng dùng trong thuật toán

| Mảng          | Ý nghĩa                                                         |
|---------------|-----------------------------------------------------------------|
| `owner[j]`    | Hàng đang giữ cột j; -1 nếu cột trống.                          |
| `assigned[i]` | Cột mà hàng i đang giữ (kết quả trả về).                        |
| `extra[j]`    | Tổng tăng thêm của chuỗi rẻ nhất mà **đầu chuỗi đang ở cột j**. |
| `previous[j]` | Cột đứng trước j trong chuỗi đó; -1 nghĩa là x vào thẳng j.     |

`extra[j]` của cột có chủ chưa tính việc dời chủ đó đi. Phần đó được cộng khi nối dài
(mục 5, bước 2).

**Ý nghĩa của `extra` khi cột là cột trống:** nó bằng *tổng chi phí của phương án mới
trừ tổng chi phí hiện tại*. Dùng để tự kiểm tra (xem mục 6, hàng C).

## 5. Ba bước cho mỗi hàng mới x

1. **Khởi tạo (chuỗi 1 bước):** `extra[j] = cost[x][j]`, `previous[j] = -1` với mọi j.
2. **Nối dài, lặp đến khi không còn gì tốt hơn:** với mỗi cột j có chủ y, thử cho y
   dời sang mọi cột k ≠ j:

   ```
   candidate = extra[j] + cost[y][k] - cost[y][j]
   nếu candidate < extra[k]:  extra[k] = candidate;  previous[k] = j
   ```

3. **Chọn điểm cuối và truy vết:** lấy cột **trống** có `extra` nhỏ nhất, đi ngược theo
   `previous` để dời từng người (mục 7).

Cột trống thì không nối dài vì chuỗi đã kết thúc ở đó, nhưng nó vẫn nhận giá trị
`extra` từ các cột khác và được đưa vào phép so sánh ở bước 3.

**Nối dài không chuyển hàng thật.** `owner` và `assigned` giữ nguyên trong bước 2; chỉ
`extra` và `previous` đổi, để ghi lại "nếu đi theo chuỗi này thì tốn bao nhiêu". Việc
dời người thật nằm ở bước 3.

**Khi k cũng có chủ**, `extra[k]` giảm nghĩa là có người mới ngồi vào k, nên chủ cũ
của k phải dời tiếp. Ở lượt sau, `for j` đi tới k và coi nó như một cột j bình thường,
nối dài thêm từ `extra[k]` mới. Mỗi vòng `do…while` làm chuỗi dài thêm một mắt xích.

### Vì sao so `candidate` với `extra[k]`

Hai bên là hai cách để **một người mới đứng vào cột k**: `extra[k]` là cách đang tốt
nhất, `candidate` là cách "chủ của j dời sang k". Cả hai phải cùng một mốc: cùng tính
phần tăng so với tổng hiện tại (hoặc cùng tính tổng mới). Ở mục 6, hàng C, so
`7 < 9` nghĩa là so "tổng mới 13" với "tổng mới 15" (cùng trừ 6). Nếu cột k đang có chủ,
việc dời chủ k ở bước sau giống nhau cho cả hai chuỗi, nên so như vậy là công bằng.

## 6. Chạy ví dụ

Trạng thái đầu: `owner = [-, -, -]`, `assigned = [-, -, -]` (thứ tự A, B, C). Thứ tự
duyệt giống code: `j` từ P1 đến P3, với mỗi `j` thì `k` từ P1 đến P3.

### Thêm A (chưa ai ngồi)

```
Khởi tạo:   extra    = [3, 8, 0]
            previous = [-, -, -]
```

- **Nối dài:** `owner` toàn -1 nên mọi cột đều bị bỏ qua, `changed = false`.
- **Chọn `end`:** cả ba cột trống, nhỏ nhất là P3 (0).
- **Truy vết:** `current = P3`, `before = -1`, nên A vào P3.

```
Sau:        owner = [-, -, A]       assigned = [P3, -, -]      tổng = 0
```

### Thêm B (A đang ở P3)

```
Khởi tạo:   extra    = [6, 7, 5]
            previous = [-, -, -]
```

Vòng 1: P1, P2 trống nên bỏ qua. Chỉ P3 có chủ A (A trả 0, `extra[P3] = 5`):

| Phép thử  | Tính           | So với | Kết quả    |
|-----------|----------------|--------|------------|
| A sang P1 | 5 + 3 − 0 = 8  | 6      | giữ nguyên |
| A sang P2 | 5 + 8 − 0 = 13 | 7      | giữ nguyên |

`changed = false`. Cột trống: P1 (6), P2 (7), chọn **P1**. B vào P1.

```
Sau:        owner = [B, -, A]       assigned = [P3, P1, -]     tổng = 0 + 6 = 6
```

### Thêm C (B ở P1, A ở P3)

```
Khởi tạo:   extra    = [6, 9, 1]
            previous = [-, -, -]
```

**Vòng 1.** P1 có chủ B (trả 6, `extra[P1] = 6`), P2 trống nên bỏ qua, P3 có chủ A:

| Phép thử       | Tính          | So với | Kết quả                                |
|----------------|---------------|--------|----------------------------------------|
| P1 (B) sang P2 | 6 + 7 − 6 = 7 | 9      | cập nhật: `extra[P2] = 7`, previous P1 |
| P1 (B) sang P3 | 6 + 5 − 6 = 5 | 1      | giữ nguyên                             |
| P3 (A) sang P1 | 1 + 3 − 0 = 4 | 6      | cập nhật: `extra[P1] = 4`, previous P3 |
| P3 (A) sang P2 | 1 + 8 − 0 = 9 | 7      | giữ nguyên                             |

```
Sau vòng 1:  extra    = [4, 7, 1]       previous = [P3, P1, -]     changed = true
```

`extra[P1] = 4` được ghi khi `j = P3`, tức **sau** khi `j = P1` đã được xử lý trong cùng
vòng. Vì vậy chuỗi "A sang P1 rồi B nối tiếp" chưa được nối dài trong vòng 1.

**Vòng 2.** Bây giờ `extra[P1] = 4`:

| Phép thử       | Tính          | So với | Kết quả                                |
|----------------|---------------|--------|----------------------------------------|
| P1 (B) sang P2 | 4 + 7 − 6 = 5 | 7      | cập nhật: `extra[P2] = 5`, previous P1 |
| P1 (B) sang P3 | 4 + 5 − 6 = 3 | 1      | giữ nguyên                             |
| P3 (A) sang P1 | 1 + 3 − 0 = 4 | 4      | giữ nguyên                             |
| P3 (A) sang P2 | 1 + 8 − 0 = 9 | 5      | giữ nguyên                             |

```
Sau vòng 2:  extra    = [4, 5, 1]       previous = [P3, P1, -]     changed = true
```

**Vòng 3.** Chạy lại cả bốn phép thử với giá trị mới (5 vs 5, 3 vs 1, 4 vs 4, 9 vs 5),
không phép nào nhỏ hơn: `changed = false`, thoát.

Đây là lý do cần `do…while (changed)`: một giá trị đổi ở cuối lượt có thể làm các phép
tính đã chạy ở đầu lượt cũ đi. Thứ tự duyệt chỉ ảnh hưởng số vòng lặp, không ảnh hưởng
đáp án.

**Chọn `end`.** Cột trống duy nhất là P2 (`extra = 5`), nên `end = P2`.

**Tự kiểm `extra`.** Tổng cũ (A ở P3, B ở P1) = 0 + 6 = 6. Với cột trống làm điểm cuối:

| `extra[P2]`  | Phương án mới tương ứng                | Các ô     | Tổng | Trừ 6 |
|--------------|----------------------------------------|-----------|------|-------|
| 9 (khởi tạo) | C vào P2, A và B giữ nguyên            | 9 + 0 + 6 | 15   | **9** |
| 7 (vòng 1)   | C vào P1, B dời sang P2, A giữ P3      | 6 + 7 + 0 | 13   | **7** |
| 5 (vòng 2)   | C vào P3, A dời sang P1, B dời sang P2 | 1 + 3 + 7 | 11   | **5** |

Công thức chuỗi của số 5: `4 + 7 − 6`, trong đó 4 là `extra[P1]` (C vào P3 rồi A sang P1:
1 + 3 − 0), 7 là B vào P2, −6 là B rời P1.

## 7. Truy vết ngược

Mỗi cột chỉ biết "chuỗi của tôi đến từ cột nào" (`previous`), không biết cột kế tiếp,
nên phải đi **từ cột cuối về đầu chuỗi**. Trạng thái khi thêm C:

```
cột:          P1    P2    P3
owner:        B     -     A
extra:         4     5     1
previous:     P3    P1    -
```

`end = P2`. Quy tắc mỗi vòng: người đang giữ cột `before = previous[current]` dời
sang `current`; nếu `previous[current] = -1` thì hàng mới x vào `current`.

```
Vòng 1: current = P2, before = previous[P2] = P1
        movedRow = owner[P1] = B
        owner[P2] = B, assigned[B] = P2        B dời sang P2
        owner = [B, B, A]    assigned = [P3, P2, -]    (B tạm ở 2 cột)

Vòng 2: current = P1, before = previous[P1] = P3
        movedRow = owner[P3] = A
        owner[P1] = A, assigned[A] = P1        A dời sang P1
        owner = [A, B, A]    assigned = [P1, P2, -]    (A tạm ở 2 cột)

Vòng 3: current = P3, before = previous[P3] = -1
        owner[P3] = C, assigned[C] = P3        C vào P3 (đầu chuỗi)
        owner = [A, B, C]    assigned = [P1, P2, P3]
```

Hai trạng thái "một hàng ở hai cột" chỉ là bước trung gian; vòng sau luôn ghi đè cột cũ.

Kết quả: A→P1 (3), B→P2 (7), C→P3 (1), tổng **11** = 6 (tổng trước khi thêm C) + 5
(`extra[P2]`).

**Vì sao đi ngược vẫn đúng thứ tự:** ở mỗi vòng ta đọc `owner[before]` trước khi cột đó
bị ghi đè ở vòng sau (vòng 1 đọc `owner[P1] = B` rồi mới sang vòng 2 ghi `owner[P1] = A`).
Đi từ cuối về đầu thì `owner[before]` luôn còn nguyên lúc cần đọc.

**Truy vết không đọc `owner` bằng -1:** `previous[k] = j` chỉ được ghi từ cột j có chủ,
nên `movedRow = owner[before]` luôn là một hàng thật. Vòng `while (current != -1)` thoát
vì về đến đầu chuỗi (`previous = -1`), không phải vì gặp cột trống.

## 8. Mã giả

```
owner[*] = -1
for x = 0 .. n-1:
    for j: extra[j] = cost[x][j]; previous[j] = -1
    do:
        changed = false
        for j có chủ y = owner[j]:
            for k != j:
                candidate = extra[j] + cost[y][k] - cost[y][j]
                if candidate < extra[k]:
                    extra[k] = candidate; previous[k] = j; changed = true
    while changed
    end = cột trống có extra nhỏ nhất
    current = end
    while current != -1:
        before = previous[current]
        if before == -1:  owner[current] = x;  assigned[x] = current
        else:             r = owner[before];   owner[current] = r;  assigned[r] = current
        current = before
return assigned
```

## 9. Vì sao đúng và vì sao dừng

- **Đường đi ngắn nhất:** coi mỗi cột là một đỉnh, "chủ j dời sang k" là cạnh có độ dài
  `cost[y][k] − cost[y][j]` (có thể âm). Bước 2 là Bellman–Ford: lặp đến khi không cải
  thiện được nữa.
- **Không có vòng âm:** phương án hiện tại đang tối ưu cho các hàng cũ, nên không có
  cách hoán đổi vòng quanh nào làm tổng giảm. Vì vậy chuỗi tốt nhất không cần đi qua một
  cột hai lần, không cần danh sách "cột đã đi qua", và vòng `do…while` chắc chắn dừng.
- **Chọn cột trống min:** mỗi chuỗi hợp lệ phải kết thúc ở cột trống, nên lấy min của
  chúng cho tổng tăng thêm nhỏ nhất. Cộng dồn qua n hàng cho tổng tối ưu.

**Khi hai phương án cùng tổng.** Tổng chi phí tối ưu luôn giống nhau giữa các cách cài,
nhưng "ai ngồi phòng nào" có thể khác khi có hai phương án hòa. Trong code: `candidate <
extra[k]` và `extra[j] < extra[end]` đều dùng so sánh nhỏ hơn chặt, nên khi hòa thì chuỗi
gặp trước và cột trống đứng trước (chỉ số nhỏ hơn) thắng. Thử so bản này với bản thế vị
cũ trên 5.000 ma trận nhỏ nhiều ô trùng giá trị: tổng luôn bằng nhau, 20 ma trận cho
phương án khác nhau. Với chi phí dạng (sức chứa − quy mô) × 1000 + 0/1 thì hầu như
không hòa. Nếu test so đúng một mảng cụ thể bị fail, kiểm tổng chi phí trước.

## 10. Liên hệ code và độ phức tạp

| Trong tài liệu | Bản thế vị (u/v)     | Bản chuỗi dời chỗ |
|----------------|----------------------|-------------------|
| `owner`        | `p`                  | `owner`           |
| `assigned`     | `res`                | `assigned`        |
| `previous`     | `way`                | `previous`        |
| `extra`        | `minv` cùng `u`, `v` | `extra`           |

- Chi phí `Infeasible` = 10⁹ vẫn là ô hợp lệ về số học. `GroupRoomAssigner` kiểm tra
  sau khi giải: nếu ô được chọn là `Infeasible` thì báo thất bại (mã H4).
- Mỗi hàng lặp tối đa m vòng nối dài, mỗi vòng m² phép tính, nên cỡ O(n·m³) trường hợp
  xấu nhất. Bản thế vị (thế vị u/v, tìm đường tăng) là O(n²·m) nhưng khó đọc hơn; cỡ bài
  toán ở đây (vài phòng, bộ sinh dữ liệu dùng 3–7 phòng) cả hai đều không đáng kể.


## 11. Code cài đặt bản `extra` / `previous` (lưu lại)

Đây là code C# của cách giải thích ở trên, thay cho thân hàm `Solve` (giữ nguyên
`ValidateCosts` và `Infeasible`). Bản dịch Python tương đương đã đối chiếu với bản thế vị
cũ trên 5.000 ma trận: tổng chi phí luôn bằng nhau (phương án có thể khác khi hòa, xem
mục 9). Bản C# chưa build lần nào.

```csharp
public static int[] Solve(long[][] costs)
{
    ArgumentNullException.ThrowIfNull(costs);
    ValidateCosts(costs);

    var n = costs.Length;

    if (n == 0)
    {
        return [];
    }

    var m = costs[0].Length;

    var owner = new int[m]; // owner[j] = hàng đang giữ cột j, -1 nếu cột trống
    Array.Fill(owner, -1);

    var assigned = new int[n]; // assigned[i] = cột hàng i đang giữ (kết quả)

    // extra[j] = phần tổng chi phí tăng thêm của chuỗi rẻ nhất
    //            mà đầu chuỗi đang ở cột j
    var extra = new long[m];
    // previous[j] = cột đứng trước j trong chuỗi đó; -1 nghĩa là hàng mới x vào thẳng j
    var previous = new int[m];

    for (var x = 0; x < n; x++)
    {
        // Chuỗi 1 bước: x vào thẳng cột j (chưa tính việc đuổi chủ cũ của j)
        for (var j = 0; j < m; j++)
        {
            extra[j] = costs[x][j];
            previous[j] = -1;
        }

        // Nối dài: chủ y của cột j dời sang cột k thì tổng đổi costs[y][k] - costs[y][j]
        bool changed;
        do
        {
            changed = false;

            for (var j = 0; j < m; j++)
            {
                var y = owner[j];

                if (y == -1)
                {
                    continue; // cột trống: chuỗi dừng ở đây, không nối dài
                }

                for (var k = 0; k < m; k++)
                {
                    if (k == j)
                    {
                        continue;
                    }

                    var candidate = extra[j] + costs[y][k] - costs[y][j];

                    if (candidate < extra[k])
                    {
                        extra[k] = candidate;
                        previous[k] = j;
                        changed = true;
                    }
                }
            }
        }
        while (changed);

        // Chọn cột trống có extra nhỏ nhất làm điểm cuối của chuỗi
        var end = -1;
        for (var j = 0; j < m; j++)
        {
            if (owner[j] == -1 && (end == -1 || extra[j] < extra[end]))
            {
                end = j;
            }
        }

        // Đi ngược chuỗi từ điểm cuối: mỗi cột nhận chủ của cột đứng trước nó
        var current = end;
        while (current != -1)
        {
            var before = previous[current];

            if (before == -1)
            {
                owner[current] = x; // đầu chuỗi: hàng mới x vào
                assigned[x] = current;
            }
            else
            {
                var movedRow = owner[before]; // chủ của cột trước dời sang current
                owner[current] = movedRow;
                assigned[movedRow] = current;
            }

            current = before;
        }
    }

    return assigned; // assigned[i] = j là phiên i dùng phòng j (i và j chưa phải id)
}
```

Hai cách cài cùng giải một bài toán. Cách `Place` (đệ quy thử từng cột, đến khi gặp cột
trống thì cộng tổng, rồi hoàn tác) giống DFS quay lui: duyệt từng chuỗi dời chỗ, dễ viết
nhưng số chuỗi tăng rất nhanh theo số hàng. Cách `extra` / `previous` ở trên chỉ giữ một
chuỗi rẻ nhất cho mỗi cột nên không bị bùng nổ, đổi lại phải hiểu thêm hai mảng phụ.
