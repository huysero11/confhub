namespace ConfHub.Application.Registrations;

public sealed record RegistrationPageResponse(
    List<RegistrationListItemResponse> Items,
    int Page,
    int PageSize,
    int Total,
    RegistrationCountsResponse Counts,
    MealSummaryResponse Meals);
