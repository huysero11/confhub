namespace ConfHub.Api.Controllers.Manage.Requests;

// Bỏ trống → M4 với trọng số mặc định 0,7 / 0,2 / 0,1 (BR64).
public sealed record RunScheduleRequest(string? Method, ScheduleWeightsRequest? Weights);
