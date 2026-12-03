// RegistrationCard.tsx — thẻ "Đăng ký tham dự" ở Tổng quan (UC09): đổi theo trạng thái hiệu lực của hội nghị.
// Nháp: điều kiện mở + nút Mở đăng ký · Đang nhận: số chỗ, chờ duyệt, danh sách chờ, đếm ngược + Gia hạn,
// Đóng ngay · Đã đóng: tóm tắt + Mở lại · Đã xếp lịch / kết thúc: chỉ tóm tắt (thao tác thuộc G5).
import { useState, type ReactNode } from "react";
import { App, Button, Card, Col, Flex, Popconfirm, Row, Typography, theme } from "antd";
import { CheckCircleFilled, CloseCircleFilled, ExclamationCircleFilled } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import { StatCard } from "@/components/StatCard";
import { useAuthSession } from "@/features/auth/hooks/useAuthSession";
import { hasPermission, Permissions } from "@/features/auth/permissions";
import { useRegistrationCounts } from "@/features/registrations/hooks/useRegistrations";
import { useTicketTypes } from "@/features/ticketTypes/hooks/useTicketTypes";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useCloseRegistration } from "../hooks/useRegistrationOpening";
import type { ConferenceDetail } from "../types";
import { fromVenueIso, venueNow } from "../venueTime";
import { OpenRegistrationModal, type OpenRegistrationMode } from "./OpenRegistrationModal";

const DEADLINE_FORMAT = "HH:mm DD/MM/YYYY";

type RegistrationCardProps = {
  conference: ConferenceDetail;
  // undefined khi số liệu phiên chưa tải xong.
  sessionCount: number | undefined;
};

export function RegistrationCard({ conference, sessionCount }: RegistrationCardProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const { message } = App.useApp();
  const session = useAuthSession();
  const canManageTickets = hasPermission(session?.user, Permissions.TicketManage);
  const canManageRegistrations = hasPermission(session?.user, Permissions.RegistrationManage);
  const ticketTypes = useTicketTypes(conference.id, canManageTickets).data;
  const counts = useRegistrationCounts(conference.id, canManageRegistrations);
  const closeRegistration = useCloseRegistration(conference.id);
  const [openMode, setOpenMode] = useState<OpenRegistrationMode | null>(null);
  const conferencePath = `/manage/conferences/${conference.id}`;
  const closeAt = fromVenueIso(conference.registrationCloseAt);

  // ---------- TỔNG HỢP LOẠI VÉ ----------

  let quotaTotal = 0;
  let heldTotal = 0;
  for (const ticketType of ticketTypes ?? []) {
    quotaTotal += ticketType.quota;
    heldTotal += ticketType.heldCount;
  }

  // ---------- ĐÓNG NGAY ----------

  async function close() {
    try {
      await closeRegistration.mutateAsync();
      void message.success(t("registrationCard.closeDone"));
    } catch (failure) {
      void message.error(getErrorMessage(t, failure));
    }
  }

  // ---------- NỘI DUNG THEO TRẠNG THÁI ----------

  // "còn 1 ngày 7 giờ" / "còn 3 giờ 20 phút" / "còn 15 phút".
  function getTimeLeftText() {
    const minutesLeft = Math.max(0, closeAt.diff(venueNow(), "minute"));
    const days = Math.floor(minutesLeft / (24 * 60));
    const hours = Math.floor((minutesLeft % (24 * 60)) / 60);
    const minutes = minutesLeft % 60;

    if (days > 0) {
      return t("registrationCard.leftDays", { days, hours });
    }
    if (hours > 0) {
      return t("registrationCard.leftHours", { hours, minutes });
    }

    return t("registrationCard.leftMinutes", { minutes });
  }

  function renderDraft() {
    const hasSessions = sessionCount !== undefined && sessionCount > 0;
    // Không có quyền xem vé thì không chặn nút — backend vẫn kiểm NoTicketTypes.
    const hasTicketTypes = canManageTickets ? (ticketTypes?.length ?? 0) > 0 : true;
    const isDeadlineAhead = closeAt.isAfter(venueNow());

    return (
      <Flex vertical gap="middle">
        <Flex vertical gap="small">
          {/* Điều kiện 1: có phiên */}
          <Condition isMet={hasSessions}>
            {hasSessions ? (
              t("registrationCard.hasSessions", { count: sessionCount })
            ) : (
              <>
                {t("registrationCard.noSessions")}{" "}
                <Link to={`${conferencePath}/sessions`}>{t("registrationCard.addSession")}</Link>
              </>
            )}
          </Condition>

          {/* Điều kiện 2: có loại vé */}
          {ticketTypes && (
            <Condition isMet={ticketTypes.length > 0}>
              {ticketTypes.length > 0 ? (
                t("registrationCard.hasTicketTypes", {
                  count: ticketTypes.length,
                  seats: quotaTotal,
                })
              ) : (
                <>
                  {t("registrationCard.noTicketTypes")}{" "}
                  <Link to={`${conferencePath}/tickets`}>
                    {t("registrationCard.addTicketType")}
                  </Link>
                </>
              )}
            </Condition>
          )}

          {/* Hạn đăng ký: đã qua thì không chặn, chỉ nhắc chọn hạn mới khi mở */}
          <Condition isMet={isDeadlineAhead} isWarning={!isDeadlineAhead}>
            {isDeadlineAhead
              ? t("registrationCard.deadlineAhead", { deadline: closeAt.format(DEADLINE_FORMAT) })
              : t("registrationCard.deadlinePassed", {
                  deadline: closeAt.format(DEADLINE_FORMAT),
                })}
          </Condition>
        </Flex>

        <Typography.Text type="secondary">{t("registrationCard.openNote")}</Typography.Text>
        <div>
          <Button
            type="primary"
            disabled={!hasSessions || !hasTicketTypes}
            onClick={() => setOpenMode("open")}
          >
            {t("registrationCard.open")}
          </Button>
        </div>
      </Flex>
    );
  }

  function renderOpen() {
    return (
      <Flex vertical gap="middle">
        {/* Số chỗ đã giữ, chờ duyệt, danh sách chờ, đếm ngược tới hạn */}
        <Row gutter={[token.marginMD, token.marginMD]}>
          {ticketTypes && (
            <Col xs={12} lg={6}>
              <StatCard
                value={`${heldTotal} / ${quotaTotal}`}
                label={t("registrationCard.heldSeats")}
              />
            </Col>
          )}
          {counts && (
            <>
              <Col xs={12} lg={6}>
                <StatCard value={counts.pending} label={t("registrations.status.Pending")} />
              </Col>
              <Col xs={12} lg={6}>
                <StatCard value={counts.waitlisted} label={t("registrations.status.Waitlisted")} />
              </Col>
            </>
          )}
          <Col xs={12} lg={6}>
            <StatCard
              value={getTimeLeftText()}
              label={t("registrationCard.until", { deadline: closeAt.format(DEADLINE_FORMAT) })}
            />
          </Col>
        </Row>

        {/* Gia hạn, đóng ngay, sang màn duyệt */}
        <Flex gap="small" wrap align="center">
          <Button onClick={() => setOpenMode("extend")}>{t("registrationCard.extend")}</Button>
          <Popconfirm
            title={t("registrationCard.closeTitle")}
            description={t("registrationCard.closeDescription")}
            okText={t("registrationCard.close")}
            cancelText={t("common.cancel")}
            okButtonProps={{ danger: true }}
            onConfirm={close}
          >
            <Button danger loading={closeRegistration.isPending}>
              {t("registrationCard.close")}
            </Button>
          </Popconfirm>
          {canManageRegistrations && (
            <Link to={`${conferencePath}/registrations`}>{t("registrationCard.review")}</Link>
          )}
        </Flex>
      </Flex>
    );
  }

  function renderClosed() {
    return (
      <Flex vertical gap="middle">
        <Typography.Text>
          {t("registrationCard.closedAt", { deadline: closeAt.format(DEADLINE_FORMAT) })}
          {counts &&
            ` · ${t("registrationCard.closedCounts", {
              approved: counts.approved,
              waitlisted: counts.waitlisted,
            })}`}{" "}
          {t("registrationCard.interestsLocked")}
        </Typography.Text>
        <div>
          <Button type="primary" onClick={() => setOpenMode("reopen")}>
            {t("registrationCard.reopen")}
          </Button>
        </div>
      </Flex>
    );
  }

  let content: ReactNode;
  switch (conference.status) {
    case "Draft":
      content = renderDraft();
      break;
    case "RegistrationOpen":
      content = renderOpen();
      break;
    case "RegistrationClosed":
      content = renderClosed();
      break;
    default:
      content = <Typography.Text>{t("registrationCard.scheduled")}</Typography.Text>;
  }

  return (
    <Card title={t("registrationCard.title")}>
      {content}

      {/* Hộp chọn hạn: mở / gia hạn / mở lại */}
      {openMode && (
        <OpenRegistrationModal
          conference={conference}
          mode={openMode}
          onClose={() => setOpenMode(null)}
        />
      )}
    </Card>
  );
}

// ---------- DÒNG ĐIỀU KIỆN ----------

type ConditionProps = {
  isMet: boolean;
  // Chưa đạt nhưng không chặn (vd hạn đã qua): biểu tượng cảnh báo thay vì dấu ✕.
  isWarning?: boolean;
  children: ReactNode;
};

// Helper của RegistrationCard (cùng file): một dòng ✓ xanh / ✕ đỏ / ! vàng + nội dung.
function Condition({ isMet, isWarning = false, children }: ConditionProps) {
  const { token } = theme.useToken();

  let icon = <CloseCircleFilled style={{ color: token.colorError }} />;
  if (isMet) {
    icon = <CheckCircleFilled style={{ color: token.colorSuccess }} />;
  } else if (isWarning) {
    icon = <ExclamationCircleFilled style={{ color: token.colorWarning }} />;
  }

  return (
    <Flex gap="small" align="baseline">
      {icon}
      <Typography.Text>{children}</Typography.Text>
    </Flex>
  );
}
