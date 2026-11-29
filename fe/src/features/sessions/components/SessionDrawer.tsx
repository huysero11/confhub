// SessionDrawer.tsx — ngăn kéo bên phải để thêm / sửa phiên (UC08) và mời diễn giả (UC05).
// sessionId rỗng → thêm phiên; có → tải chi tiết phiên rồi vẽ form sửa + phần Diễn giả (cần
// quyền Speaker.Manage). Trang chỉ vẽ ngăn kéo khi đang mở.
import { Alert, Divider, Drawer, Grid, Skeleton } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { useAuthSession } from "@/features/auth/hooks/useAuthSession";
import { hasPermission, Permissions } from "@/features/auth/permissions";
import { SessionSpeakers } from "@/features/speakers/components/SessionSpeakers";
import { useSession } from "../hooks/useSessions";
import type { Track } from "../types";
import { SessionForm } from "./SessionForm";

type SessionDrawerProps = {
  conferenceId: string;
  sessionId?: string;
  tracks: Track[];
  // Thêm xong: trang đổi sessionId để ngăn kéo chuyển sang sửa phiên vừa tạo.
  onCreated: (sessionId: string) => void;
  onClose: () => void;
};

export function SessionDrawer({
  conferenceId,
  sessionId,
  tracks,
  onCreated,
  onClose,
}: SessionDrawerProps) {
  const { t } = useTranslation();
  const screens = Grid.useBreakpoint();

  // Màn nhỏ: ngăn kéo phủ hết chiều ngang (cỡ "large" rộng hơn màn điện thoại)
  const isSmallScreen = screens.md === false;

  return (
    <Drawer
      open
      size="large"
      width={isSmallScreen ? "100%" : undefined}
      title={sessionId ? t("sessions.editTitle") : t("sessions.addTitle")}
      onClose={onClose}
    >
      {sessionId ? (
        <EditSessionContent
          conferenceId={conferenceId}
          sessionId={sessionId}
          tracks={tracks}
          onClose={onClose}
        />
      ) : (
        <SessionForm
          conferenceId={conferenceId}
          tracks={tracks}
          onCreated={onCreated}
          onDeleted={onClose}
        />
      )}
    </Drawer>
  );
}

// ---------- SỬA PHIÊN ----------

type EditSessionContentProps = {
  conferenceId: string;
  sessionId: string;
  tracks: Track[];
  onClose: () => void;
};

// Helper của SessionDrawer (cùng file): tách riêng để chỉ gọi useSession khi đang sửa.
function EditSessionContent({ conferenceId, sessionId, tracks, onClose }: EditSessionContentProps) {
  const { t } = useTranslation();
  const authSession = useAuthSession();
  const sessionQuery = useSession(conferenceId, sessionId);
  const session = sessionQuery.data;

  if (!session) {
    return sessionQuery.error ? (
      <Alert type="error" showIcon message={getErrorMessage(t, sessionQuery.error)} />
    ) : (
      <Skeleton active />
    );
  }

  return (
    <>
      {/* key: đổi phiên → form mới với giá trị của phiên đó */}
      <SessionForm
        key={session.id}
        conferenceId={conferenceId}
        tracks={tracks}
        session={session}
        onCreated={() => undefined}
        onDeleted={onClose}
      />

      {/* Diễn giả của phiên */}
      {hasPermission(authSession?.user, Permissions.SpeakerManage) && (
        <>
          <Divider />
          <SessionSpeakers conferenceId={conferenceId} session={session} />
        </>
      )}
    </>
  );
}
