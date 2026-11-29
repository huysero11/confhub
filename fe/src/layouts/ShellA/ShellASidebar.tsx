// ShellASidebar.tsx — menu trái của trang quản lý, đổi theo route đang mở.
// Ngoài hội nghị: mục "Hội nghị". Trong /manage/conferences/:conferenceId: nút về danh sách,
// tên + trạng thái hội nghị, rồi các mục của hội nghị (ẩn mục người dùng không có quyền).
import { Flex, Menu, Typography, theme, type MenuProps } from "antd";
import {
  AppstoreOutlined,
  ArrowLeftOutlined,
  CalendarOutlined,
  HomeOutlined,
  InfoCircleOutlined,
  TeamOutlined,
  UnorderedListOutlined,
} from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { useLocation, useMatch, useNavigate } from "react-router";
import { useAuthSession } from "@/features/auth/hooks/useAuthSession";
import { hasPermission, Permissions } from "@/features/auth/permissions";
import { ConferenceStatusTag } from "@/features/conferences/components/ConferenceStatusTag";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { useConference } from "@/features/conferences/hooks/useConference";

type ShellASidebarProps = {
  // Sider đang thu gọn: chỉ còn icon, ẩn tên hội nghị.
  isCollapsed?: boolean;
  // Gọi sau khi chọn mục (Drawer ở màn nhỏ dùng để tự đóng).
  onNavigate?: () => void;
};

const conferencesPath = "/manage/conferences";

export function ShellASidebar({ isCollapsed = false, onNavigate }: ShellASidebarProps) {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();
  const match = useMatch(`${conferencesPath}/:conferenceId/*`);

  // "new" là trang Tạo hội nghị, không phải id của một hội nghị.
  const conferenceId = match?.params.conferenceId;
  const isInsideConference = conferenceId !== undefined && conferenceId !== "new";

  function openPath(path: string) {
    void navigate(path);
    onNavigate?.();
  }

  // Ngoài hội nghị
  if (!isInsideConference) {
    const items: MenuProps["items"] = [
      { key: conferencesPath, icon: <AppstoreOutlined />, label: t("shellA.conferences") },
    ];

    return (
      <Menu
        mode="inline"
        aria-label={t("shellA.menuLabel")}
        items={items}
        selectedKeys={[conferencesPath]}
        onClick={({ key }) => openPath(key)}
        style={{ borderInlineEnd: "none" }}
      />
    );
  }

  return (
    <ConferenceMenu
      conferenceId={conferenceId}
      selectedPath={location.pathname}
      isCollapsed={isCollapsed}
      onOpenPath={openPath}
    />
  );
}

// ---------- MENU TRONG MỘT HỘI NGHỊ ----------

type ConferenceMenuProps = {
  conferenceId: string;
  selectedPath: string;
  isCollapsed: boolean;
  onOpenPath: (path: string) => void;
};

// Tách component riêng để chỉ gọi useConference khi đang ở trong một hội nghị.
function ConferenceMenu({
  conferenceId,
  selectedPath,
  isCollapsed,
  onOpenPath,
}: ConferenceMenuProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const session = useAuthSession();
  const conference = useConference(conferenceId).data;
  const conferencePath = `${conferencesPath}/${conferenceId}`;

  // Các mục của hội nghị (ẩn mục người dùng không có quyền)
  const items: MenuProps["items"] = [
    { key: conferencesPath, icon: <ArrowLeftOutlined />, label: t("shellA.allConferences") },
    { type: "divider" },
    { key: conferencePath, icon: <InfoCircleOutlined />, label: t("shellA.overview") },
    { key: `${conferencePath}/days`, icon: <CalendarOutlined />, label: t("shellA.days") },
  ];

  if (hasPermission(session?.user, Permissions.RoomManage)) {
    items.push({
      key: `${conferencePath}/rooms`,
      icon: <HomeOutlined />,
      label: t("shellA.rooms"),
    });
  }

  if (hasPermission(session?.user, Permissions.SessionManage)) {
    items.push({
      key: `${conferencePath}/sessions`,
      icon: <UnorderedListOutlined />,
      label: t("shellA.sessions"),
    });
  }

  if (hasPermission(session?.user, Permissions.SpeakerManage)) {
    items.push({
      key: `${conferencePath}/speakers`,
      icon: <TeamOutlined />,
      label: t("shellA.speakers"),
    });
  }

  return (
    <Flex vertical>
      {/* Tên và trạng thái hội nghị */}
      {!isCollapsed && conference && (
        <Flex vertical gap="small" style={{ padding: token.paddingMD }}>
          <Typography.Text strong ellipsis={{ tooltip: true }}>
            {getConferenceName(conference, i18n.language)}
          </Typography.Text>
          <div>
            <ConferenceStatusTag status={conference.status} />
          </div>
        </Flex>
      )}

      {/* Các mục điều hướng */}
      <Menu
        mode="inline"
        aria-label={t("shellA.menuLabel")}
        items={items}
        selectedKeys={[selectedPath]}
        onClick={({ key }) => onOpenPath(key)}
        style={{ borderInlineEnd: "none" }}
      />
    </Flex>
  );
}
