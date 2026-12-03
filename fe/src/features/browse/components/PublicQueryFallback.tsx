// PublicQueryFallback.tsx — thay nội dung trang công khai / người tham dự khi dữ liệu chưa có.
// Đang tải → khung xám; 404 → Result với nút quay về (trang chủ, đăng ký của tôi…); lỗi khác → Alert + Thử lại.
// Khác ConferenceQueryFallback của BTC ở câu 404 và đích của nút quay về.
import { Alert, Button, Result, Skeleton } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { getErrorMessage } from "@/i18n/errorMessage";
import { isApiError } from "@/lib/apiError";

type PublicQueryFallbackProps = {
  error: unknown;
  onRetry: () => void;
  notFoundTitle: string;
  backLabel: string;
  backPath: string;
};

export function PublicQueryFallback({
  error,
  onRetry,
  notFoundTitle,
  backLabel,
  backPath,
}: PublicQueryFallbackProps) {
  const { t } = useTranslation();
  const navigate = useNavigate();

  // Đang tải
  if (!error) {
    return <Skeleton active />;
  }

  // Không tìm thấy (hội nghị Nháp / không tồn tại — BR41; chưa đăng ký hội nghị này)
  if (isApiError(error) && error.status === 404) {
    return (
      <Result
        status="404"
        title={notFoundTitle}
        extra={
          <Button type="primary" onClick={() => void navigate(backPath)}>
            {backLabel}
          </Button>
        }
      />
    );
  }

  // Lỗi khác (mất mạng, máy chủ lỗi)
  return (
    <Alert
      type="error"
      showIcon
      message={getErrorMessage(t, error)}
      action={
        <Button size="small" onClick={onRetry}>
          {t("conference.retry")}
        </Button>
      }
    />
  );
}
