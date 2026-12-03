// registrations.test.tsx — test màn Đăng ký (BTC): số liệu, Badge ở sidebar, tab đọc / ghi địa chỉ, tìm,
// chọn dòng → Duyệt (thông báo kèm số bỏ qua), Từ chối hỏi xác nhận (thông báo số người được xếp chỗ),
// tab Danh sách chờ có cột Vị trí chờ, thiếu quyền → 403.
import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import {
  conferenceDetail,
  conferencePath,
  fullOrganizerSession,
  organizerSession,
  pendingRegistrationPage,
  ticketTypes,
} from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";
import type { RegistrationPage } from "./types";

const apiPath = "/manage/conferences/conf-1";
const registrationsApiPath = `${apiPath}/registrations`;

const waitlistPage: RegistrationPage = {
  ...pendingRegistrationPage,
  items: [
    {
      id: "registration-5",
      fullName: "Đặng Khoa",
      email: "khoa@vidu.com",
      organization: null,
      ticketTypeId: "ticket-2",
      status: "Waitlisted",
      dietType: "Regular",
      allergies: [],
      interestCount: 1,
      createdAt: "2027-11-29T01:20:00Z",
      waitlistPosition: 1,
    },
  ],
  total: 1,
};

// Trả trang theo tham số status của request (mặc định Pending).
function mockRegistrationsPage() {
  apiMock.onPost("/auth/refresh").reply(200, fullOrganizerSession);
  apiMock.onGet(apiPath).reply(200, conferenceDetail);
  apiMock.onGet(`${apiPath}/ticket-types`).reply(200, ticketTypes);
  apiMock.onGet(registrationsApiPath).reply((config) => {
    const params = config.params as { status?: string };

    return [200, params.status === "Waitlisted" ? waitlistPage : pendingRegistrationPage];
  });
}

function rowOf(text: string) {
  return screen.getByText(text).closest("tr") as HTMLElement;
}

describe("màn Đăng ký", () => {
  it("số liệu, suất ăn, Badge chờ duyệt ở sidebar, tên loại vé và chế độ ăn trong bảng", async () => {
    mockRegistrationsPage();
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/registrations`);

    expect(await screen.findByText("Nguyễn Minh")).toBeInTheDocument();
    expect(screen.getByText("252")).toBeInTheDocument();
    expect(screen.getByText("235 · 41")).toBeInTheDocument();
    expect(screen.getByText("Dị ứng: Hải sản 12 · Đậu phộng 5")).toBeInTheDocument();
    expect(screen.getByText("Chờ duyệt (2)")).toBeInTheDocument();

    const row = within(rowOf("Nguyễn Minh"));
    expect(row.getByText("minh@vidu.com · Công ty Sao Mai")).toBeInTheDocument();
    expect(row.getByText("Vé thường")).toBeInTheDocument();
    expect(row.getByText("Chay")).toBeInTheDocument();
    expect(row.getByText("Đậu phộng")).toBeInTheDocument();
    expect(row.getByText("09:41 30/11")).toBeInTheDocument();

    // Gọi API với tab mặc định Chờ duyệt, trang 1
    expect(
      apiMock.history.get.find((request) => request.url === registrationsApiPath)?.params,
    ).toEqual({ status: "Pending", page: 1 });

    // Sidebar (màn nhỏ → trong Drawer): mục Vé, Đăng ký kèm Badge 2
    await user.click(screen.getByRole("button", { name: viText.shellA.openMenu }));
    const menu = await screen.findByRole("menu", { name: viText.shellA.menuLabel });
    expect(within(menu).getByText(viText.shellA.tickets)).toBeInTheDocument();
    const registrationsItem = within(menu).getByText(viText.shellA.registrations).closest("li");
    expect(within(registrationsItem as HTMLElement).getByText("2")).toBeInTheDocument();
  });

  it("chọn dòng → Duyệt gửi đúng id, thông báo kèm số bỏ qua, bỏ chọn sau khi xong", async () => {
    mockRegistrationsPage();
    apiMock
      .onPost(`${registrationsApiPath}/approve`)
      .reply(200, { changedCount: 1, skippedCount: 1, promotedCount: 0 });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/registrations`);

    await screen.findByText("Nguyễn Minh");
    await user.click(screen.getByRole("checkbox", { name: "Nguyễn Minh" }));
    await user.click(screen.getByRole("checkbox", { name: "Lê Thu Hà" }));
    expect(screen.getByText("Đã chọn 2")).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: viText.registrations.approve }));

    expect(
      await screen.findByText("Đã duyệt 1 đăng ký. (Bỏ qua 1 đăng ký đã thay đổi trạng thái.)"),
    ).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
      registrationIds: ["registration-1", "registration-2"],
    });
    await waitFor(() => expect(screen.queryByText("Đã chọn 2")).toBeNull());
  });

  it("Từ chối hỏi xác nhận (nêu số chỗ trả lại) rồi báo số người được xếp chỗ", async () => {
    mockRegistrationsPage();
    apiMock
      .onPost(`${registrationsApiPath}/reject`)
      .reply(200, { changedCount: 1, skippedCount: 0, promotedCount: 1 });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/registrations`);

    await screen.findByText("Nguyễn Minh");
    await user.click(screen.getByRole("checkbox", { name: "Nguyễn Minh" }));
    await user.click(screen.getByRole("button", { name: viText.registrations.reject }));

    const dialog = within(await screen.findByRole("dialog"));
    expect(dialog.getAllByText("Từ chối 1 đăng ký?").length).toBeGreaterThan(0);
    expect(dialog.getByText(/1 chỗ được trả lại/)).toBeInTheDocument();
    expect(apiMock.history.post.filter((request) => request.url?.endsWith("/reject"))).toHaveLength(
      0,
    );
    await user.click(dialog.getByRole("button", { name: viText.registrations.reject }));

    expect(
      await screen.findByText("Đã từ chối 1 đăng ký. 1 người trong danh sách chờ đã được xếp chỗ."),
    ).toBeInTheDocument();
  });

  it("tab Danh sách chờ (từ địa chỉ): cột Vị trí chờ, dòng chờ chọn được; tìm gửi q và về trang 1", async () => {
    mockRegistrationsPage();
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(`${conferencePath}/registrations?status=Waitlisted`);

    expect(await screen.findByText("Đặng Khoa")).toBeInTheDocument();
    expect(screen.getAllByText(viText.registrations.columns.position).length).toBeGreaterThan(0);
    expect(screen.queryByText(viText.registrations.columns.meal)).toBeNull();
    expect(screen.getByText(viText.registrations.waitlistNote)).toBeInTheDocument();
    expect(screen.getByRole("checkbox", { name: "Đặng Khoa" })).toBeEnabled();

    await user.type(screen.getByLabelText(viText.registrations.search), "khoa{Enter}");
    await waitFor(() =>
      expect(memoryRouter.state.location.search).toBe("?status=Waitlisted&q=khoa"),
    );
    await waitFor(() =>
      expect(apiMock.history.get.at(-1)?.params).toEqual({
        status: "Waitlisted",
        q: "khoa",
        page: 1,
      }),
    );

    // Đổi tab về Chờ duyệt → địa chỉ bỏ status (mặc định), giữ ô tìm
    await user.click(screen.getByText("Chờ duyệt (2)"));
    await waitFor(() => expect(memoryRouter.state.location.search).toBe("?q=khoa"));
  });

  it("BTC thiếu Registration.Manage: không có mục Vé, Đăng ký; mở thẳng trang → 403", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet(apiPath).reply(200, conferenceDetail);
    apiMock.onGet(`${apiPath}/days`).reply(200, []);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(`${conferencePath}/days`);

    await user.click(await screen.findByRole("button", { name: viText.shellA.openMenu }));
    const menu = await screen.findByRole("menu", { name: viText.shellA.menuLabel });
    expect(within(menu).getByText(viText.shellA.days)).toBeInTheDocument();
    expect(within(menu).queryByText(viText.shellA.registrations)).toBeNull();
    expect(within(menu).queryByText(viText.shellA.tickets)).toBeNull();

    await memoryRouter.navigate(`${conferencePath}/registrations`);
    expect(await screen.findByText(viText.forbidden.title)).toBeInTheDocument();
    expect(apiMock.history.get.some((request) => request.url === registrationsApiPath)).toBe(false);
  });
});
