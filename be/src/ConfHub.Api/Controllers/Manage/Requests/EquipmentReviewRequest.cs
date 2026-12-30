namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record EquipmentReviewRequest(bool IsApproved, int? Quantity);
