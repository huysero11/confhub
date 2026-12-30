namespace ConfHub.Domain.ServiceItems;

public static class ServiceErrorCodes
{
    // Danh mục
    public const string ServiceItemNameTaken = "ServiceItemNameTaken";
    public const string TooManyServiceItems = "TooManyServiceItems";
    public const string ServiceItemInUse = "ServiceItemInUse";
    public const string ServiceItemKindMismatch = "ServiceItemKindMismatch";
    public const string ServiceItemNotInConference = "ServiceItemNotInConference";
    public const string SupplierNotFound = "SupplierNotFound";

    // Suất ăn, thiết bị
    public const string BreakNotSelectable = "BreakNotSelectable";
    public const string EquipmentAlreadyRequested = "EquipmentAlreadyRequested";
    public const string RequestAlreadyReviewed = "RequestAlreadyReviewed";
}
