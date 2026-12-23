// UserMenu.tsx — component menu người dùng ở header của Shell A và Shell B.
// Hiện tên, email, vai trò, mục "Đăng ký của tôi", "Lời mời trình bày" (mọi người — diễn giả không phải vai trò),
// "Trang quản lý" (khi có quyền quản lý hội nghị), "Quản trị" (khi có quyền quản lý tài khoản) và đăng xuất.
import { Avatar, Button, Dropdown, Space, Typography, theme, type MenuProps } from "antd";
import { UserOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import { useAuthSession } from "../hooks/useAuthSession";
import { useLogout } from "../hooks/useLogout";
import { hasPermission, Permissions } from "../permissions";

export function UserMenu() {
  // Phiên hiện tại và hook đăng xuất
  const session = useAuthSession();
  const logout = useLogout();
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const navigate = useNavigate();

  // Chỉ hiện menu khi có phiên đăng nhập
  if (!session) {
    return null;
  }

  // Thông tin tài khoản
  const items: MenuProps["items"] = [
    { key: "email", label: session.user.email, disabled: true },
    { key: "role", label: t(`role.${session.user.role}.name`), disabled: true },
    { type: "divider" },
  ];

  // Đăng ký tham dự của tôi: ai đăng nhập cũng đăng ký được
  items.push({
    key: "registrations",
    label: t("auth.userMenu.myRegistrations"),
    onClick: () => void navigate("/me/registrations"),
  });

  // Lời mời trình bày: ai cũng có thể được BTC mời làm diễn giả
  items.push({
    key: "speaking",
    label: t("auth.userMenu.speaking"),
    onClick: () => void navigate("/me/speaking"),
  });

  // Lối vào trang quản lý (Shell A) cho người có quyền
  if (hasPermission(session.user, Permissions.ConferenceManage)) {
    items.push({
      key: "manage",
      label: t("auth.userMenu.manage"),
      onClick: () => void navigate("/manage/conferences"),
    });
  }

  // Lối vào trang quản trị cho quản trị viên
  if (hasPermission(session.user, Permissions.AccountManage)) {
    items.push({
      key: "admin",
      label: t("auth.userMenu.admin"),
      onClick: () => void navigate("/admin/accounts"),
    });
  }

  items.push({ type: "divider" });

  // Mục đăng xuất
  items.push({
    key: "logout",
    label: t("auth.userMenu.logout"),
    danger: true,
    disabled: logout.isPending,
    onClick: () => {
      // Gửi yêu cầu đăng xuất
      if (!logout.isPending) {
        logout.mutate();
      }
    },
  });

  return (
    <Dropdown trigger={["click"]} menu={{ items }}>
      {/* Nút mở menu: ảnh đại diện và tên người dùng */}
      <Button
        type="text"
        loading={logout.isPending}
        aria-label={t("auth.userMenu.label", { name: session.user.fullName })}
      >
        <Space>
          <Avatar size="small" icon={<UserOutlined />} />
          <Typography.Text ellipsis style={{ maxWidth: token.screenXS / 3 }}>
            {session.user.fullName}
          </Typography.Text>
        </Space>
      </Button>
    </Dropdown>
  );
}
