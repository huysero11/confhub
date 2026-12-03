using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Registrations;

// API nhận / trả chế độ ăn và dị ứng dạng tên ("Vegetarian", ["Peanut"]); Domain lưu enum / cờ bit.
public static class RegistrationInputs
{
    // So đúng tên (phân biệt hoa thường), không dùng Enum.TryParse vì nó nhận cả chuỗi số như "1".
    public static bool IsDietType(string? value)
    {
        return Array.IndexOf(Enum.GetNames<DietType>(), value) >= 0;
    }

    public static bool IsAllergy(string? value)
    {
        return value != nameof(Allergies.None) && Array.IndexOf(Enum.GetNames<Allergies>(), value) >= 0;
    }

    public static DietType ToDietType(string value)
    {
        return Enum.Parse<DietType>(value);
    }

    // ["Seafood", "Dairy"] → Seafood | Dairy (= 5). Validator đã kiểm từng tên.
    public static Allergies ToAllergies(IEnumerable<string> names)
    {
        var allergies = Allergies.None;
        foreach (var name in names)
        {
            allergies |= Enum.Parse<Allergies>(name);
        }

        return allergies;
    }

    // Seafood | Dairy → ["Seafood", "Dairy"], theo thứ tự khai báo của enum.
    public static List<string> ToAllergyNames(Allergies allergies)
    {
        var names = new List<string>();
        foreach (var allergy in Enum.GetValues<Allergies>())
        {
            if (allergy != Allergies.None && allergies.HasFlag(allergy))
            {
                names.Add(allergy.ToString());
            }
        }

        return names;
    }
}
