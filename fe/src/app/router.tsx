// router.tsx — khai báo các route của ứng dụng (react-router).
// Chứa: appRoutes (danh sách route, test dùng lại) và router (bản dùng thật, theo địa chỉ trình duyệt).
import { createBrowserRouter, Navigate, type RouteObject } from "react-router";
import { ShellA } from "@/layouts/ShellA/ShellA";
import { ShellB } from "@/layouts/ShellB/ShellB";
import { NotFoundPage } from "@/pages/NotFoundPage";
import { ForbiddenPage } from "@/pages/ForbiddenPage";
import { RegisterPage } from "@/features/auth/pages/RegisterPage";
import { CheckEmailPage } from "@/features/auth/pages/CheckEmailPage";
import { VerifyEmailPage } from "@/features/auth/pages/VerifyEmailPage";
import { LoginPage } from "@/features/auth/pages/LoginPage";
import { ForgotPasswordPage } from "@/features/auth/pages/ForgotPasswordPage";
import { ResetPasswordPage } from "@/features/auth/pages/ResetPasswordPage";
import { RequireAuth } from "@/features/auth/components/RequireAuth";
import { RequirePermission } from "@/features/auth/components/RequirePermission";
import { Permissions } from "@/features/auth/permissions";
import { MyConferencesPage } from "@/features/conferences/pages/MyConferencesPage";
import { CreateConferencePage } from "@/features/conferences/pages/CreateConferencePage";
import { ConferenceOverviewPage } from "@/features/conferences/pages/ConferenceOverviewPage";
import { ConferenceDaysPage } from "@/features/conferences/pages/ConferenceDaysPage";
import { RoomsPage } from "@/features/rooms/pages/RoomsPage";
import { SessionsPage } from "@/features/sessions/pages/SessionsPage";
import { SpeakersPage } from "@/features/speakers/pages/SpeakersPage";
import { MySpeakingPage } from "@/features/speaking/pages/MySpeakingPage";
import { MyAvailabilityPage } from "@/features/speaking/pages/MyAvailabilityPage";
import { TicketTypesPage } from "@/features/ticketTypes/pages/TicketTypesPage";
import { RegistrationsPage } from "@/features/registrations/pages/RegistrationsPage";
import { AccountsPage } from "@/features/accounts/pages/AccountsPage";
import { SchedulePage } from "@/features/schedule/pages/SchedulePage";
import { ServicesPage } from "@/features/services/pages/ServicesPage";
import { HomePage } from "@/features/browse/pages/HomePage";
import { ConferenceDetailPage } from "@/features/browse/pages/ConferenceDetailPage";
import { ConferenceRegisterPage } from "@/features/attend/pages/ConferenceRegisterPage";
import { MyRegistrationsPage } from "@/features/attend/pages/MyRegistrationsPage";
import { MyRegistrationPage } from "@/features/attend/pages/MyRegistrationPage";

// ---------------- DANH SÁCH ROUTE ----------------

export const appRoutes: RouteObject[] = [
  // Trang công khai / người tham dự (Shell B)
  {
    path: "/",
    element: <ShellB />,
    children: [
      // Tìm và xem hội nghị: khách xem được
      { index: true, element: <HomePage /> },
      { path: "conferences/:conferenceId", element: <ConferenceDetailPage /> },

      // Đăng ký tham dự và đăng ký của tôi: phải đăng nhập
      {
        path: "conferences/:conferenceId/register",
        element: (
          <RequireAuth>
            <ConferenceRegisterPage />
          </RequireAuth>
        ),
      },
      {
        path: "me/registrations",
        element: (
          <RequireAuth>
            <MyRegistrationsPage />
          </RequireAuth>
        ),
      },
      {
        path: "me/registrations/:conferenceId",
        element: (
          <RequireAuth>
            <MyRegistrationPage />
          </RequireAuth>
        ),
      },
      {
        path: "me/registrations/:conferenceId/agenda",
        element: (
          <RequireAuth>
            <MyRegistrationPage activeTab="agenda" />
          </RequireAuth>
        ),
      },

      // Đăng ký và xác thực email
      { path: "register", element: <RegisterPage /> },
      { path: "register/check-email", element: <CheckEmailPage /> },
      { path: "verify-email", element: <VerifyEmailPage /> },

      // Đăng nhập và khôi phục mật khẩu
      { path: "login", element: <LoginPage /> },
      { path: "forgot-password", element: <ForgotPasswordPage /> },
      { path: "reset-password", element: <ResetPasswordPage /> },

      // Diễn giả (không phải vai trò): ai đăng nhập cũng vào được, chỉ thấy lời mời của mình
      {
        path: "me/speaking",
        element: (
          <RequireAuth>
            <MySpeakingPage />
          </RequireAuth>
        ),
      },
      {
        path: "me/speaking/:conferenceId/availability",
        element: (
          <RequireAuth>
            <MyAvailabilityPage />
          </RequireAuth>
        ),
      },

      // Đã đăng nhập nhưng thiếu quyền
      { path: "forbidden", element: <ForbiddenPage /> },

      // Đường dẫn không khớp route nào
      { path: "*", element: <NotFoundPage /> },
    ],
  },

  // Trang quản lý (Shell A): phải đăng nhập và có quyền quản lý hội nghị
  {
    path: "/manage",
    element: (
      <RequireAuth>
        <RequirePermission permission={Permissions.ConferenceManage}>
          <ShellA />
        </RequirePermission>
      </RequireAuth>
    ),
    children: [
      { index: true, element: <Navigate to="conferences" replace /> },

      // Hội nghị của tôi và tạo hội nghị
      { path: "conferences", element: <MyConferencesPage /> },
      { path: "conferences/new", element: <CreateConferencePage /> },

      // Các mục trong một hội nghị
      { path: "conferences/:conferenceId", element: <ConferenceOverviewPage /> },
      { path: "conferences/:conferenceId/days", element: <ConferenceDaysPage /> },
      {
        path: "conferences/:conferenceId/rooms",
        element: (
          <RequirePermission permission={Permissions.RoomManage}>
            <RoomsPage />
          </RequirePermission>
        ),
      },
      {
        path: "conferences/:conferenceId/sessions",
        element: (
          <RequirePermission permission={Permissions.SessionManage}>
            <SessionsPage />
          </RequirePermission>
        ),
      },
      {
        path: "conferences/:conferenceId/speakers",
        element: (
          <RequirePermission permission={Permissions.SpeakerManage}>
            <SpeakersPage />
          </RequirePermission>
        ),
      },
      {
        path: "conferences/:conferenceId/tickets",
        element: (
          <RequirePermission permission={Permissions.TicketManage}>
            <TicketTypesPage />
          </RequirePermission>
        ),
      },
      {
        path: "conferences/:conferenceId/registrations",
        element: (
          <RequirePermission permission={Permissions.RegistrationManage}>
            <RegistrationsPage />
          </RequirePermission>
        ),
      },
      {
        path: "conferences/:conferenceId/schedule",
        element: (
          <RequirePermission permission={Permissions.ScheduleManage}>
            <SchedulePage />
          </RequirePermission>
        ),
      },
      {
        path: "conferences/:conferenceId/services",
        element: (
          <RequirePermission permission={Permissions.ServiceManage}>
            <ServicesPage />
          </RequirePermission>
        ),
      },

      { path: "*", element: <NotFoundPage /> },
    ],
  },

  // Trang quản trị (cũng dùng Shell A): chỉ quản trị viên
  {
    path: "/admin",
    element: (
      <RequireAuth>
        <RequirePermission permission={Permissions.AccountManage}>
          <ShellA />
        </RequirePermission>
      </RequireAuth>
    ),
    children: [
      { index: true, element: <Navigate to="accounts" replace /> },
      { path: "accounts", element: <AccountsPage /> },
      { path: "*", element: <NotFoundPage /> },
    ],
  },
];

// ---------------- ROUTER THEO ĐỊA CHỈ TRÌNH DUYỆT ----------------

export const router = createBrowserRouter(appRoutes);
