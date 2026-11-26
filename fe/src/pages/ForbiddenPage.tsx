// ForbiddenPage.tsx — trang 403: đã đăng nhập nhưng vai trò không có quyền mở trang vừa vào.
// Chứa: Result của antd (mã 403 + tiêu đề + mô tả) và nút về trang chủ.
import { Button, Result } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";

export function ForbiddenPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();

  return (
    <Result
      status="403"
      title={t("forbidden.title")}
      subTitle={t("forbidden.subtitle")}
      extra={
        <Button type="primary" onClick={() => void navigate("/")}>
          {t("forbidden.backHome")}
        </Button>
      }
    />
  );
}
