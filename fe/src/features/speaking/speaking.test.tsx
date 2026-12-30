// speaking.test.tsx — test màn của diễn giả: Lời mời trình bày (chặn đăng nhập, menu, danh sách theo
// trạng thái, nhận lời / từ chối / rút lui, ngày giờ phòng khi đã công bố — T5.3) và Khai giờ rảnh (dùng lại
// AvailabilityEditor).
import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import { attendeeSession, myInvitations, undeclaredAvailability } from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";
import { sessionEquipment } from "@/test/serviceFixtures";

const availabilityApiPath = "/me/speaking/conferences/conf-1/availability";

function mockSignedIn() {
  apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
  apiMock.onGet("/me/speaking").reply(200, myInvitations);
}

// Bấm nút xác nhận trong Popconfirm đang mở (tìm theo câu hỏi).
async function confirmPopover(user: ReturnType<typeof userEvent.setup>, question: string) {
  const title = await screen.findByText(question);
  const popover = title.closest(".ant-popover") as HTMLElement;
  const buttons = within(popover).getAllByRole("button");
  await user.click(buttons[buttons.length - 1]);
}

describe("màn Lời mời trình bày", () => {
  it("chưa đăng nhập → về trang đăng nhập kèm returnUrl", async () => {
    const { memoryRouter } = await renderApp("/me/speaking");

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/login"));
    expect(memoryRouter.state.location.search).toBe("?returnUrl=%2Fme%2Fspeaking");
  });

  it("menu tài khoản có mục Lời mời trình bày; danh sách gom theo hội nghị, nút theo trạng thái", async () => {
    mockSignedIn();
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/");

    // Người tham dự (không có quyền quản lý) vẫn thấy mục này
    await user.click(screen.getByRole("button", { name: /Tài khoản của Trần An/ }));
    await user.click(await screen.findByRole("menuitem", { name: viText.auth.userMenu.speaking }));
    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/me/speaking"));

    // Thẻ hội nghị: tên, ngày · địa điểm
    expect(await screen.findByText("Công nghệ Xanh 2027")).toBeInTheDocument();
    expect(screen.getByText("02–03/12/2027 · Hội trường A")).toBeInTheDocument();
    expect(screen.getByText("Hội thảo Dữ liệu mở 2028")).toBeInTheDocument();

    // Dòng phiên: thời lượng + track, đồng diễn giả kèm trạng thái
    expect(screen.getByText("60 phút · Công nghệ")).toBeInTheDocument();
    expect(screen.getByText("90 phút")).toBeInTheDocument();
    expect(screen.getByText("Nguyễn Hoa")).toBeInTheDocument();

    // Nút theo trạng thái: chờ → Từ chối / Nhận lời; đã nhận → Rút lui; đã từ chối → lời nhắc
    expect(screen.getAllByRole("button", { name: viText.speaking.accept })).toHaveLength(1);
    expect(screen.getAllByRole("button", { name: viText.speaking.decline })).toHaveLength(1);
    expect(screen.getAllByRole("button", { name: viText.speaking.withdraw })).toHaveLength(1);
    expect(screen.getByText(viText.speaking.declinedHint)).toBeInTheDocument();

    // Hội nghị chỉ còn lời mời đã từ chối thì không có nút khai giờ rảnh
    expect(
      screen.getAllByRole("button", { name: viText.speaking.declareAvailability }),
    ).toHaveLength(1);
  });

  it("nhận lời khi chưa khai → gửi Accepted, nhắc khai giờ rảnh kèm link đúng hội nghị", async () => {
    mockSignedIn();
    apiMock
      .onPut("/me/speaking/sessions/session-1")
      .reply(200, { invitationStatus: "Accepted", availabilityDeclared: false });
    const user = userEvent.setup();
    await renderApp("/me/speaking");

    await user.click(await screen.findByRole("button", { name: viText.speaking.accept }));

    expect(
      await screen.findByText(
        'Đã nhận lời trình bày "AI trong nông nghiệp". Hãy khai thời gian bạn có thể tham gia để ban tổ chức xếp lịch.',
      ),
    ).toBeInTheDocument();
    expect(screen.getByRole("link", { name: viText.speaking.toAvailability })).toHaveAttribute(
      "href",
      "/me/speaking/conf-1/availability",
    );
    expect(JSON.parse(apiMock.history.put[0].data as string)).toEqual({ response: "Accepted" });
  });

  it("nhận lời khi đã khai → chỉ báo đã nhận, không nhắc", async () => {
    mockSignedIn();
    apiMock
      .onPut("/me/speaking/sessions/session-1")
      .reply(200, { invitationStatus: "Accepted", availabilityDeclared: true });
    const user = userEvent.setup();
    await renderApp("/me/speaking");

    await user.click(await screen.findByRole("button", { name: viText.speaking.accept }));

    expect(await screen.findByText(viText.speaking.accepted)).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: viText.speaking.toAvailability })).toBeNull();
  });

  it("từ chối hỏi xác nhận rồi mới gửi Declined; rút lui lỗi trạng thái → báo lỗi", async () => {
    mockSignedIn();
    apiMock
      .onPut("/me/speaking/sessions/session-1")
      .reply(200, { invitationStatus: "Declined", availabilityDeclared: false });
    apiMock
      .onPut("/me/speaking/sessions/session-2")
      .reply(422, { code: "InvalidInvitationStatus" });
    const user = userEvent.setup();
    await renderApp("/me/speaking");

    // Từ chối: bấm nút chỉ mở hộp hỏi, chưa gửi
    await user.click(await screen.findByRole("button", { name: viText.speaking.decline }));
    expect(apiMock.history.put).toHaveLength(0);
    await confirmPopover(user, viText.speaking.declineConfirm);
    expect(await screen.findByText(viText.speaking.declined)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.put[0].data as string)).toEqual({ response: "Declined" });

    // Rút lui: trạng thái đã đổi ở nơi khác → báo lỗi
    await user.click(screen.getByRole("button", { name: viText.speaking.withdraw }));
    await confirmPopover(user, viText.speaking.withdrawConfirm);
    expect(await screen.findByText(viText.errors.InvalidInvitationStatus)).toBeInTheDocument();
  });

  it("không có lời mời → thông báo rỗng", async () => {
    apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
    apiMock.onGet("/me/speaking").reply(200, []);
    await renderApp("/me/speaking");

    expect(await screen.findByText(viText.speaking.emptyTitle)).toBeInTheDocument();
  });

  it("hội nghị đã công bố lịch: nhãn, thông báo, ngày · giờ · phòng của phiên", async () => {
    const [firstConference, secondConference] = myInvitations;
    const scheduledConference = {
      ...firstConference!,
      isScheduled: true,
      sessions: [
        firstConference!.sessions[0]!,
        {
          ...firstConference!.sessions[1]!,
          placement: { date: "2027-12-02", startTime: "09:00", endTime: "10:30", roomName: "P101" },
        },
      ],
    };
    apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
    apiMock.onGet("/me/speaking").reply(200, [scheduledConference, secondConference]);
    await renderApp("/me/speaking");

    expect(await screen.findByText(viText.speaking.publishedNote)).toBeInTheDocument();
    expect(screen.getAllByText(viText.speaking.published)).toHaveLength(1);
    expect(screen.getByText("Thứ Năm 02/12 · 09:00–10:30 · P101")).toBeInTheDocument();
  });
});

describe("màn Khai giờ rảnh", () => {
  it("có tên hội nghị, phiên dài nhất; lưu đủ mọi ngày, không cảnh báo → về danh sách", async () => {
    mockSignedIn();
    apiMock.onGet(availabilityApiPath).reply(200, undeclaredAvailability);
    apiMock.onPut(availabilityApiPath).reply(200, { ...undeclaredAvailability, declared: true });
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/me/speaking/conf-1/availability");

    expect(await screen.findByText(viText.availability.notDeclaredHint)).toBeInTheDocument();
    expect(await screen.findByText("Công nghệ Xanh 2027")).toBeInTheDocument();
    expect(screen.getByText(/Phiên bạn đã nhận dài nhất: 90 phút/)).toBeInTheDocument();

    // Ngày 2 "Không tham gia" rồi lưu
    await user.click(screen.getAllByText(viText.availability.modes.Unavailable)[1]);
    await user.click(screen.getByRole("button", { name: viText.common.save }));

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/me/speaking"));
    expect(JSON.parse(apiMock.history.put[0].data as string)).toEqual({
      days: [
        { dayId: "day-1", mode: "AllDay", ranges: [] },
        { dayId: "day-2", mode: "Unavailable", ranges: [] },
      ],
    });
  });

  it("lưu có cảnh báo → ở lại màn và hiện cảnh báo", async () => {
    mockSignedIn();
    apiMock.onGet(availabilityApiPath).reply(200, undeclaredAvailability);
    apiMock.onPut(availabilityApiPath).reply(200, {
      ...undeclaredAvailability,
      declared: true,
      warnings: ["NoRangeLongEnough"],
    });
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/me/speaking/conf-1/availability");

    await user.click(await screen.findByRole("button", { name: viText.common.save }));

    expect(
      await screen.findByText(viText.availability.warnings.NoRangeLongEnough),
    ).toBeInTheDocument();
    expect(memoryRouter.state.location.pathname).toBe("/me/speaking/conf-1/availability");
  });

  it("không có lời mời phù hợp (404) → thông báo, nút về danh sách", async () => {
    mockSignedIn();
    apiMock.onGet("/me/speaking/conferences/conf-2/availability").reply(404, { code: "NotFound" });
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/me/speaking/conf-2/availability");

    expect(await screen.findByText(viText.speaking.availability.notFoundTitle)).toBeInTheDocument();
    await user.click(
      screen.getByRole("button", { name: viText.speaking.availability.backToInvitations }),
    );
    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/me/speaking"));
  });
});

describe("ngăn kéo Thiết bị (T6.2)", () => {
  // Phiên đã nhận lời trong dữ liệu mẫu
  const acceptedSessionId = myInvitations
    .flatMap((conference) => conference.sessions)
    .find((invitation) => invitation.myStatus === "Accepted")?.sessionId;
  const equipmentApiPath = `/me/speaking/sessions/${acceptedSessionId}/equipment`;

  async function openEquipment(user: ReturnType<typeof userEvent.setup>) {
    mockSignedIn();
    apiMock.onGet(equipmentApiPath).reply(200, sessionEquipment);
    await renderApp("/me/speaking");
    await user.click(await screen.findByRole("button", { name: viText.speaking.equipment.open }));
    const drawer = await screen.findByRole("dialog");
    await within(drawer).findByText("Micro × 1");

    return within(drawer);
  }

  it("hiện mức chuẩn, xin thêm món chưa xin", async () => {
    const user = userEvent.setup();
    const drawer = await openEquipment(user);
    apiMock.onPost(equipmentApiPath).reply(201, { id: "request-new" });

    expect(
      drawer.getByText("Phòng nào cũng có: 2 Micro. Chỉ xin những gì cần thêm."),
    ).toBeInTheDocument();
    await user.click(drawer.getByRole("combobox"));
    // Micro đã xin nên không còn trong ô chọn
    expect(
      screen.queryByText("Micro", { selector: ".ant-select-item-option-content" }),
    ).not.toBeInTheDocument();
    await user.click(
      await screen.findByText("Bảng viết", { selector: ".ant-select-item-option-content" }),
    );
    await user.click(drawer.getByRole("button", { name: viText.speaking.equipment.send }));

    expect(await screen.findByText(viText.speaking.equipment.sent)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
      serviceItemId: "item-board",
      quantity: 1,
    });
  });

  it("sửa số lượng rồi rút yêu cầu đang chờ", async () => {
    const user = userEvent.setup();
    const drawer = await openEquipment(user);
    apiMock.onPut(`${equipmentApiPath}/request-1`).reply(204);
    apiMock.onDelete(`${equipmentApiPath}/request-1`).reply(204);

    await user.click(drawer.getByRole("button", { name: viText.common.edit }));
    const quantity = drawer.getAllByRole("spinbutton")[0];
    await user.clear(quantity);
    await user.type(quantity, "3");
    await user.click(drawer.getByRole("button", { name: viText.common.save }));
    expect(await screen.findByText(viText.speaking.equipment.saved)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.put.at(-1)?.data as string)).toEqual({ quantity: 3 });

    await user.click(drawer.getByRole("button", { name: viText.speaking.equipment.withdraw }));
    await confirmPopover(user, 'Rút yêu cầu "Micro"?');
    await waitFor(() => expect(apiMock.history.delete).toHaveLength(1));
  });
});
