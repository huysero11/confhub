namespace ConfHub.Application.Equipment;

public sealed record MyEquipmentRequestResponse(Guid Id, Guid ServiceItemId, int Quantity, string Status);
