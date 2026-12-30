// OptionalMealPicker.tsx — danh sách suất ăn của hội nghị theo ngày (UC22): suất gồm trong vé tick sẵn và khóa,
// suất tự chọn tick được. Dùng như một ô của Form: value = Id các khung nghỉ tự chọn đã tick.
import { Checkbox, Flex, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { formatWeekdayShort } from "@/features/conferences/dateText";
import type { PublicMeal } from "@/features/browse/types";
import { getItemName } from "@/features/services/serviceText";

type OptionalMealPickerProps = {
  meals: PublicMeal[];
  disabled?: boolean;
  value?: string[];
  onChange?: (breakIds: string[]) => void;
};

export function OptionalMealPicker({
  meals,
  disabled = false,
  value = [],
  onChange,
}: OptionalMealPickerProps) {
  const { t, i18n } = useTranslation();

  // Backend đã sắp theo ngày rồi theo giờ → chỉ cần gom các suất cùng ngày
  const mealsByDate = new Map<string, PublicMeal[]>();
  for (const meal of meals) {
    const dayMeals = mealsByDate.get(meal.date) ?? [];
    dayMeals.push(meal);
    mealsByDate.set(meal.date, dayMeals);
  }

  function toggle(breakId: string, isChecked: boolean) {
    if (isChecked) {
      onChange?.([...value, breakId]);
    } else {
      onChange?.(value.filter((id) => id !== breakId));
    }
  }

  return (
    <Flex vertical gap="middle">
      {[...mealsByDate].map(([date, dayMeals]) => (
        <Flex key={date} vertical gap="small">
          <Typography.Text strong>{formatWeekdayShort(date, i18n.language)}</Typography.Text>
          {dayMeals.map((meal) => (
            <Checkbox
              key={meal.breakId}
              checked={!meal.isServiceOptional || value.includes(meal.breakId)}
              disabled={disabled || !meal.isServiceOptional}
              onChange={(event) => toggle(meal.breakId, event.target.checked)}
            >
              {getItemName(meal, i18n.language)}{" "}
              <Typography.Text type="secondary">
                {meal.startTime.slice(0, 5)} · {meal.breakName} ·{" "}
                {meal.isServiceOptional ? t("attend.meals.optional") : t("attend.meals.included")}
              </Typography.Text>
            </Checkbox>
          ))}
        </Flex>
      ))}
    </Flex>
  );
}
