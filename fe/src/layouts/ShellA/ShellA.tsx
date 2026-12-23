// ShellA.tsx — khung Shell A cho các trang quản lý (/manage/*) và quản trị (/admin/*): header + sidebar + vùng nội dung.
// Màn rộng: sidebar cố định bên trái, thu gọn được. Màn nhỏ (< md): sidebar nằm trong Drawer,
// mở bằng nút ở header.
import { useState } from "react";
import { Drawer, Grid, Layout, theme } from "antd";
import { useTranslation } from "react-i18next";
import { Outlet } from "react-router";
import { ShellAHeader } from "@/layouts/ShellA/ShellAHeader";
import { ShellASidebar } from "@/layouts/ShellA/ShellASidebar";

export function ShellA() {
  const { t } = useTranslation();
  const { token } = theme.useToken();
  const screens = Grid.useBreakpoint();
  const [isSiderCollapsed, setIsSiderCollapsed] = useState(false);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);

  // Lần vẽ đầu antd chưa đo màn hình (md chưa có giá trị) → coi là màn rộng.
  const isSmallScreen = screens.md === false;

  return (
    <Layout style={{ minHeight: "100vh" }}>
      <ShellAHeader showMenuButton={isSmallScreen} onMenuClick={() => setIsDrawerOpen(true)} />

      <Layout>
        {/* Sidebar cố định ở màn rộng */}
        {!isSmallScreen && (
          <Layout.Sider
            theme="light"
            collapsible
            collapsed={isSiderCollapsed}
            onCollapse={setIsSiderCollapsed}
            width={token.screenXS / 2}
            style={{
              borderInlineEnd: `${token.lineWidth}px ${token.lineType} ${token.colorBorder}`,
            }}
          >
            <ShellASidebar isCollapsed={isSiderCollapsed} />
          </Layout.Sider>
        )}

        {/* Sidebar trong Drawer ở màn nhỏ, chọn mục xong thì đóng */}
        {isSmallScreen && (
          <Drawer
            placement="left"
            title={t("app.name")}
            open={isDrawerOpen}
            onClose={() => setIsDrawerOpen(false)}
            styles={{ body: { padding: 0 } }}
          >
            <ShellASidebar onNavigate={() => setIsDrawerOpen(false)} />
          </Drawer>
        )}

        {/* Trang con */}
        <Layout.Content style={{ padding: token.paddingLG }}>
          <div style={{ maxWidth: token.screenXL, marginInline: "auto" }}>
            <Outlet />
          </div>
        </Layout.Content>
      </Layout>
    </Layout>
  );
}
