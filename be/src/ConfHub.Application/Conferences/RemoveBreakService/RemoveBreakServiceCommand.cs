using MediatR;

namespace ConfHub.Application.Conferences.RemoveBreakService;

// gọi khi chọn "Không phục vụ" ở trang Suất trong khung nghỉ
public sealed record RemoveBreakServiceCommand(Guid ConferenceId, Guid DayId, Guid BreakId) : IRequest;
