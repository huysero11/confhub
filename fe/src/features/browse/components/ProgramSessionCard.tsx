// ProgramSessionCard.tsx — thẻ một phiên trong chương trình (theo ngày và theo track): viền trái màu track, tiêu đề
// (bấm mở chi tiết), dòng phụ (giờ · phòng · diễn giả), sao quan tâm; trùng giờ với phiên đã chọn thì nền vàng.
import { Button, Flex, Typography, theme } from "antd";
import { StarFilled, StarOutlined, WarningOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { getSessionTitle } from "@/features/sessions/sessionText";
import type { ProgramSession } from "../types";

type ProgramSessionCardProps = {
  session: ProgramSession;
  trackColor: string;
  metaText: string;
  // null: khách / chưa đăng ký → không hiện sao
  isInterested: boolean | null;
  canToggleInterest: boolean;
  hasConflict: boolean;
  onToggleInterest: () => void;
  onOpen: () => void;
};

export function ProgramSessionCard({
  session,
  trackColor,
  metaText,
  isInterested,
  canToggleInterest,
  hasConflict,
  onToggleInterest,
  onOpen,
}: ProgramSessionCardProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const title = getSessionTitle(session, i18n.language);

  return (
    <Flex
      align="center"
      gap="middle"
      style={{
        padding: token.paddingSM,
        background: hasConflict ? token.colorWarningBg : undefined,
        border: `${token.lineWidth}px ${token.lineType} ${
          hasConflict ? token.colorWarningBorder : token.colorBorderSecondary
        }`,
        borderLeft: `${token.lineWidthBold * 2}px solid ${trackColor}`,
        borderRadius: token.borderRadius,
      }}
    >
      {/* Tiêu đề (mở chi tiết phiên), dòng phụ, nhãn trùng giờ */}
      <Flex vertical flex={1} style={{ minWidth: 0 }}>
        <Typography.Link onClick={onOpen}>{title}</Typography.Link>
        <Typography.Text type="secondary">{metaText}</Typography.Text>
        {hasConflict && (
          <Typography.Text type="warning">
            <WarningOutlined /> {t("browse.conflictLabel")}
          </Typography.Text>
        )}
      </Flex>

      {/* Sao quan tâm (chỉ người đã đăng ký) */}
      {isInterested !== null && (
        <Button
          type="text"
          aria-pressed={isInterested}
          aria-label={t("browse.interestToggle", { title })}
          title={t("browse.interest")}
          disabled={!canToggleInterest}
          icon={
            isInterested ? (
              // Đang khóa thì để màu xám của nút bị tắt
              <StarFilled style={{ color: canToggleInterest ? token.colorPrimary : undefined }} />
            ) : (
              <StarOutlined />
            )
          }
          onClick={onToggleInterest}
        />
      )}
    </Flex>
  );
}
