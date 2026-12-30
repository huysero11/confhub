// ShellASidebar.tsx — menu trái của trang quản lý, đổi theo route đang mở.
// Trang quản trị (/admin/*): mục "Tài khoản" kèm số chờ duyệt.
// Ngoài hội nghị: mục "Hội nghị". Trong /manage/conferences/:conferenceId: nút về danh sách,
// tên + trạng thái hội nghị, rồi các mục của hội nghị (ẩn mục người dùng không có quyền).
import { Badge, Flex, Menu, Typography, theme, type MenuProps } from "antd";
import {
  AppstoreOutlined,
  ArrowLeftOutlined,
  CalendarOutlined,
  CheckSquareOutlined,
  CoffeeOutlined,
  HomeOutlined,
  InfoCircleOutlined,
  ScheduleOutlined,
  TagsOutlined,
  TeamOutlined,
  UnorderedListOutlined,
  UserSwitchOutlined,
} from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { useLocation, useMatch, useNavigate } from "react-router";
import { useAccounts } from "@/features/accounts/hooks/useAccounts";
import { defaultAccountFilters } from "@/features/accounts/queryKeys";
import { useAuthSession } from "@/features/auth/hooks/useAuthSession";
import { hasPermission, Permissions } from "@/features/auth/permissions";
import { ConferenceStatusTag } from "@/features/conferences/components/ConferenceStatusTag";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { useConference } from "@/features/conferences/hooks/useConference";
import { useRegistrationCounts } from "@/features/registrations/hooks/useRegistrations";
import { usePublishedScheduleIssues } from "@/features/schedule/hooks/usePublishedScheduleIssues";
import { usePendingEquipmentCount } from "@/features/services/hooks/useServices";

type ShellASidebarProps = {
  // Sider đang thu gọn: chỉ còn icon, ẩn tên hội nghị.
  isCollapsed?: boolean;
  // Gọi sau khi chọn mục (Drawer ở màn nhỏ dùng để tự đóng).
  onNavigate?: () => void;
};

const conferencesPath = "/manage/conferences";
const accountsPath = "/admin/accounts";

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

  // Trang quản trị
  if (location.pathname.startsWith("/admin")) {
    return <AdminMenu onOpenPath={openPath} />;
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

// ---------- MENU QUẢN TRỊ ----------

type AdminMenuProps = {
  onOpenPath: (path: string) => void;
};

// Tách component riêng để chỉ tải số chờ duyệt khi đang ở trang quản trị.
function AdminMenu({ onOpenPath }: AdminMenuProps) {
  const { t } = useTranslation();
  // Dùng chung lần tải với tab Chờ duyệt của màn Tài khoản.
  const pendingCount = useAccounts(defaultAccountFilters).data?.pendingCount ?? 0;

  const items: MenuProps["items"] = [
    {
      key: accountsPath,
      icon: <UserSwitchOutlined />,
      label: (
        <Flex justify="space-between" align="center" gap="small">
          {t("shellA.accounts")}
          <Badge count={pendingCount} />
        </Flex>
      ),
    },
  ];

  return (
    <Menu
      mode="inline"
      aria-label={t("shellA.menuLabel")}
      items={items}
      selectedKeys={[accountsPath]}
      onClick={({ key }) => onOpenPath(key)}
      style={{ borderInlineEnd: "none" }}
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
  const canManageRegistrations = hasPermission(session?.user, Permissions.RegistrationManage);
  // Số đăng ký chờ duyệt cho Badge ở mục Đăng ký (dùng chung lần tải với màn Đăng ký).
  const registrationCounts = useRegistrationCounts(conferenceId, canManageRegistrations);
  const canManageSchedule = hasPermission(session?.user, Permissions.ScheduleManage);
  // Chấm đỏ ở mục Lịch khi bản đang công bố có vi phạm / phiên chưa có giờ do dữ liệu đổi (BR78).
  const publishedScheduleIssues = usePublishedScheduleIssues(conferenceId, canManageSchedule);
  const canManageServices = hasPermission(session?.user, Permissions.ServiceManage);
  // Số yêu cầu thiết bị chờ duyệt cho Badge ở mục Dịch vụ (dùng chung lần tải với màn Dịch vụ).
  const pendingEquipmentCount = usePendingEquipmentCount(conferenceId, canManageServices);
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

  if (hasPermission(session?.user, Permissions.TicketManage)) {
    items.push({
      key: `${conferencePath}/tickets`,
      icon: <TagsOutlined />,
      label: t("shellA.tickets"),
    });
  }

  if (canManageRegistrations) {
    items.push({
      key: `${conferencePath}/registrations`,
      icon: <CheckSquareOutlined />,
      label: (
        <Flex justify="space-between" align="center" gap="small">
          {t("shellA.registrations")}
          <Badge count={registrationCounts?.pending ?? 0} />
        </Flex>
      ),
    });
  }

  if (canManageSchedule) {
    items.push({
      key: `${conferencePath}/schedule`,
      icon: <ScheduleOutlined />,
      label: (
        <Flex justify="space-between" align="center" gap="small">
          {t("shellA.schedule")}
          {publishedScheduleIssues?.hasIssues && (
            <Badge status="error" aria-label={t("shellA.scheduleIssues")} />
          )}
        </Flex>
      ),
    });
  }

  if (canManageServices) {
    items.push({
      key: `${conferencePath}/services`,
      icon: <CoffeeOutlined />,
      label: (
        <Flex justify="space-between" align="center" gap="small">
          {t("shellA.services")}
          <Badge count={pendingEquipmentCount} />
        </Flex>
      ),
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
