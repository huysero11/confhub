// ticketTypes.test.tsx — test màn Vé: giá "Miễn phí", "Hết", xóa chỉ khi chưa có đăng ký, trùng tên báo dưới ô,
// sửa loại vé đã có đăng ký → ô giá khóa, báo trước số người chờ được xếp chỗ, thông báo promotedCount.
import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import {
  conferenceDetail,
  conferencePath,
  fullOrganizerSession,
  pendingRegistrationPage,
  ticketTypes,
} from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";

const apiPath = "/manage/conferences/conf-1";
const ticketTypesApiPath = `${apiPath}/ticket-types`;

function mockTicketTypesPage() {
  apiMock.onPost("/auth/refresh").reply(200, fullOrganizerSession);
  apiMock.onGet(apiPath).reply(200, conferenceDetail);
  apiMock.onGet(`${apiPath}/registrations`).reply(200, pendingRegistrationPage);
  apiMock.onGet(ticketTypesApiPath).reply(200, ticketTypes);
}

function rowOf(text: string) {
  return screen.getByText(text).closest("tr") as HTMLElement;
}

describe("màn Vé", () => {
  it("bảng: giá theo ngôn ngữ, Miễn phí, Hết; chỉ loại chưa có đăng ký mới có nút Xóa", async () => {
    mockTicketTypesPage();
    await renderApp(`${conferencePath}/tickets`);

    expect(await screen.findByText("Vé thường")).toBeInTheDocument();
    expect(within(rowOf("Vé thường")).getByText(/300\.000/)).toBeInTheDocument();
    expect(within(rowOf("Vé thường")).getByText("238 / 250 · Còn 12 chỗ")).toBeInTheDocument();
    expect(within(rowOf("Vé sinh viên")).getByText("50 / 50 · Hết")).toBeInTheDocument();
    expect(within(rowOf("Vé khách mời")).getByText(viText.ticketTypes.free)).toBeInTheDocument();

    expect(
      within(rowOf("Vé thường")).queryByRole("button", { name: viText.common.delete }),
    ).toBeNull();
    expect(
      within(rowOf("Vé khách mời")).getByRole("button", { name: viText.common.delete }),
    ).toBeInTheDocument();
  });

  it("thêm trùng tên → lỗi dưới ô tên; thêm được thì gửi đúng body", async () => {
    mockTicketTypesPage();
    apiMock.onPost(ticketTypesApiPath).replyOnce(409, { code: "TicketTypeNameTaken" });
    apiMock.onPost(ticketTypesApiPath).reply(201, { id: "ticket-4" });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/tickets`);

    await user.click(await screen.findByRole("button", { name: /Thêm loại vé/ }));
    const dialog = within(await screen.findByRole("dialog"));
    fireEvent.change(dialog.getByLabelText(viText.ticketTypes.fields.nameVi), {
      target: { value: " vé thường " },
    });
    fireEvent.change(dialog.getByLabelText(viText.ticketTypes.fields.nameEn), {
      target: { value: "Regular" },
    });
    fireEvent.change(dialog.getByLabelText(viText.ticketTypes.fields.price), {
      target: { value: "150000" },
    });
    await user.type(dialog.getByLabelText(viText.ticketTypes.fields.quota), "30");
    await user.click(dialog.getByRole("button", { name: viText.common.save }));

    expect(await dialog.findByText(viText.errors.TicketTypeNameTaken)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
      nameVi: "vé thường",
      nameEn: "Regular",
      price: 150000,
      quota: 30,
    });

    fireEvent.change(dialog.getByLabelText(viText.ticketTypes.fields.nameVi), {
      target: { value: "Vé doanh nghiệp" },
    });
    await user.click(dialog.getByRole("button", { name: viText.common.save }));
    expect(await screen.findByText(viText.ticketTypes.saved)).toBeInTheDocument();
  });

  it("sửa loại vé đã có đăng ký: giá khóa; tăng số vé báo trước và sau khi lưu số người được xếp chỗ", async () => {
    mockTicketTypesPage();
    apiMock.onPut(`${ticketTypesApiPath}/ticket-2`).reply(200, { promotedCount: 2 });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/tickets`);

    await screen.findByText("Vé sinh viên");
    await user.click(
      within(rowOf("Vé sinh viên")).getByRole("button", { name: viText.common.edit }),
    );
    const dialog = within(await screen.findByRole("dialog"));

    expect(dialog.getByLabelText(viText.ticketTypes.fields.price)).toBeDisabled();
    expect(
      dialog.getByText("Đã có 54 đăng ký dùng loại vé này — không đổi giá."),
    ).toBeInTheDocument();
    expect(dialog.getByText("Đang giữ 50 chỗ, 2 người chờ.")).toBeInTheDocument();

    // Số vé nhỏ hơn số chỗ đang giữ → lỗi ngay, không gọi API
    const quotaInput = dialog.getByLabelText(viText.ticketTypes.fields.quota);
    await user.clear(quotaInput);
    await user.type(quotaInput, "40");
    await user.click(dialog.getByRole("button", { name: viText.common.save }));
    expect(await dialog.findByText("Không nhỏ hơn số chỗ đang giữ (50).")).toBeInTheDocument();
    expect(apiMock.history.put).toHaveLength(0);

    // Tăng lên 60: đủ chỗ cho cả 2 người chờ
    await user.clear(quotaInput);
    await user.type(quotaInput, "60");
    expect(
      await dialog.findByText(
        "Đang giữ 50 chỗ, 2 người chờ. Tăng lên 60 → 2 người chờ được xếp chỗ.",
      ),
    ).toBeInTheDocument();
    await user.click(dialog.getByRole("button", { name: viText.common.save }));

    expect(
      await screen.findByText("Đã lưu loại vé. Đã xếp chỗ cho 2 người đang chờ."),
    ).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.put[0].data as string)).toEqual({
      nameVi: "Vé sinh viên",
      nameEn: "Student ticket",
      price: 100000,
      quota: 60,
    });
  });

  it("xóa loại vé hỏi xác nhận rồi gọi API", async () => {
    mockTicketTypesPage();
    apiMock.onDelete(`${ticketTypesApiPath}/ticket-3`).reply(204);
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/tickets`);

    await screen.findByText("Vé khách mời");
    await user.click(
      within(rowOf("Vé khách mời")).getByRole("button", { name: viText.common.delete }),
    );
    const confirm = await screen.findByText('Xóa loại vé "Vé khách mời"?');
    const popover = confirm.closest(".ant-popover") as HTMLElement;
    await user.click(within(popover).getByRole("button", { name: viText.common.delete }));

    await waitFor(() => expect(apiMock.history.delete).toHaveLength(1));
    expect(await screen.findByText(viText.ticketTypes.deleted)).toBeInTheDocument();
  });
});
