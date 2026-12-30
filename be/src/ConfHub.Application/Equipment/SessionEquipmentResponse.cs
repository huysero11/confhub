namespace ConfHub.Application.Equipment;

public sealed record SessionEquipmentResponse(
    bool CanEdit,
    List<RentalItemResponse> Items,
    List<MyEquipmentRequestResponse> Requests);
