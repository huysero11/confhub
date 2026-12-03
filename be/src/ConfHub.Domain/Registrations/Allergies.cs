namespace ConfHub.Domain.Registrations;

// Cờ bit: một số nguyên lưu được nhiều dị ứng cùng lúc, vd Seafood | Dairy = 5 (ERD: AllergyFlags).
[Flags]
public enum Allergies
{
    None = 0,
    Seafood = 1,
    Peanut = 2,
    Dairy = 4,
    Gluten = 8
}
