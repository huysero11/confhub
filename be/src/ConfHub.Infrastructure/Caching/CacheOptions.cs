using System.ComponentModel.DataAnnotations;

namespace ConfHub.Infrastructure.Caching;

public sealed class CacheOptions
{
    public const string SectionName = "Cache";

    // Chuỗi kết nối Redis, vd "localhost:6379,abortConnect=false" (abortConnect=false: Redis chưa chạy thì API vẫn khởi động).
    [Required]
    public string Redis { get; init; } = string.Empty;

    // Hạn của chương trình đã cache: BTC sửa dữ liệu sau khi công bố thì trang công khai chậm tối đa chừng này giây.
    [Range(1, 3600)]
    public int ProgramSeconds { get; init; } = 60;
}
