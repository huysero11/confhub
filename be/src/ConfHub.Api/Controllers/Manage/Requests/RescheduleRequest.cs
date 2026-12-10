namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record RescheduleRequest(List<Guid> LockedSessionIds);
