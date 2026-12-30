namespace ConfHub.Api.Controllers.Speaking.Requests;

public sealed record EquipmentRequest(Guid ServiceItemId, int Quantity);
