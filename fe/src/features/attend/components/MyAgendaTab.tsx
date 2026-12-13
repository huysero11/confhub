// MyAgendaTab.tsx — tab "Lịch của tôi" của trang đăng ký (UC18, BR83, BR84): phiên quan tâm theo ngày, giờ, phòng;
// cặp trùng giờ nền vàng + "Trùng giờ với «…»", đầu tab đếm số cặp; bấm sao để bỏ phiên (gửi lại cả bộ phiên quan
// tâm — PUT …/interests). Chưa công bố: danh sách phiên quan tâm không giờ.
import { Alert, App, Button, Card, Empty, Flex, Skeleton, Typography, theme } from "antd";
import { StarFilled } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { Link, useNavigate } from "react-router";
import { formatWeekdayShort } from "@/features/conferences/dateText";
import { getSessionTitle } from "@/features/sessions/sessionText";
import { getTrackColorByIndex } from "@/features/sessions/trackColors";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useMyAgenda } from "../hooks/useMyRegistrations";
import { useUpdateInterests } from "../hooks/useRegistrationMutations";
import type { AgendaDay, AgendaItem, MyRegistration } from "../types";

type MyAgendaTabProps = {
  registration: MyRegistration;
};

export function MyAgendaTab({ registration }: MyAgendaTabProps) {
  const { t, i18n } = useTranslation();
  const { message } = App.useApp();
  const navigate = useNavigate();
  const conferenceId = registration.conferenceId;
  const agendaQuery = useMyAgenda(conferenceId);
  const updateInterests = useUpdateInterests(conferenceId);
  const agenda = agendaQuery.data;

  if (!agenda) {
    return agendaQuery.error ? (
      <Alert type="error" showIcon message={getErrorMessage(t, agendaQuery.error)} />
    ) : (
      <Skeleton active />
    );
  }

  // ---------- BỎ SAO ----------

  function removeInterest(sessionId: string) {
    const nextIds = registration.interestSessionIds.filter((id) => id !== sessionId);
    updateInterests.mutate(nextIds, {
      onSuccess: () => void message.success(t("attend.agenda.removed")),
      onError: (failure) => void message.error(getErrorMessage(t, failure)),
    });
  }

  // "Trùng giờ với «A», «B»" — tên các phiên trùng trong cùng ngày.
  function getConflictText(item: AgendaItem, day: AgendaDay) {
    const titles: string[] = [];
    for (const other of day.items) {
      if (item.conflictsWith.includes(other.sessionId)) {
        titles.push(getSessionTitle(other, i18n.language));
      }
    }
    return t("attend.agenda.conflictWith", { titles: titles.join("», «") });
  }

  const hasNoInterests = agenda.days.length === 0 && agenda.unscheduled.length === 0;
  const canRemove = agenda.canEditInterests && !updateInterests.isPending;

  return (
    <Flex vertical gap="middle">
      {/* Nhắc: đăng ký chưa duyệt / chưa công bố / số cặp trùng giờ */}
      {agenda.registrationStatus !== "Approved" && (
        <Alert type="info" showIcon message={t("attend.agenda.notApproved")} />
      )}
      {!hasNoInterests && !agenda.isScheduled && (
        <Alert type="info" showIcon message={t("attend.agenda.notPublished")} />
      )}
      {!hasNoInterests && agenda.isScheduled && agenda.conflictPairCount > 0 && (
        <Alert
          type="warning"
          showIcon
          message={t("attend.agenda.conflicts", { count: agenda.conflictPairCount })}
        />
      )}
      {!hasNoInterests && agenda.isScheduled && agenda.conflictPairCount === 0 && (
        <Alert type="success" showIcon message={t("attend.agenda.noConflicts")} />
      )}

      {/* Chưa quan tâm phiên nào */}
      {hasNoInterests && (
        <Card>
          <Empty description={t("attend.agenda.empty")}>
            <Button type="primary" onClick={() => void navigate(`/conferences/${conferenceId}`)}>
              {t("attend.agenda.viewProgram")}
            </Button>
          </Empty>
        </Card>
      )}

      {/* Mỗi ngày một thẻ: giờ, vạch màu track, tiêu đề, phòng · diễn giả, trùng giờ, sao */}
      {agenda.days.map((day) => (
        <Card
          key={day.date}
          size="small"
          title={formatWeekdayShort(day.date, i18n.language)}
          styles={{ body: { padding: 0 } }}
        >
          {day.items.map((item, index) => (
            <AgendaRow
              key={item.sessionId}
              isFirst={index === 0}
              title={getSessionTitle(item, i18n.language)}
              colorIndex={item.colorIndex}
              timeText={item.startTime.slice(0, 5)}
              endTimeText={item.endTime.slice(0, 5)}
              detailText={[item.roomName, ...item.speakerNames].join(" · ")}
              conflictText={item.conflictsWith.length > 0 ? getConflictText(item, day) : null}
              canRemove={canRemove}
              onRemove={() => removeInterest(item.sessionId)}
            />
          ))}
        </Card>
      ))}

      {/* Phiên chưa có giờ (chưa công bố / bản công bố chưa xếp) */}
      {agenda.unscheduled.length > 0 && (
        <Card
          size="small"
          title={
            agenda.isScheduled ? t("attend.agenda.unscheduledTitle") : t("attend.interestsTitle")
          }
          styles={{ body: { padding: 0 } }}
        >
          {agenda.unscheduled.map((item, index) => (
            <AgendaRow
              key={item.sessionId}
              isFirst={index === 0}
              title={getSessionTitle(item, i18n.language)}
              colorIndex={item.colorIndex}
              timeText={null}
              endTimeText={null}
              detailText={[
                t("browse.minutes", { minutes: item.durationMinutes }),
                ...item.speakerNames,
              ].join(" · ")}
              conflictText={null}
              canRemove={canRemove}
              onRemove={() => removeInterest(item.sessionId)}
            />
          ))}
        </Card>
      )}

      {!hasNoInterests && (
        <Link to={`/conferences/${conferenceId}`}>{t("attend.agenda.toProgram")}</Link>
      )}
    </Flex>
  );
}

// ---------- MỘT DÒNG ----------

type AgendaRowProps = {
  isFirst: boolean;
  title: string;
  colorIndex: number | null;
  // null: phiên chưa có giờ
  timeText: string | null;
  endTimeText: string | null;
  detailText: string;
  conflictText: string | null;
  canRemove: boolean;
  onRemove: () => void;
};

// Helper của MyAgendaTab (cùng file): một phiên; trùng giờ thì nền vàng.
function AgendaRow({
  isFirst,
  title,
  colorIndex,
  timeText,
  endTimeText,
  detailText,
  conflictText,
  canRemove,
  onRemove,
}: AgendaRowProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const trackColor =
    colorIndex === null ? token.colorTextQuaternary : getTrackColorByIndex(colorIndex);

  return (
    <Flex
      gap="middle"
      align="flex-start"
      style={{
        padding: `${token.paddingSM}px ${token.padding}px`,
        borderTop: isFirst ? undefined : `${token.lineWidth}px solid ${token.colorSplit}`,
        background: conflictText ? token.colorWarningBg : undefined,
      }}
    >
      {/* Giờ bắt đầu / kết thúc */}
      {timeText && (
        <Flex vertical style={{ width: 56, flexShrink: 0 }}>
          <Typography.Text strong>{timeText}</Typography.Text>
          <Typography.Text type="secondary">{endTimeText}</Typography.Text>
        </Flex>
      )}

      {/* Vạch màu track */}
      <span
        aria-hidden
        style={{
          alignSelf: "stretch",
          width: token.lineWidthBold * 2,
          flexShrink: 0,
          borderRadius: token.borderRadiusXS,
          background: trackColor,
        }}
      />

      {/* Tiêu đề, phòng · diễn giả, trùng giờ */}
      <Flex vertical flex={1} style={{ minWidth: 0 }}>
        <Typography.Text strong>{title}</Typography.Text>
        <Typography.Text type="secondary">{detailText}</Typography.Text>
        {conflictText && <Typography.Text type="warning">{conflictText}</Typography.Text>}
      </Flex>

      {/* Sao: bấm để bỏ khỏi lịch */}
      <Button
        type="text"
        aria-pressed
        aria-label={t("attend.agenda.removeInterest", { title })}
        title={t("attend.agenda.removeInterest", { title })}
        disabled={!canRemove}
        icon={<StarFilled style={{ color: canRemove ? token.colorPrimary : undefined }} />}
        onClick={onRemove}
      />
    </Flex>
  );
}
