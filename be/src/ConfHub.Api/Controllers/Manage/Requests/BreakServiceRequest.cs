namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record BreakServiceRequest(Guid ServiceItemId, bool IsServiceOptional);
