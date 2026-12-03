// RegistrationStats.tsx — 5 ô số liệu đầu màn Đăng ký: 4 trạng thái + suất ăn của người đang giữ chỗ.
import { Col, Row, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { StatCard } from "@/components/StatCard";
import { getMealAllergyText } from "../registrationText";
import type { MealSummary, RegistrationCounts } from "../types";

type RegistrationStatsProps = {
  counts: RegistrationCounts;
  meals: MealSummary;
};

export function RegistrationStats({ counts, meals }: RegistrationStatsProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const allergyText = getMealAllergyText(t, meals);

  return (
    <Row gutter={[token.marginMD, token.marginMD]} style={{ marginBottom: token.marginLG }}>
      <Col xs={12} md={6} xl={4}>
        <StatCard value={counts.pending} label={t("registrations.status.Pending")} />
      </Col>
      <Col xs={12} md={6} xl={4}>
        <StatCard value={counts.approved} label={t("registrations.status.Approved")} />
      </Col>
      <Col xs={12} md={6} xl={4}>
        <StatCard value={counts.waitlisted} label={t("registrations.status.Waitlisted")} />
      </Col>
      <Col xs={12} md={6} xl={4}>
        <StatCard value={counts.rejected} label={t("registrations.status.Rejected")} />
      </Col>

      {/* Suất ăn: mặn · chay, dị ứng (chỉ liệt kê dị ứng có người) */}
      <Col xs={24} xl={8}>
        <StatCard
          value={`${meals.regular} · ${meals.vegetarian}`}
          label={
            <>
              {t("registrations.meals")}
              {allergyText && (
                <Typography.Text type="secondary" style={{ display: "block" }}>
                  {t("registrations.mealAllergies", { list: allergyText })}
                </Typography.Text>
              )}
            </>
          }
        />
      </Col>
    </Row>
  );
}
