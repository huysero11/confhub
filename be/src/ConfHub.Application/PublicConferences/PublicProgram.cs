using ConfHub.Application.Schedules;

namespace ConfHub.Application.PublicConferences;

// Phần chung của chương trình công khai (không có sao quan tâm của người xem) — thứ được cache.
// IsScheduled: đã có bản Published; khi đó mỗi phiên kèm Placement (null nếu bản công bố chưa xếp phiên đó — BR77).
public sealed record PublicProgram(
    bool IsScheduled,
    List<ProgramTrackResponse> Tracks,
    List<ScheduleDayResponse> Days,
    List<ProgramSessionResponse> Sessions);
