// PageHeader.tsx — đầu trang dùng chung: tiêu đề (kèm nhãn) bên trái, nút thao tác bên phải.
// Màn hẹp thì phần nút xuống dòng.
import type { ReactNode } from "react";
import { Flex, Typography, theme } from "antd";

type PageHeaderProps = {
  title: ReactNode;
  tags?: ReactNode;
  extra?: ReactNode;
};

export function PageHeader({ title, tags, extra }: PageHeaderProps) {
  const { token } = theme.useToken();

  return (
    <Flex
      justify="space-between"
      align="center"
      wrap
      gap="middle"
      style={{ marginBottom: token.marginLG }}
    >
      <Flex align="center" gap="small" wrap>
        <Typography.Title level={3} style={{ margin: 0 }}>
          {title}
        </Typography.Title>
        {tags}
      </Flex>
      {extra}
    </Flex>
  );
}
