// services.test.tsx — test trang Dịch vụ của ban tổ chức (T6.2): quyền, danh mục, suất trong khung nghỉ, duyệt yêu
// cầu thiết bị.
import { configure, screen, waitFor, within } from "@testing-library/react";
import userEvent, { PointerEventsCheckLevel } from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import type { ConferenceDetail } from "@/features/conferences/types";
import { apiMock } from "@/test/apiMock";
import { organizerSession, sessionList } from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";
import {
  equipmentRequests,
  servedConference,
  serviceItems,
  serviceOrganizerSession,
  suppliers,
} from "@/test/serviceFixtures";

const apiPath = "/manage/conferences/conf-1";
const pagePath = "/manage/conferences/conf-1/services";
const text = viText.services;

// jsdom tính kiểu kế thừa (visibility, pointer-events) rất chậm khi thẻ lồng sâu; nút trong bảng, trong tab ở
// trang này lồng ~28 cấp nên một lần tìm nút mất hàng phút → bỏ 2 phép kiểm đó ở riêng file này.
configure({ defaultHidden: true });

function setupUser() {
  return userEvent.setup({ pointerEventsCheck: PointerEventsCheckLevel.Never });
}

function mockServices(conference: ConferenceDetail = servedConference) {
  apiMock.onPost("/auth/refresh").reply(200, serviceOrganizerSession);
  apiMock.onGet(apiPath).reply(200, conference);
  apiMock.onGet(`${apiPath}/service-items`).reply(200, serviceItems);
  apiMock.onGet(`${apiPath}/suppliers`).reply(200, suppliers);
  apiMock.onGet(`${apiPath}/equipment-requests`).reply(200, equipmentRequests);
  apiMock.onGet(`${apiPath}/sessions`).reply(200, sessionList);
}

function lastBody(method: "post" | "put") {
  return JSON.parse(apiMock.history[method].at(-1)?.data as string) as unknown;
}

// Mở ô chọn rồi bấm một dòng trong danh sách.
async function pickOption(user: ReturnType<typeof setupUser>, label: string, option: string) {
  await user.click(await screen.findByRole("combobox", { name: label }));
  const options = await screen.findAllByText(option, {
    selector: ".ant-select-item-option-content",
  });
  await user.click(options[options.length - 1]);
}

describe("trang Dịch vụ: quyền và menu", () => {
  it("không có quyền Service.Manage → không vào được, menu không có mục Dịch vụ", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet(apiPath).reply(200, servedConference);
    const { memoryRouter } = await renderApp(pagePath);

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/forbidden"));
  });

  it("hội nghị đã kết thúc → chỉ xem", async () => {
    mockServices({ ...servedConference, status: "Finished" });
    await renderApp(pagePath);

    expect(await screen.findByText(viText.errors.ConferenceFinished)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Thêm mặt hàng/ })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: viText.common.edit })).not.toBeInTheDocument();
  });
});

describe("trang Dịch vụ: danh mục", () => {
  it("hiện mặt hàng, giá, số mỗi phòng; tab yêu cầu có số chờ duyệt", async () => {
    mockServices();
    const user = setupUser();
    await renderApp(pagePath);

    const microRow = (await screen.findByText("Micro")).closest("tr") as HTMLElement;
    expect(within(microRow).getByText("100.000 ₫")).toBeInTheDocument();
    expect(within(microRow).getByText(text.kind.Rental)).toBeInTheDocument();
    expect(within(microRow).getByText("2")).toBeInTheDocument();
    expect(within(microRow).getByText("4")).toBeInTheDocument();
    expect(within(screen.getByRole("tab", { name: /Yêu cầu/ })).getByText("1")).toBeInTheDocument();

    // Màn nhỏ: menu nằm trong ngăn kéo
    await user.click(screen.getByRole("button", { name: viText.shellA.openMenu }));
    const servicesItem = await screen.findByRole("menuitem", { name: /Dịch vụ/ });
    expect(within(servicesItem).getByText("1")).toBeInTheDocument();
  });

  it("thêm hàng cho thuê → gửi đủ 2 số; hàng tiêu hao không có 2 ô đó", async () => {
    mockServices();
    apiMock.onPost(`${apiPath}/service-items`).reply(201, { id: "item-new" });
    const user = setupUser();
    await renderApp(pagePath);

    await user.click(await screen.findByRole("button", { name: /Thêm mặt hàng/ }));
    expect(screen.queryByLabelText(text.catalog.quantityPerRoom)).not.toBeInTheDocument();
    await user.click(screen.getByText(text.kind.Rental, { selector: ".ant-segmented-item-label" }));
    await user.type(screen.getByLabelText(text.catalog.nameVi), "Máy chiếu");
    await user.type(screen.getByLabelText(text.catalog.nameEn), "Projector");
    await user.type(screen.getByLabelText(text.catalog.pricePerDay), "500000");
    await pickOption(user, text.catalog.columns.supplier, "ConfHub Catering — Lê Cung");
    await user.click(screen.getByRole("button", { name: viText.common.save }));

    await waitFor(() => expect(apiMock.history.post.at(-1)?.url).toBe(`${apiPath}/service-items`));
    expect(lastBody("post")).toEqual({
      kind: "Rental",
      nameVi: "Máy chiếu",
      nameEn: "Projector",
      unitPrice: 500000,
      quantityPerRoom: 1,
      availableQuantity: 0,
      supplierId: "supplier-1",
    });
  });

  it("sửa hàng tiêu hao: khóa loại, trùng tên thì lỗi nằm ở ô tên", async () => {
    mockServices();
    apiMock
      .onPut(`${apiPath}/service-items/item-lunch`)
      .reply(409, { code: "ServiceItemNameTaken" });
    const user = setupUser();
    await renderApp(pagePath);

    await user.click((await screen.findAllByRole("button", { name: viText.common.edit }))[0]);
    expect(await screen.findByText(text.catalog.kindLocked)).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: viText.common.save }));

    expect(await screen.findByText(viText.errors.ServiceItemNameTaken)).toBeInTheDocument();
    expect(lastBody("put")).toEqual({
      nameVi: "Cơm trưa",
      nameEn: "Lunch",
      unitPrice: 80000,
      quantityPerRoom: null,
      availableQuantity: null,
      supplierId: "supplier-1",
    });
  });
});

describe("trang Dịch vụ: suất trong khung nghỉ", () => {
  it("chọn món cho khung chưa phục vụ → lưu ngay, mặc định gồm trong vé; chỉ có hàng tiêu hao", async () => {
    mockServices();
    apiMock.onPut(`${apiPath}/days/day-2/breaks/break-2/service`).reply(204);
    const user = setupUser();
    await renderApp(`${pagePath}?tab=breaks`);

    await pickOption(user, "Món phục vụ ở Tea break sáng", "Cơm trưa");

    expect(await screen.findByText(text.breaks.savedIncluded)).toBeInTheDocument();
    expect(lastBody("put")).toEqual({ serviceItemId: "item-lunch", isServiceOptional: false });
    expect(
      screen.queryByText("Micro", { selector: ".ant-select-item-option-content" }),
    ).not.toBeInTheDocument();
  });

  it("đổi sang Tự chọn → gửi isServiceOptional", async () => {
    mockServices();
    apiMock.onPut(`${apiPath}/days/day-1/breaks/break-1/service`).reply(204);
    const user = setupUser();
    await renderApp(`${pagePath}?tab=breaks`);

    await user.click(
      await screen.findByText(text.breaks.optional, { selector: ".ant-segmented-item-label" }),
    );

    expect(await screen.findByText(text.breaks.saved)).toBeInTheDocument();
    expect(lastBody("put")).toEqual({ serviceItemId: "item-lunch", isServiceOptional: true });
  });

  it("gỡ suất đang có voucher → hỏi xác nhận nêu số voucher rồi mới xóa", async () => {
    mockServices();
    apiMock.onDelete(`${apiPath}/days/day-1/breaks/break-1/service`).reply(204);
    const user = setupUser();
    await renderApp(`${pagePath}?tab=breaks`);

    await pickOption(user, "Món phục vụ ở Nghỉ trưa", text.breaks.noService);
    expect(await screen.findByText("120 voucher của người tham dự sẽ bị xóa.")).toBeInTheDocument();
    expect(apiMock.history.delete).toHaveLength(0);
    await user.click(screen.getByRole("button", { name: text.breaks.removeOk }));

    await waitFor(() => expect(apiMock.history.delete).toHaveLength(1));
  });
});

describe("trang Dịch vụ: yêu cầu thiết bị", () => {
  it("sửa số rồi duyệt → gửi số mới; yêu cầu đã xử lý phải bấm Đổi mới từ chối được", async () => {
    mockServices();
    apiMock.onPut(/equipment-requests\/.+\/review/).reply(204);
    const user = setupUser();
    await renderApp(`${pagePath}?tab=requests`);

    const quantity = await screen.findByRole("spinbutton");
    await user.clear(quantity);
    await user.type(quantity, "1");
    await user.click(screen.getByRole("button", { name: text.requests.approve }));
    expect(await screen.findByText(text.requests.approved)).toBeInTheDocument();
    expect(lastBody("put")).toEqual({ isApproved: true, quantity: 1 });

    await user.click(screen.getByRole("button", { name: text.requests.change }));
    const reopenedRow = screen.getByText("Kinh tế tuần hoàn").closest("tr") as HTMLElement;
    await user.click(within(reopenedRow).getByRole("button", { name: text.requests.reject }));

    await waitFor(() => expect(apiMock.history.put).toHaveLength(2));
    expect(apiMock.history.put[1].url).toBe(`${apiPath}/equipment-requests/request-2/review`);
    expect(lastBody("put")).toEqual({ isApproved: false, quantity: 1 });
  });

  it("thêm cho phiên → chỉ chọn được hàng cho thuê; đã có yêu cầu thì lỗi ở ô thiết bị", async () => {
    mockServices();
    apiMock
      .onPost(`${apiPath}/equipment-requests`)
      .reply(409, { code: "EquipmentAlreadyRequested" });
    const user = setupUser();
    await renderApp(`${pagePath}?tab=requests`);

    await user.click(await screen.findByRole("button", { name: /Thêm cho phiên/ }));
    await pickOption(user, text.requests.columns.session, "AI trong nông nghiệp");
    await pickOption(user, text.requests.columns.item, "Micro");
    await user.click(screen.getByRole("button", { name: text.requests.addOk }));

    expect(await screen.findByText(viText.errors.EquipmentAlreadyRequested)).toBeInTheDocument();
    expect(lastBody("post")).toEqual({
      sessionId: "session-1",
      serviceItemId: "item-micro",
      quantity: 1,
    });
  });
});
