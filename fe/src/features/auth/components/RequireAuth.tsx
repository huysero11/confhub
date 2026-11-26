// RequireAuth.tsx — chặn trang cần đăng nhập: chưa có phiên thì chuyển sang trang đăng nhập.
// Gửi kèm returnUrl (trang đang mở) để đăng nhập xong quay lại đúng chỗ.
// Riêng lúc vừa bấm Đăng xuất thì về trang chủ (cùng đích với useLogout).
import type { ReactNode } from "react";
import { Navigate, useLocation } from "react-router";
import { isSessionEndedByLogout } from "@/lib/authSession";
import { useAuthSession } from "../hooks/useAuthSession";

type RequireAuthProps = {
  children: ReactNode;
};

export function RequireAuth({ children }: RequireAuthProps) {
  const session = useAuthSession();
  const location = useLocation();

  if (!session) {
    // Đăng xuất xong, trang này vẽ lại (thấy hết phiên) trước khi useLogout kịp chuyển về trang
    // chủ → phải chuyển về cùng đích, nếu không sẽ thành /login.
    if (isSessionEndedByLogout()) {
      return <Navigate to="/" replace />;
    }

    const returnUrl = encodeURIComponent(location.pathname + location.search);

    return <Navigate to={`/login?returnUrl=${returnUrl}`} replace />;
  }

  return children;
}
