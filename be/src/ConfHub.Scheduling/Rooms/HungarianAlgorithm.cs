namespace ConfHub.Scheduling.Rooms;

public static class HungarianAlgorithm
{
    // Chi phí thực tế tối đa cỡ 10^7 sau khi nhân 1000; 10^9 đủ lớn để đánh dấu ô không khả thi.
    // Chừa khoảng an toàn trong long khi cộng dồn extra qua nhiều hàng.
    public const long Infeasible = 1_000_000_000L;

    // ---------- GIẢI BÀI TOÁN PHÂN CÔNG ----------
    // Thêm từng hàng một. Với hàng mới x, tìm "chuỗi dời chỗ" rẻ nhất:
    // x vào cột j1; nếu j1 có chủ y1 thì y1 dời sang j2; nếu j2 có chủ y2 thì y2 dời sang j3; ...
    // đến khi gặp một cột còn trống thì dừng.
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

    // ---------- KIỂM TRA MA TRẬN ----------
    // Helper của Solve (cùng lớp): cần ma trận chữ nhật, đủ cột và chi phí trong miền an toàn.
    private static void ValidateCosts(long[][] costs)
    {
        if (costs.Length == 0)
        {
            return;
        }

        if (costs[0] is null || costs.Length > costs[0].Length)
        {
            throw new ArgumentException("Ma trận phải có số hàng không lớn hơn số cột.", nameof(costs));
        }

        foreach (var rowCosts in costs)
        {
            if (rowCosts is null || rowCosts.Length != costs[0].Length)
            {
                throw new ArgumentException("Các hàng của ma trận phải có cùng số cột.", nameof(costs));
            }

            foreach (var cost in rowCosts)
            {
                if (cost < 0 || cost > Infeasible)
                {
                    throw new ArgumentException("Chi phí phải nằm trong [0, Infeasible].", nameof(costs));
                }
            }
        }
    }
}
