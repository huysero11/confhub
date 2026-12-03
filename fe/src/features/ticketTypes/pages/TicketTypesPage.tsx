// TicketTypesPage.tsx — trang Vé (/manage/conferences/:conferenceId/tickets, cần Ticket.Manage).
// Bảng loại vé: giá, số vé, đã giữ / còn lại, đang chờ; thêm / sửa trong hộp TicketTypeModal; xóa hỏi xác
// nhận, chỉ khi chưa có đăng ký (BR44).
import { useState } from "react";
import {
  App,
  Button,
  Empty,
  Flex,
  Popconfirm,
  Space,
  Table,
  Tooltip,
  Typography,
  theme,
} from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { PageHeader } from "@/components/PageHeader";
import { ConferenceQueryFallback } from "@/features/conferences/components/ConferenceQueryFallback";
import { useConferenceIdParam } from "@/features/conferences/hooks/useConferenceIdParam";
import { getErrorMessage } from "@/i18n/errorMessage";
import { TicketTypeModal } from "../components/TicketTypeModal";
import { useDeleteTicketType } from "../hooks/useTicketTypeMutations";
import { useTicketTypes } from "../hooks/useTicketTypes";
import { formatPrice } from "../priceText";
import { MAX_TICKET_TYPES } from "../ticketTypeLimits";
import type { TicketType } from "../types";

// Hộp đang mở: thêm loại vé (ticketType rỗng) hoặc sửa một loại vé.
type TicketTypeModalState = { ticketType?: TicketType };

// Cột số không xuống dòng giữa chữ.
const noWrap = { whiteSpace: "nowrap" } as const;

export function TicketTypesPage() {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const conferenceId = useConferenceIdParam();
  const ticketTypesQuery = useTicketTypes(conferenceId);
  const deleteTicketType = useDeleteTicketType(conferenceId);
  const [ticketTypeModal, setTicketTypeModal] = useState<TicketTypeModalState | null>(null);
  const ticketTypes = ticketTypesQuery.data;

  if (!ticketTypes) {
    return (
      <ConferenceQueryFallback
        error={ticketTypesQuery.error}
        onRetry={() => void ticketTypesQuery.refetch()}
      />
    );
  }

  const isFull = ticketTypes.length >= MAX_TICKET_TYPES;

  // ---------- XÓA ----------

  async function removeTicketType(ticketType: TicketType) {
    try {
      await deleteTicketType.mutateAsync(ticketType.id);
      void message.success(t("ticketTypes.deleted"));
    } catch (failure) {
      void message.error(getErrorMessage(t, failure));
    }
  }

  // ---------- Ô "ĐÃ GIỮ" ----------

  // "238 / 250 · Còn 12 chỗ"; hết chỗ → "50 / 50 · Hết" màu đỏ.
  function renderHeld(ticketType: TicketType) {
    const remaining = Math.max(0, ticketType.quota - ticketType.heldCount);
    const held = `${ticketType.heldCount} / ${ticketType.quota}`;

    if (remaining === 0) {
      return (
        <Typography.Text type="danger">
          {held} · {t("ticketTypes.soldOut")}
        </Typography.Text>
      );
    }

    return (
      <Typography.Text>
        {held} · {t("ticketTypes.remaining", { count: remaining })}
      </Typography.Text>
    );
  }

  const addButton = (
    <Button
      type="primary"
      icon={<PlusOutlined />}
      disabled={isFull}
      onClick={() => setTicketTypeModal({})}
    >
      {t("ticketTypes.add")}
    </Button>
  );

  return (
    <>
      <PageHeader
        title={t("ticketTypes.title")}
        extra={
          isFull ? (
            <Tooltip title={t("errors.TooManyTicketTypes")}>
              <span>{addButton}</span>
            </Tooltip>
          ) : (
            addButton
          )
        }
      />

      {/* Chưa có loại vé */}
      {ticketTypes.length === 0 && (
        <Empty description={t("ticketTypes.empty")}>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setTicketTypeModal({})}>
            {t("ticketTypes.add")}
          </Button>
        </Empty>
      )}

      {/* Bảng loại vé */}
      {ticketTypes.length > 0 && (
        <>
          <Table<TicketType>
            rowKey="id"
            dataSource={ticketTypes}
            pagination={false}
            scroll={{ x: "max-content" }}
            columns={[
              {
                // Tên theo ngôn ngữ đang chọn, dưới là tên ngôn ngữ kia
                key: "name",
                title: t("ticketTypes.columns.name"),
                render: (_, ticketType) => {
                  const isEnglish = i18n.language === "en";

                  return (
                    <Flex vertical>
                      <Typography.Text strong>
                        {isEnglish ? ticketType.nameEn : ticketType.nameVi}
                      </Typography.Text>
                      <Typography.Text type="secondary">
                        {isEnglish ? ticketType.nameVi : ticketType.nameEn}
                      </Typography.Text>
                    </Flex>
                  );
                },
              },
              {
                key: "price",
                title: t("ticketTypes.columns.price"),
                align: "right",
                onCell: () => ({ style: noWrap }),
                render: (_, ticketType) => formatPrice(t, i18n.language, ticketType.price),
              },
              {
                key: "quota",
                title: t("ticketTypes.columns.quota"),
                dataIndex: "quota",
                align: "right",
              },
              {
                key: "held",
                title: t("ticketTypes.columns.held"),
                onCell: () => ({ style: noWrap }),
                render: (_, ticketType) => renderHeld(ticketType),
              },
              {
                key: "waitlist",
                title: t("ticketTypes.columns.waitlist"),
                dataIndex: "waitlistCount",
                align: "right",
              },
              {
                key: "actions",
                title: t("common.actions"),
                align: "right",
                render: (_, ticketType) => (
                  <Space size="small">
                    <Button type="link" onClick={() => setTicketTypeModal({ ticketType })}>
                      {t("common.edit")}
                    </Button>
                    {/* Đã có đăng ký thì không xóa được (BR44) */}
                    {ticketType.registrationCount === 0 && (
                      <Popconfirm
                        title={t("ticketTypes.deleteTitle", {
                          name: i18n.language === "en" ? ticketType.nameEn : ticketType.nameVi,
                        })}
                        okText={t("common.delete")}
                        cancelText={t("common.cancel")}
                        okButtonProps={{ danger: true }}
                        onConfirm={() => removeTicketType(ticketType)}
                      >
                        <Button type="link" danger>
                          {t("common.delete")}
                        </Button>
                      </Popconfirm>
                    )}
                  </Space>
                ),
              },
            ]}
          />

          {/* Ghi chú */}
          <Typography.Paragraph type="secondary" style={{ marginTop: token.marginMD }}>
            {t("ticketTypes.note")}
          </Typography.Paragraph>
        </>
      )}

      {/* Hộp thêm / sửa loại vé */}
      {ticketTypeModal && (
        <TicketTypeModal
          conferenceId={conferenceId}
          ticketType={ticketTypeModal.ticketType}
          onClose={() => setTicketTypeModal(null)}
        />
      )}
    </>
  );
}
