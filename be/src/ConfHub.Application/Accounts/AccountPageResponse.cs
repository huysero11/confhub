namespace ConfHub.Application.Accounts;

public sealed record AccountPageResponse(
    List<AccountListItemResponse> Items,
    int Page,
    int PageSize,
    int Total,
    int PendingCount);
