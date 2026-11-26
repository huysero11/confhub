// ConferenceQueryFallback.tsx — thay thế nội dung trang khi dữ liệu hội nghị chưa có.
// Đang tải → khung xám; 404 (không tồn tại / của BTC khác — BR16) → "Không tìm thấy hội nghị";
// lỗi khác → Alert kèm nút thử lại.
import { Alert, Button, Result, Skeleton } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { getErrorMessage } from "@/i18n/errorMessage";
import { isApiError } from "@/lib/apiError";

type ConferenceQueryFallbackProps = {
  error: unknown;
  onRetry: () => void;
};

export function ConferenceQueryFallback({ error, onRetry }: ConferenceQueryFallbackProps) {
  const { t } = useTranslation();
  const navigate = useNavigate();

  // Đang tải
  if (!error) {
    return <Skeleton active />;
  }

  // Không tìm thấy hội nghị
  if (isApiError(error) && error.status === 404) {
    return (
      <Result
        status="404"
        title={t("conference.notFoundTitle")}
        subTitle={t("conference.notFoundSubtitle")}
        extra={
          <Button type="primary" onClick={() => void navigate("/manage/conferences")}>
            {t("conference.backToList")}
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
