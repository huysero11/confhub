using ConfHub.Application.Speakers;

namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record AvailabilityRequest(List<DayAvailabilityInput> Days);
