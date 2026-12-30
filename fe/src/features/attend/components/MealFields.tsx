// MealFields.tsx — các ô của thẻ Suất ăn, dùng chung cho Form đăng ký và Chi tiết đăng ký (BR54, BR95): chế độ ăn
// Mặn / Chay, dị ứng, và các suất phục vụ trong khung nghỉ (nếu có). Phải đặt bên trong <Form>.
import { Checkbox, Form, Segmented } from "antd";
import { useTranslation } from "react-i18next";
import type { PublicMeal } from "@/features/browse/types";
import type { DietType } from "@/features/registrations/types";
import { allergyNames } from "../types";
import { OptionalMealPicker } from "./OptionalMealPicker";

type MealFieldsProps = {
  meals: PublicMeal[];
  disabled?: boolean;
};

export function MealFields({ meals, disabled = false }: MealFieldsProps) {
  const { t } = useTranslation();

  const dietOptions: { value: DietType; label: string }[] = [
    { value: "Regular", label: t("registrations.diet.Regular") },
    { value: "Vegetarian", label: t("registrations.diet.Vegetarian") },
  ];

  const hasOptionalMeal = meals.some((meal) => meal.isServiceOptional);

  const allergyOptions = [];
  for (const allergy of allergyNames) {
    allergyOptions.push({ value: allergy, label: t(`registrations.allergies.${allergy}`) });
  }

  return (
    <>
      {/* Chế độ ăn */}
      <Form.Item name="dietType" label={t("attend.fields.diet")}>
        <Segmented<DietType> options={dietOptions} disabled={disabled} />
      </Form.Item>

      {/* Dị ứng (nếu có) */}
      <Form.Item name="allergies" label={t("attend.fields.allergies")}>
        <Checkbox.Group options={allergyOptions} disabled={disabled} />
      </Form.Item>

      {/* Suất phục vụ trong khung nghỉ */}
      {meals.length > 0 && (
        <Form.Item
          name="optionalBreakIds"
          label={t("attend.fields.meals")}
          extra={hasOptionalMeal && !disabled ? t("attend.meals.help") : undefined}
        >
          <OptionalMealPicker meals={meals} disabled={disabled} />
        </Form.Item>
      )}
    </>
  );
}
