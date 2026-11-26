// ShellAHeader.tsx — thanh trên cùng của Shell A (trang quản lý).
// Chứa: nút mở sidebar (chỉ màn nhỏ), tên ứng dụng (link về trang chủ); bên phải đổi ngôn ngữ,
// đổi nền và menu tài khoản (trang quản lý luôn đã đăng nhập).
import { Button, Flex, Layout, theme } from "antd";
import { MenuOutlined } from "@ant-design/icons";
import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import { LanguageToggle } from "@/components/LanguageToggle";
import { ThemeToggle } from "@/components/ThemeToggle";
import { UserMenu } from "@/features/auth/components/UserMenu";

type ShellAHeaderProps = {
  showMenuButton: boolean;
  onMenuClick: () => void;
};

export function ShellAHeader({ showMenuButton, onMenuClick }: ShellAHeaderProps) {
  const { t } = useTranslation();
  const { token } = theme.useToken();

  return (
    <Layout.Header
      style={{
        display: "flex",
        alignItems: "center",
        justifyContent: "space-between",
        // Màn hẹp: nhóm nút bên phải xuống dòng thay vì tràn ra ngoài (giống Shell B)
        flexWrap: "wrap",
        gap: token.marginSM,
        height: "auto",
        paddingBlock: token.paddingSM,
        paddingInline: token.paddingLG,
        lineHeight: token.lineHeight,
        // Header của antd mặc định nền xanh đậm → đổi sang màu bề mặt theo nền sáng / tối.
        background: token.colorBgContainer,
        borderBottom: `${token.lineWidth}px ${token.lineType} ${token.colorBorder}`,
      }}
    >
      {/* Nút mở sidebar và tên ứng dụng */}
      <Flex align="center" gap="small">
        {showMenuButton && (
          <Button
            type="text"
            icon={<MenuOutlined />}
            aria-label={t("shellA.openMenu")}
            onClick={onMenuClick}
          />
        )}
        <Link
          to="/"
          style={{
            color: token.colorPrimary,
            fontSize: token.fontSizeHeading4,
            fontWeight: token.fontWeightStrong,
          }}
        >
          {t("app.name")}
        </Link>
      </Flex>

      {/* Tùy chọn hiển thị và menu tài khoản */}
      <Flex align="center" gap="small" wrap>
        <LanguageToggle />
        <ThemeToggle />
        <UserMenu />
      </Flex>
    </Layout.Header>
  );
}
