// TicketTypePicker.tsx — chọn loại vé dạng thẻ (Form đăng ký): tên, còn bao nhiêu chỗ / hết vé thì vào
// danh sách chờ (BR51), giá. Đặt trong <Form.Item name="ticketTypeId"> (Form truyền value / onChange).
import { Flex, Radio, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { formatPrice } from "@/features/ticketTypes/priceText";
import type { PublicTicketType } from "@/features/browse/types";

type TicketTypePickerProps = {
  ticketTypes: PublicTicketType[];
  value?: string;
  onChange?: (ticketTypeId: string) => void;
};

export function TicketTypePicker({ ticketTypes, value, onChange }: TicketTypePickerProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();

  return (
    <Radio.Group
      value={value}
      onChange={(event) => onChange?.(event.target.value as string)}
      style={{ width: "100%" }}
    >
      <Flex vertical gap="small">
        {ticketTypes.map((ticketType) => {
          const isSelected = ticketType.id === value;
          const isSoldOut = ticketType.remaining === 0;

          return (
            <label
              key={ticketType.id}
              style={{
                display: "block",
                cursor: "pointer",
                padding: token.paddingSM,
                borderRadius: token.borderRadiusLG,
                border: `${token.lineWidth}px ${token.lineType} ${
                  isSelected ? token.colorPrimary : token.colorBorder
                }`,
                background: isSelected ? token.colorPrimaryBg : undefined,
              }}
            >
              <Flex justify="space-between" align="center" gap="middle">
                <Radio value={ticketType.id}>
                  <Flex vertical>
                    <Typography.Text strong>
                      {i18n.language === "en" ? ticketType.nameEn : ticketType.nameVi}
                    </Typography.Text>
                    {/* Còn chỗ / hết vé → danh sách chờ */}
                    {isSoldOut ? (
                      <Typography.Text type="danger">
                        {t("attend.soldOutWaitlist", { count: ticketType.waitlistCount })}
                      </Typography.Text>
                    ) : (
                      <Typography.Text type="secondary">
                        {t("browse.remaining", { count: ticketType.remaining })}
                      </Typography.Text>
                    )}
                  </Flex>
                </Radio>
                <Typography.Text strong style={{ color: token.colorPrimary, whiteSpace: "nowrap" }}>
                  {formatPrice(t, i18n.language, ticketType.price)}
                </Typography.Text>
              </Flex>
            </label>
          );
        })}
      </Flex>
    </Radio.Group>
  );
}
