// StatCard.tsx — ô số liệu: số to ở trên, chữ mô tả nhỏ bên dưới (như mockup "2 · ngày tổ chức").
import type { ReactNode } from "react";
import { Card, Flex, Typography, theme } from "antd";

type StatCardProps = {
  value: ReactNode;
  label: ReactNode;
};

export function StatCard({ value, label }: StatCardProps) {
  const { token } = theme.useToken();

  return (
    <Card size="small" style={{ height: "100%" }}>
      <Flex vertical>
        <Typography.Text strong style={{ fontSize: token.fontSizeHeading3 }}>
          {value}
        </Typography.Text>
        <Typography.Text type="secondary">{label}</Typography.Text>
      </Flex>
    </Card>
  );
}
