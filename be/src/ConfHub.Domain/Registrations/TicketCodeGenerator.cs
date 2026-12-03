using System.Security.Cryptography;

namespace ConfHub.Domain.Registrations;

// Mã trên QR vé: 10 byte ngẫu nhiên (80 bit) viết thành 20 ký tự hex. Không dùng Id để không đoán / làm giả được
// (ERD mục 0).
public static class TicketCodeGenerator
{
    public static string Generate()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(10));
    }
}
