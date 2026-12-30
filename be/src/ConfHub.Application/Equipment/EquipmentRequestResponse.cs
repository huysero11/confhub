namespace ConfHub.Application.Equipment;

// Một dòng ở tab "Yêu cầu thiết bị" của BTC. SpeakerNames: diễn giả đã nhận lời của phiên.
public sealed record EquipmentRequestResponse(
    Guid Id,
    Guid SessionId,
    string SessionTitleVi,
    string SessionTitleEn,
    List<string> SpeakerNames,
    Guid ServiceItemId,
    string ServiceItemNameVi,
    string ServiceItemNameEn,
    int Quantity,
    string Status);
