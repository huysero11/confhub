// InterestPicker.tsx — chọn phiên quan tâm theo nhóm track (UC13), dùng ở Form đăng ký và Chi tiết đăng ký.
// Đặt trong <Form.Item name="sessionIds"> (Form truyền value / onChange) hoặc dùng độc lập.
import { Checkbox, Flex, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { TrackSwatch } from "@/features/browse/components/TrackSwatch";
import { groupSessionsByTrack } from "@/features/browse/programGroups";
import type { Program } from "@/features/browse/types";
import { getSessionTitle } from "@/features/sessions/sessionText";

type InterestPickerProps = {
  program: Program;
  value?: string[];
  onChange?: (sessionIds: string[]) => void;
  disabled?: boolean;
};

export function InterestPicker({
  program,
  value = [],
  onChange,
  disabled = false,
}: InterestPickerProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const groups = groupSessionsByTrack(
    program,
    i18n.language,
    t("browse.otherTrack"),
    token.colorTextQuaternary,
  );

  function toggle(sessionId: string, isChecked: boolean) {
    const nextIds = value.filter((id) => id !== sessionId);
    if (isChecked) {
      nextIds.push(sessionId);
    }

    onChange?.(nextIds);
  }

  if (groups.length === 0) {
    return <Typography.Text type="secondary">{t("browse.noSessions")}</Typography.Text>;
  }

  return (
    <Flex vertical gap="middle">
      {groups.map((group) => (
        <Flex key={group.key} vertical gap="small">
          {/* Tên track (ô màu) */}
          <Flex align="center" gap="small">
            <TrackSwatch color={group.color} />
            <Typography.Text strong>{group.name}</Typography.Text>
          </Flex>

          {/* Các phiên của track */}
          {group.sessions.map((session) => (
            <Checkbox
              key={session.id}
              checked={value.includes(session.id)}
              disabled={disabled}
              onChange={(event) => toggle(session.id, event.target.checked)}
            >
              {getSessionTitle(session, i18n.language)}{" "}
              <Typography.Text type="secondary">
                · {t("browse.minutes", { minutes: session.durationMinutes })}
              </Typography.Text>
            </Checkbox>
          ))}
        </Flex>
      ))}
    </Flex>
  );
}
