// accounts.test.tsx — test màn Tài khoản (QT): đăng nhập vào thẳng /admin/accounts, Badge sidebar, duyệt,
// từ chối bắt buộc lý do, khóa hỏi xác nhận, không tự khóa mình, tạo tài khoản, thiếu quyền → 403.
import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import type { SessionResponse } from "@/lib/authSession";
import { apiMock } from "@/test/apiMock";
import { organizerSession } from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";
import type { AccountPage } from "./types";

const accountsApiPath = "/admin/accounts";
const text = viText.accounts;

const adminSession: SessionResponse = {
  accessToken: "admin-token",
  expiresIn: 900,
  user: {
    id: "admin-1",
    email: "admin@example.com",
    fullName: "Quản Trị",
    role: "Admin",
    organization: null,
    permissions: ["Account.Manage"],
  },
};

const pendingPage: AccountPage = {
  items: [
    {
      id: "user-1",
      fullName: "Lê Mai",
      email: "mai@example.com",
      role: "Supplier",
      organization: "Sen Vàng",
      status: "PendingApproval",
      createdAt: "2026-12-21T09:40:00Z",
    },
  ],
  page: 1,
  pageSize: 20,
  total: 1,
  pendingCount: 1,
};

const allPage: AccountPage = {
  ...pendingPage,
  items: [
    {
      ...pendingPage.items[0],
      id: "admin-1",
      fullName: "Trịnh Hà",
      role: "Admin",
      status: "Active",
    },
    { ...pendingPage.items[0], id: "user-2", fullName: "Nguyễn Minh", status: "Active" },
    { ...pendingPage.items[0], id: "user-3", fullName: "Hà Vy", status: "Locked" },
    { ...pendingPage.items[0], id: "user-4", fullName: "Trần An", status: "Unverified" },
  ],
  total: 4,
};

function mockAccounts() {
  apiMock.onPost("/auth/refresh").reply(200, adminSession);
  apiMock.onGet(accountsApiPath).reply((config) => {
    const params = config.params as { status?: string };

    return [200, params.status ? pendingPage : allPage];
  });
}

function rowOf(name: string) {
  return within(screen.getByText(name).closest("tr") as HTMLElement);
}

function postsTo(path: string) {
  return apiMock.history.post.filter((request) => request.url === path);
}

describe("màn Tài khoản", () => {
  it("/admin về tab Chờ duyệt: thông tin dòng, số ở tab, Badge sidebar", async () => {
    mockAccounts();
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/admin");

    expect(await screen.findByText("Lê Mai")).toBeInTheDocument();
    expect(memoryRouter.state.location.pathname).toBe("/admin/accounts");
    expect(screen.getByText("Chờ duyệt (1)")).toBeInTheDocument();
    const row = rowOf("Lê Mai");
    expect(row.getByText("Nhà cung cấp")).toBeInTheDocument();
    expect(row.getByText("Sen Vàng")).toBeInTheDocument();
    expect(row.getByText("21/12/2026 16:40")).toBeInTheDocument();
    expect(apiMock.history.get[0].params).toEqual({ status: "PendingApproval", page: 1 });

    await user.click(screen.getByRole("button", { name: viText.shellA.openMenu }));
    const menu = await screen.findByRole("menu", { name: viText.shellA.menuLabel });
    const item = within(menu).getByText(viText.shellA.accounts).closest("li") as HTMLElement;
    expect(within(item).getByText("1")).toBeInTheDocument();
    expect(within(menu).queryByText(viText.shellA.conferences)).toBeNull();
  });

  it("Duyệt gọi API và tải lại; lỗi trạng thái cũng tải lại bảng", async () => {
    mockAccounts();
    apiMock.onPost(`${accountsApiPath}/user-1/approve`).replyOnce(204);
    apiMock
      .onPost(`${accountsApiPath}/user-1/approve`)
      .reply(422, { code: "InvalidAccountStatus" });
    const user = userEvent.setup();
    await renderApp("/admin/accounts");
    await screen.findByText("Lê Mai");
    const firstLoadCount = apiMock.history.get.length;

    await user.click(screen.getByRole("button", { name: text.approve }));
    expect(await screen.findByText("Đã duyệt tài khoản Lê Mai.")).toBeInTheDocument();
    await waitFor(() => expect(apiMock.history.get.length).toBe(firstLoadCount + 1));

    await user.click(await screen.findByRole("button", { name: text.approve }));
    expect(await screen.findByText(viText.errors.InvalidAccountStatus)).toBeInTheDocument();
    await waitFor(() => expect(apiMock.history.get.length).toBe(firstLoadCount + 2));
  });

  it("Từ chối bắt buộc lý do, gửi lý do đã cắt khoảng trắng", async () => {
    mockAccounts();
    const rejectPath = `${accountsApiPath}/user-1/reject`;
    apiMock.onPost(rejectPath).reply(204);
    const user = userEvent.setup();
    await renderApp("/admin/accounts");
    await screen.findByText("Lê Mai");

    await user.click(screen.getByRole("button", { name: text.reject }));
    const dialog = within(await screen.findByRole("dialog"));
    await user.click(dialog.getByRole("button", { name: text.reject }));
    expect(await dialog.findByText(viText.validation.NotEmptyValidator)).toBeInTheDocument();
    expect(postsTo(rejectPath)).toHaveLength(0);

    await user.type(dialog.getByLabelText(text.fields.reason), " Thiếu giấy phép ");
    await user.click(dialog.getByRole("button", { name: text.reject }));
    expect(await screen.findByText("Đã từ chối tài khoản Lê Mai.")).toBeInTheDocument();
    expect(JSON.parse(postsTo(rejectPath)[0].data as string)).toEqual({
      reason: "Thiếu giấy phép",
    });
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
  });

  it("tab Tất cả: nút theo trạng thái, không tự khóa mình, Khóa hỏi xác nhận", async () => {
    mockAccounts();
    apiMock.onPost(`${accountsApiPath}/user-2/lock`).reply(204);
    const user = userEvent.setup();
    await renderApp("/admin/accounts?status=All");
    await screen.findByText("Nguyễn Minh");

    expect(rowOf("Trịnh Hà").queryByRole("button")).toBeNull();
    expect(rowOf("Trần An").queryByRole("button")).toBeNull();
    expect(rowOf("Trần An").getByText(text.status.Unverified)).toBeInTheDocument();
    expect(rowOf("Hà Vy").getByRole("button", { name: text.unlock })).toBeInTheDocument();

    await user.click(rowOf("Nguyễn Minh").getByRole("button", { name: text.lock }));
    const dialog = within(await screen.findByRole("dialog"));
    expect(postsTo(`${accountsApiPath}/user-2/lock`)).toHaveLength(0);
    await user.click(dialog.getByRole("button", { name: text.lock }));
    expect(await screen.findByText("Đã khóa tài khoản Nguyễn Minh.")).toBeInTheDocument();
  });

  it("duyệt dòng cuối của trang 2 thì lùi về trang 1", async () => {
    mockAccounts();
    apiMock.onPost(`${accountsApiPath}/user-1/approve`).reply(204);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/admin/accounts?q=mai&page=2");
    await screen.findByText("Lê Mai");
    expect(memoryRouter.state.location.search).toBe("?q=mai&page=2");

    await user.click(screen.getByRole("button", { name: text.approve }));

    await waitFor(() => expect(memoryRouter.state.location.search).toBe("?q=mai"));
  });

  it("tạo tài khoản: email trùng báo dưới ô, sửa xong thì gửi được", async () => {
    mockAccounts();
    apiMock.onPost(accountsApiPath).replyOnce(409, { code: "EmailTaken" });
    apiMock.onPost(accountsApiPath).reply(201, { id: "user-9" });
    const user = userEvent.setup();
    await renderApp("/admin/accounts");
    await screen.findByText("Lê Mai");

    await user.click(screen.getByRole("button", { name: /Tạo tài khoản/ }));
    const dialog = within(await screen.findByRole("dialog"));
    await user.type(dialog.getByLabelText(viText.auth.fields.fullName), "Đỗ Nam");
    await user.type(dialog.getByLabelText(viText.auth.fields.email), "nam@example.com");
    await user.click(dialog.getByRole("button", { name: text.createSubmit }));
    expect(await dialog.findByText(viText.errors.EmailTaken)).toBeInTheDocument();

    await user.click(dialog.getByText(viText.role.Admin.name));
    await user.type(dialog.getByLabelText(viText.auth.fields.email), ".vn");
    await user.click(dialog.getByRole("button", { name: text.createSubmit }));
    expect(
      await screen.findByText("Đã tạo tài khoản và gửi link đặt mật khẩu tới nam@example.com.vn."),
    ).toBeInTheDocument();
    expect(JSON.parse(postsTo(accountsApiPath)[1].data as string)).toEqual({
      role: "Admin",
      fullName: "Đỗ Nam",
      email: "nam@example.com.vn",
    });
  });

  it("không có quyền Account.Manage → 403", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    const { memoryRouter } = await renderApp("/admin/accounts");

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/forbidden"));
    expect(apiMock.history.get).toHaveLength(0);
  });
});
