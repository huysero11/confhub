using Ardalis.Specification;
using ConfHub.Domain.Common;

namespace ConfHub.Application.Common.Persistence;

// Repository pattern (thư viện Ardalis.Specification): đọc + ghi 1 loại aggregate root.
// Quy ước: ghi dữ liệu nghiệp vụ LUÔN qua repository
// → domain event được publish vào outbox trước khi lưu.
public interface IRepository<T> : IRepositoryBase<T>
    where T : class, IAggregateRoot
{
    // Xóa + thêm rồi lưu một lần (một giao dịch). DeleteRangeAsync / AddRangeAsync của Ardalis mỗi hàm tự lưu riêng.
    Task ReplaceRangeAsync(IEnumerable<T> removed, IEnumerable<T> added, CancellationToken cancellationToken = default);

    // Nhiều lần lưu trong một giao dịch: lỗi ở bất kỳ lần nào thì hủy cả. Dùng khi thứ tự ghi quan trọng
    // (vd công bố lịch: bản cũ phải rời Published trước khi bản mới vào — unique index có lọc).
    Task RunInTransactionAsync(Func<Task> work, CancellationToken cancellationToken = default);
}
