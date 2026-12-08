namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record ScheduleWeightsRequest(double Conflict, double Load, double Waste);
