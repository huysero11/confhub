using ConfHub.Application.PublicConferences;

namespace ConfHub.Application.Common.Caching;

// Cache chương trình đã công bố (BR77) — phần chung, giống nhau với mọi người xem. Infrastructure cài bằng Redis.
// Cache lỗi (Redis không chạy) thì GetAsync trả null, SetAsync / RemoveAsync bỏ qua: trang vẫn đọc từ CSDL.
public interface IProgramCache
{
    Task<PublicProgram?> GetAsync(Guid conferenceId, CancellationToken cancellationToken);

    Task SetAsync(Guid conferenceId, PublicProgram program, CancellationToken cancellationToken);

    Task RemoveAsync(Guid conferenceId, CancellationToken cancellationToken);
}
