// AuthCard.tsx — component khung thẻ giữa trang cho các trang tài khoản.
// Chứa tiêu đề, mô tả, nội dung; trang chỉ dành cho khách tự chuyển đi khi đã có phiên
// (về returnUrl nếu có, không thì trang đầu của vai trò — cùng đích với useLogin).
import type { ReactNode } from "react";
import { Card, Flex, Typography, theme } from "antd";
import { Navigate, useSearchParams } from "react-router";
import { useAuthSession } from "../hooks/useAuthSession";
import { resolvePostLoginPath } from "../roleLandingPaths";

type AuthCardProps = {
  title: string;
  description?: string;
  guestOnly?: boolean;
  children: ReactNode;
};

export function AuthCard({ title, description, guestOnly = false, children }: AuthCardProps) {
  const session = useAuthSession();
  const { token } = theme.useToken();
  const [searchParams] = useSearchParams();

  // Đăng nhập xong trang này vẽ lại trước khi useLogin kịp chuyển trang → phải chuyển về cùng
  // một đích, nếu không sẽ đè mất returnUrl.
  if (guestOnly && session) {
    return (
      <Navigate to={resolvePostLoginPath(session.user, searchParams.get("returnUrl"))} replace />
    );
  }

  return (
    <Card style={{ maxWidth: token.screenXS, width: "100%", marginInline: "auto" }}>
      <Flex vertical gap="middle">
        <div>
          <Typography.Title level={2} style={{ marginTop: token.marginXXS }}>
            {title}
          </Typography.Title>
          {description && (
            <Typography.Paragraph type="secondary">{description}</Typography.Paragraph>
          )}
        </div>

        {children}
      </Flex>
    </Card>
  );
}
