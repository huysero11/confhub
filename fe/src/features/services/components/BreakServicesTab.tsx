// BreakServicesTab.tsx — tab "Suất trong khung nghỉ" (UC24): mỗi ngày một bảng khung nghỉ, chọn món phục vụ và
// chế độ (gồm trong vé / tự chọn). Đổi là lưu ngay; gỡ suất đang có voucher thì hỏi xác nhận (BR94).
import { Alert, App, Card, Empty, Flex, Segmented, Select, Table, Typography } from "antd";
import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import { formatDate, formatWeekday } from "@/features/conferences/dateText";
import type {
  ConferenceDay,
  ConferenceDetail,
  ManagedBreakSlot,
} from "@/features/conferences/types";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useRemoveBreakService, useSetBreakService } from "../hooks/useBreakServiceMutations";
import { getItemName } from "../serviceText";
import type { BreakServiceRequest, ServiceItem } from "../types";

// Giá trị của ô chọn khi khung không phục vụ gì.
const NO_SERVICE = "";

type BreakServicesTabProps = {
  conference: ConferenceDetail;
  serviceItems: ServiceItem[];
  isReadOnly: boolean;
};

export function BreakServicesTab({ conference, serviceItems, isReadOnly }: BreakServicesTabProps) {
  const { t, i18n } = useTranslation();
  const { message, modal } = App.useApp();
  const setBreakService = useSetBreakService(conference.id);
  const removeBreakService = useRemoveBreakService(conference.id);

  // ---------- Ô CHỌN MÓN ----------

  const itemOptions = [{ value: NO_SERVICE, label: t("services.breaks.noService") }];
  for (const serviceItem of serviceItems) {
    if (serviceItem.kind === "Consumable") {
      itemOptions.push({ value: serviceItem.id, label: getItemName(serviceItem, i18n.language) });
    }
  }

  const hasConsumable = itemOptions.length > 1;
  const hasBreak = conference.days.some((day) => day.breaks.length > 0);

  // Đã đóng đăng ký thì người tham dự không chọn suất được nữa (BR94) → cảnh báo, không chặn
  const isRegistrationClosed =
    conference.status === "RegistrationClosed" || conference.status === "Scheduled";
  const hasOptionalBreak = conference.days.some((day) =>
    day.breaks.some((breakSlot) => breakSlot.serviceItemId !== null && breakSlot.isServiceOptional),
  );

  // ---------- LƯU ----------

  function save(day: ConferenceDay, breakSlot: ManagedBreakSlot, request: BreakServiceRequest) {
    setBreakService.mutate(
      { dayId: day.id, breakId: breakSlot.id, request },
      {
        onSuccess: () =>
          void message.success(
            request.isServiceOptional
              ? t("services.breaks.saved")
              : t("services.breaks.savedIncluded"),
          ),
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  async function remove(day: ConferenceDay, breakSlot: ManagedBreakSlot) {
    try {
      await removeBreakService.mutateAsync({ dayId: day.id, breakId: breakSlot.id });
      void message.success(t("services.breaks.removed"));
    } catch (failure) {
      void message.error(getErrorMessage(t, failure));
    }
  }

  function changeItem(day: ConferenceDay, breakSlot: ManagedBreakSlot, serviceItemId: string) {
    if (serviceItemId !== NO_SERVICE) {
      save(day, breakSlot, { serviceItemId, isServiceOptional: breakSlot.isServiceOptional });
      return;
    }

    if (breakSlot.voucherCount === 0) {
      void remove(day, breakSlot);
      return;
    }

    void modal.confirm({
      title: t("services.breaks.removeTitle", { name: breakSlot.name }),
      content: t("services.breaks.removeBody", { count: breakSlot.voucherCount }),
      okText: t("services.breaks.removeOk"),
      okButtonProps: { danger: true },
      cancelText: t("common.cancel"),
      onOk: () => remove(day, breakSlot),
    });
  }

  // Khung đang lưu: khóa các ô của đúng dòng đó
  let savingBreakId: string | null = null;
  if (setBreakService.isPending) {
    savingBreakId = setBreakService.variables.breakId;
  } else if (removeBreakService.isPending) {
    savingBreakId = removeBreakService.variables.breakId;
  }

  if (!hasBreak) {
    return (
      <Empty description={t("services.breaks.noBreaks")}>
        <Link to={`/manage/conferences/${conference.id}/days`}>{t("services.breaks.toDays")}</Link>
      </Empty>
    );
  }

  return (
    <Flex vertical gap="middle">
      {/* Nhắc: chưa có món nào / đã đóng đăng ký */}
      {!hasConsumable && <Alert type="info" showIcon message={t("services.breaks.noConsumable")} />}
      {isRegistrationClosed && hasOptionalBreak && (
        <Alert type="warning" showIcon message={t("services.breaks.closedWarning")} />
      )}

      {/* Mỗi ngày có khung nghỉ một thẻ */}
      {conference.days.map((day, index) =>
        day.breaks.length === 0 ? null : (
          <Card
            key={day.id}
            title={t("days.dayTitle", {
              number: index + 1,
              weekday: formatWeekday(day.date, i18n.language),
              date: formatDate(day.date, i18n.language),
            })}
          >
            <Table<ManagedBreakSlot>
              rowKey="id"
              dataSource={day.breaks}
              pagination={false}
              scroll={{ x: "max-content" }}
              columns={[
                {
                  key: "break",
                  title: t("services.breaks.columns.break"),
                  render: (_, breakSlot) => (
                    <Flex vertical>
                      <Typography.Text strong>{breakSlot.name}</Typography.Text>
                      <Typography.Text type="secondary">
                        {breakSlot.startTime} – {breakSlot.endTime}
                      </Typography.Text>
                    </Flex>
                  ),
                },
                {
                  key: "item",
                  title: t("services.breaks.columns.item"),
                  render: (_, breakSlot) => (
                    <Select
                      aria-label={t("services.breaks.itemOf", { name: breakSlot.name })}
                      value={breakSlot.serviceItemId ?? NO_SERVICE}
                      options={itemOptions}
                      disabled={isReadOnly || savingBreakId === breakSlot.id}
                      onChange={(serviceItemId: string) =>
                        changeItem(day, breakSlot, serviceItemId)
                      }
                      style={{ width: 220 }}
                    />
                  ),
                },
                {
                  key: "mode",
                  title: t("services.breaks.columns.mode"),
                  render: (_, breakSlot) => {
                    const serviceItemId = breakSlot.serviceItemId;
                    if (serviceItemId === null) {
                      return "—";
                    }

                    return (
                      <Segmented
                        value={breakSlot.isServiceOptional ? "optional" : "included"}
                        disabled={isReadOnly || savingBreakId === breakSlot.id}
                        options={[
                          { value: "included", label: t("services.breaks.included") },
                          { value: "optional", label: t("services.breaks.optional") },
                        ]}
                        onChange={(mode) =>
                          save(day, breakSlot, {
                            serviceItemId,
                            isServiceOptional: mode === "optional",
                          })
                        }
                      />
                    );
                  },
                },
                {
                  key: "vouchers",
                  title: t("services.breaks.columns.vouchers"),
                  align: "right",
                  render: (_, breakSlot) =>
                    breakSlot.serviceItemId === null ? "—" : breakSlot.voucherCount,
                },
              ]}
            />
          </Card>
        ),
      )}

      <Typography.Text type="secondary">{t("services.breaks.note")}</Typography.Text>
    </Flex>
  );
}
