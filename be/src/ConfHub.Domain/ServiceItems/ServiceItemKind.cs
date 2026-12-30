namespace ConfHub.Domain.ServiceItems;

public enum ServiceItemKind
{
    // Hàng tiêu hao: đếm theo người (suất ăn).
    Consumable,

    // Hàng cho thuê: đếm theo phòng đang có phiên (micro, máy chiếu).
    Rental
}
