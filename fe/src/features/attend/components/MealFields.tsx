// MealFields.tsx — 2 ô chế độ ăn dùng chung cho Form đăng ký và Chi tiết đăng ký (BR54):
// suất ăn Mặn / Chay (Segmented) và dị ứng (Checkbox.Group). Phải đặt bên trong <Form>.
import { Checkbox, Form, Segmented } from "antd";
import { useTranslation } from "react-i18next";
import type { DietType } from "@/features/registrations/types";
import { allergyNames } from "../types";

type MealFieldsProps = {
  disabled?: boolean;
};

export function MealFields({ disabled = false }: MealFieldsProps) {
  const { t } = useTranslation();

  const dietOptions: { value: DietType; label: string }[] = [
    { value: "Regular", label: t("registrations.diet.Regular") },
    { value: "Vegetarian", label: t("registrations.diet.Vegetarian") },
  ];

  const allergyOptions = [];
  for (const allergy of allergyNames) {
    allergyOptions.push({ value: allergy, label: t(`registrations.allergies.${allergy}`) });
  }

  return (
    <>
      {/* Suất ăn */}
      <Form.Item name="dietType" label={t("attend.fields.diet")}>
        <Segmented<DietType> options={dietOptions} disabled={disabled} />
      </Form.Item>

      {/* Dị ứng (nếu có) */}
      <Form.Item name="allergies" label={t("attend.fields.allergies")}>
        <Checkbox.Group options={allergyOptions} disabled={disabled} />
      </Form.Item>
    </>
  );
}
