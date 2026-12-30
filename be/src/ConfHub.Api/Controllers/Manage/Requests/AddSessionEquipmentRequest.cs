namespace ConfHub.Api.Controllers.Manage.Requests;

public sealed record AddSessionEquipmentRequest(Guid SessionId, Guid ServiceItemId, int Quantity);
