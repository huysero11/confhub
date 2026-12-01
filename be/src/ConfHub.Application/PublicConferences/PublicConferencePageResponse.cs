namespace ConfHub.Application.PublicConferences;

public sealed record PublicConferencePageResponse(
    List<PublicConferenceListItemResponse> Items,
    int Page,
    int PageSize,
    int Total);
