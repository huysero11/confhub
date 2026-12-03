// TicketTypeModal.tsx — hộp thêm / sửa loại vé: tên vi + en, giá, số vé (BR43).
// Có ticketType → sửa: ô giá khóa khi đã có đăng ký (BR44), báo trước số người chờ được xếp chỗ khi tăng số vé
// (BR51). Trang chỉ vẽ hộp khi đang mở, đóng là gỡ hẳn → mỗi lần mở là form và lỗi mới.
import { Alert, App, Col, Form, Input, InputNumber, Modal, Row, theme } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useFormErrors, type FormErrorOptions } from "@/features/auth/hooks/useFormErrors";
import { useAddTicketType, useUpdateTicketType } from "../hooks/useTicketTypeMutations";
import { MAX_PRICE, MAX_QUOTA, MAX_TICKET_TYPE_NAME_LENGTH, MIN_QUOTA } from "../ticketTypeLimits";
import type { TicketType, TicketTypeRequest } from "../types";

const ticketTypeErrorOptions: FormErrorOptions = {
  codeFields: { TicketTypeNameTaken: "nameVi", QuotaBelowHeld: "quota" },
};

// Ô giá hiện dấu chấm ngăn nghìn (300.000), lưu số nguyên.
function formatThousands(value: number | string | undefined) {
  if (value === undefined || value === "") {
    return "";
  }

  return String(value).replace(/\B(?=(\d{3})+(?!\d))/g, ".");
}

function parseThousands(text: string | undefined) {
  return Number((text ?? "").replace(/\D/g, ""));
}

type TicketTypeModalProps = {
  conferenceId: string;
  ticketType?: TicketType;
  onClose: () => void;
};

export function TicketTypeModal({ conferenceId, ticketType, onClose }: TicketTypeModalProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const [form] = Form.useForm<TicketTypeRequest>();
  const quota = Form.useWatch("quota", form);
  const addTicketType = useAddTicketType(conferenceId);
  const updateTicketType = useUpdateTicketType(conferenceId);

  // Thêm hay sửa dùng chung form, chỉ khác mutation
  const mutation = ticketType ? updateTicketType : addTicketType;
  const alertError = useFormErrors(form, mutation.error, ticketTypeErrorOptions);
  const title = ticketType ? t("ticketTypes.editTitle") : t("ticketTypes.addTitle");
  const isPriceLocked = ticketType !== undefined && ticketType.registrationCount > 0;
  const heldCount = ticketType?.heldCount ?? 0;

  // ---------- GỬI ----------

  function submit(fields: TicketTypeRequest) {
    if (mutation.isPending) {
      return;
    }

    const request = {
      nameVi: fields.nameVi.trim(),
      nameEn: fields.nameEn.trim(),
      price: fields.price,
      quota: fields.quota,
    };

    if (ticketType) {
      updateTicketType.mutate(
        { ticketTypeId: ticketType.id, request },
        {
          onSuccess: (response) => {
            const text =
              response.promotedCount > 0
                ? t("ticketTypes.savedPromoted", { count: response.promotedCount })
                : t("ticketTypes.saved");
            void message.success(text);
            onClose();
          },
        },
      );
    } else {
      addTicketType.mutate(request, {
        onSuccess: () => {
          void message.success(t("ticketTypes.saved"));
          onClose();
        },
      });
    }
  }

  // ---------- CHÚ THÍCH Ô SỐ VÉ ----------

  // Đang sửa loại vé có người giữ chỗ / người chờ: nêu số hiện tại, và số người sẽ được xếp chỗ nếu tăng.
  function getQuotaHint() {
    if (!ticketType || (ticketType.heldCount === 0 && ticketType.waitlistCount === 0)) {
      return undefined;
    }

    const current = t("ticketTypes.quotaCurrent", {
      held: ticketType.heldCount,
      waitlist: ticketType.waitlistCount,
    });
    if (typeof quota !== "number" || quota <= ticketType.quota || ticketType.waitlistCount === 0) {
      return current;
    }

    const freeSeats = quota - ticketType.heldCount;
    const promotedCount = Math.min(ticketType.waitlistCount, Math.max(0, freeSeats));
    if (promotedCount === 0) {
      return current;
    }

    return `${current} ${t("ticketTypes.quotaPromote", { quota, count: promotedCount })}`;
  }

  return (
    <Modal
      open
      title={title}
      okText={t("common.save")}
      cancelText={t("common.cancel")}
      confirmLoading={mutation.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      // Bấm ra ngoài hộp không đóng, tránh mất dữ liệu đang nhập
      maskClosable={false}
    >
      <Form
        form={form}
        aria-label={title}
        layout="vertical"
        initialValues={
          ticketType
            ? {
                nameVi: ticketType.nameVi,
                nameEn: ticketType.nameEn,
                price: ticketType.price,
                quota: ticketType.quota,
              }
            : {}
        }
        onFinish={submit}
        disabled={mutation.isPending}
      >
        {/* Lỗi không gắn được vào ô nào */}
        {alertError && (
          <Form.Item>
            <Alert type="error" showIcon message={getErrorMessage(t, alertError)} />
          </Form.Item>
        )}

        {/* Tên 2 thứ tiếng (BR17) */}
        <Row gutter={token.marginMD}>
          <Col xs={24} sm={12}>
            <Form.Item
              name="nameVi"
              label={t("ticketTypes.fields.nameVi")}
              rules={[
                { required: true, whitespace: true, message: t("validation.NotEmptyValidator") },
                {
                  max: MAX_TICKET_TYPE_NAME_LENGTH,
                  transform: (name: string | undefined) => name?.trim(),
                  message: t("validation.maxLength", { max: MAX_TICKET_TYPE_NAME_LENGTH }),
                },
              ]}
            >
              <Input placeholder={t("ticketTypes.placeholders.nameVi")} />
            </Form.Item>
          </Col>
          <Col xs={24} sm={12}>
            <Form.Item
              name="nameEn"
              label={t("ticketTypes.fields.nameEn")}
              rules={[
                { required: true, whitespace: true, message: t("validation.NotEmptyValidator") },
                {
                  max: MAX_TICKET_TYPE_NAME_LENGTH,
                  transform: (name: string | undefined) => name?.trim(),
                  message: t("validation.maxLength", { max: MAX_TICKET_TYPE_NAME_LENGTH }),
                },
              ]}
            >
              <Input placeholder={t("ticketTypes.placeholders.nameEn")} />
            </Form.Item>
          </Col>
        </Row>

        {/* Giá (số nguyên đồng, 0 = miễn phí); khóa khi đã có đăng ký */}
        <Form.Item
          name="price"
          label={t("ticketTypes.fields.price")}
          extra={
            isPriceLocked
              ? t("ticketTypes.priceLocked", { count: ticketType.registrationCount })
              : t("ticketTypes.priceHint")
          }
          rules={[
            { required: true, message: t("validation.NotEmptyValidator") },
            { type: "integer", min: 0, max: MAX_PRICE, message: t("validation.PriceRange") },
          ]}
        >
          <InputNumber<number>
            disabled={isPriceLocked}
            min={0}
            step={10_000}
            precision={0}
            formatter={formatThousands}
            parser={parseThousands}
            suffix="₫"
            style={{ width: "100%" }}
          />
        </Form.Item>

        {/* Số vé (không nhỏ hơn số chỗ đang giữ) */}
        <Form.Item
          name="quota"
          label={t("ticketTypes.fields.quota")}
          extra={getQuotaHint()}
          rules={[
            { required: true, message: t("validation.NotEmptyValidator") },
            {
              type: "integer",
              min: MIN_QUOTA,
              max: MAX_QUOTA,
              message: t("validation.QuotaRange"),
            },
            {
              validator: (_, value: number | undefined) =>
                typeof value === "number" && value < heldCount
                  ? Promise.reject(new Error(t("ticketTypes.quotaBelowHeld", { held: heldCount })))
                  : Promise.resolve(),
            },
          ]}
        >
          <InputNumber precision={0} style={{ width: "100%" }} />
        </Form.Item>

        {/* Nút gửi ẩn: nhấn Enter trong ô là lưu (nút Lưu thật nằm ở chân hộp, ngoài form) */}
        <button type="submit" hidden />
      </Form>
    </Modal>
  );
}
