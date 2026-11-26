// RequirePermission.tsx — chặn trang cần quyền: thiếu quyền thì chuyển sang trang 403.
// Đặt bên trong RequireAuth (lúc này chắc chắn đã có phiên). Backend vẫn tự kiểm quyền mỗi API.
import type { ReactNode } from "react";
import { Navigate } from "react-router";
import { useAuthSession } from "../hooks/useAuthSession";
import { hasPermission, type Permission } from "../permissions";

type RequirePermissionProps = {
  permission: Permission;
  children: ReactNode;
};

export function RequirePermission({ permission, children }: RequirePermissionProps) {
  const session = useAuthSession();

  if (!hasPermission(session?.user, permission)) {
    return <Navigate to="/forbidden" replace />;
  }

  return children;
}
