// conferences.test.tsx — test chặn route, Shell A và các màn hội nghị qua router thật,
// axios giả (apiMock) thay backend.
import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import {
  attendeeSession,
  conferenceDetail,
  conferenceListItem,
  conferencePath,
  organizerSession,
} from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";

const apiConferencePath = "/manage/conferences/conf-1";

function fillField(label: string, text: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value: text } });
}

describe("chặn route và Shell A", () => {
  it("chưa đăng nhập → đăng nhập → quay lại đúng trang đang mở", async () => {
    apiMock.onPost("/auth/login").reply(200, organizerSession);
    apiMock.onGet(apiConferencePath).reply(200, conferenceDetail);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(`${conferencePath}/days`);

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/login"));
    expect(memoryRouter.state.location.search).toBe(
      "?returnUrl=%2Fmanage%2Fconferences%2Fconf-1%2Fdays",
    );

    const form = within(await screen.findByRole("form", { name: viText.auth.login.title }));
    fillField(viText.auth.fields.email, "lan@example.com");
    fillField(viText.auth.fields.password, "Password123");
    await user.click(form.getByRole("button", { name: viText.auth.header.login }));

    // Lần đầu tải cả Shell A sau khi đăng nhập: máy Windows chạy đủ bộ test có lúc quá 5 giây mặc định → chờ lâu hơn.
    expect(
      await screen.findByRole("heading", { name: viText.days.title }, { timeout: 20_000 }),
    ).toBeInTheDocument();
    expect(memoryRouter.state.location.pathname).toBe(`${conferencePath}/days`);
  });

  it("người tham dự mở trang quản lý → 403, menu không có Trang quản lý", async () => {
    apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/manage/conferences");

    expect(await screen.findByText(viText.forbidden.title)).toBeInTheDocument();
    expect(memoryRouter.state.location.pathname).toBe("/forbidden");

    await user.click(screen.getByRole("button", { name: /Tài khoản của Trần An/ }));
    expect(await screen.findByText(attendeeSession.user.email)).toBeInTheDocument();
    expect(screen.queryByRole("menuitem", { name: viText.auth.userMenu.manage })).toBeNull();
  });

  it("BTC thiếu Room.Manage: không có mục Phòng, mở thẳng trang Phòng → 403", async () => {
    apiMock.onPost("/auth/refresh").reply(200, {
      ...organizerSession,
      user: { ...organizerSession.user, permissions: ["Conference.Manage"] },
    });
    apiMock.onGet(apiConferencePath).reply(200, conferenceDetail);
    apiMock.onGet(`${apiConferencePath}/rooms`).reply(200, []);
    apiMock.onGet(`${apiConferencePath}/sessions`).reply(200, []);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(conferencePath);

    // Test chạy như màn nhỏ → sidebar nằm trong Drawer, mở bằng nút ở header
    await user.click(await screen.findByRole("button", { name: viText.shellA.openMenu }));
    const menu = await screen.findByRole("menu", { name: viText.shellA.menuLabel });
    expect(within(menu).getByText(viText.shellA.days)).toBeInTheDocument();
    expect(within(menu).queryByText(viText.shellA.rooms)).toBeNull();

    await memoryRouter.navigate(`${conferencePath}/rooms`);
    expect(await screen.findByText(viText.forbidden.title)).toBeInTheDocument();
  });

  it("BTC đăng xuất ở trang quản lý → về trang chủ (không sang trang đăng nhập)", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onPost("/auth/logout").reply(204);
    apiMock.onGet("/manage/conferences").reply(200, []);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/manage/conferences");

    await user.click(await screen.findByRole("button", { name: /Tài khoản của Mai Lan/ }));
    await user.click(await screen.findByRole("menuitem", { name: viText.auth.userMenu.logout }));

    expect(await screen.findByRole("heading", { name: viText.browse.title })).toBeInTheDocument();
    expect(memoryRouter.state.location.pathname).toBe("/");
  });
});

describe("hội nghị của tôi", () => {
  it("hiện thẻ hội nghị với ngày, địa điểm, số liệu; bấm Mở sang Tổng quan", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet("/manage/conferences").reply(200, [conferenceListItem]);
    apiMock.onGet(apiConferencePath).reply(200, conferenceDetail);
    apiMock.onGet(`${apiConferencePath}/rooms`).reply(200, []);
    apiMock.onGet(`${apiConferencePath}/sessions`).reply(200, []);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/manage/conferences");

    expect(await screen.findByText(conferenceListItem.nameVi)).toBeInTheDocument();
    expect(screen.getByText("02–03/12/2027 · Hội trường A")).toBeInTheDocument();
    expect(screen.getByText("4/5")).toBeInTheDocument();
    expect(screen.getByText(viText.conference.status.Draft)).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: `Mở ${conferenceListItem.nameVi}` }));
    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe(conferencePath));
  });

  it("có việc chờ duyệt → thẻ hiện dòng Cần xử lý, bấm sang thẳng tab yêu cầu thiết bị", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet("/manage/conferences").reply(200, [
      {
        ...conferenceListItem,
        status: "RegistrationOpen",
        pendingRegistrationCount: 2,
        pendingEquipmentRequestCount: 1,
      },
      // Đã kết thúc thì không duyệt được nữa → không nhắc
      {
        ...conferenceListItem,
        id: "conf-2",
        nameVi: "Hội nghị cũ",
        status: "Finished",
        pendingEquipmentRequestCount: 5,
      },
    ]);
    await renderApp("/manage/conferences");

    expect(await screen.findByRole("link", { name: "2 đăng ký chờ duyệt" })).toHaveAttribute(
      "href",
      `${conferencePath}/registrations`,
    );
    expect(screen.getByRole("link", { name: "1 yêu cầu thiết bị" })).toHaveAttribute(
      "href",
      `${conferencePath}/services?tab=requests`,
    );
    expect(screen.queryByText("5 yêu cầu thiết bị")).toBeNull();
  });

  it("chưa có hội nghị → màn trống có nút tạo", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet("/manage/conferences").reply(200, []);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/manage/conferences");

    expect(await screen.findByText(viText.conferences.list.emptyTitle)).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: /Tạo hội nghị/ }));
    expect(memoryRouter.state.location.pathname).toBe("/manage/conferences/new");
  });
});

describe("tạo hội nghị", () => {
  it("kiểm tra ô, gán lỗi backend vào ô ngày, tạo xong sang tab Ngày", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onPost("/manage/conferences").replyOnce(400, {
      code: "Validation",
      errors: { EndDate: ["TooManyDays"] },
    });
    apiMock.onPost("/manage/conferences").reply(201, { id: "conf-1" });
    apiMock.onGet(apiConferencePath).reply(200, conferenceDetail);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/manage/conferences/new");
    const form = within(await screen.findByRole("form", { name: viText.conferences.create.title }));
    const submitButton = form.getByRole("button", { name: viText.conferences.create.submit });

    // Để trống → lỗi bắt buộc, không gọi API
    await user.click(submitButton);
    expect(await screen.findAllByText(viText.validation.NotEmptyValidator)).not.toHaveLength(0);
    expect(
      apiMock.history.post.filter((request) => request.url === "/manage/conferences"),
    ).toHaveLength(0);

    // Mô tả tiếng Việt mà thiếu tiếng Anh → lỗi song ngữ
    fillField(viText.conference.fields.nameVi, " Công nghệ Xanh 2027 ");
    fillField(viText.conference.fields.nameEn, "Green Tech 2027");
    fillField(viText.conference.fields.descriptionVi, "Mô tả");
    fillField(viText.conference.fields.venue, "Hội trường A");
    await user.click(screen.getByLabelText(viText.conference.fields.dates));
    await user.keyboard("02/12/2027{Enter}");
    await user.keyboard("03/12/2027{Enter}");
    await user.click(screen.getByLabelText(viText.conference.fields.registrationCloseAt));
    await user.keyboard("01/12/2027 23:59{Enter}");
    await user.click(submitButton);
    expect(await screen.findByText(viText.validation.TranslationRequired)).toBeInTheDocument();

    // Đủ dữ liệu → lần 1 backend báo quá 14 ngày (gán vào ô ngày), lần 2 tạo được
    fillField(viText.conference.fields.descriptionEn, "Description");
    await user.click(submitButton);
    expect(await screen.findByText(viText.errors.TooManyDays)).toBeInTheDocument();
    await user.click(submitButton);
    await waitFor(() =>
      expect(memoryRouter.state.location.pathname).toBe(`${conferencePath}/days`),
    );

    const createRequests = apiMock.history.post.filter(
      (request) => request.url === "/manage/conferences",
    );
    expect(JSON.parse(createRequests[1].data as string)).toEqual({
      nameVi: "Công nghệ Xanh 2027",
      nameEn: "Green Tech 2027",
      descriptionVi: "Mô tả",
      descriptionEn: "Description",
      venue: "Hội trường A",
      registrationCloseAt: "2027-12-01T23:59:00+07:00",
      requireApproval: true,
      startDate: "2027-12-02",
      endDate: "2027-12-03",
      dayStartTime: "08:00",
      dayEndTime: "17:00",
    });
  });
});

describe("tổng quan", () => {
  function mockOverviewApis() {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet(apiConferencePath).reply(200, conferenceDetail);
    apiMock.onGet(`${apiConferencePath}/rooms`).reply(200, [
      { id: "room-1", name: "P101", capacity: 100 },
      { id: "room-2", name: "P102", capacity: 60 },
    ]);
    // Người speaker-1 nhận lời 2 phiên → đếm 1 lần
    apiMock.onGet(`${apiConferencePath}/sessions`).reply(200, [
      {
        id: "session-1",
        warnings: ["NoRoomBigEnough"],
        speakers: [
          { speakerId: "speaker-1", invitationStatus: "Accepted" },
          { speakerId: "speaker-2", invitationStatus: "Pending" },
        ],
      },
      {
        id: "session-2",
        warnings: [],
        speakers: [{ speakerId: "speaker-1", invitationStatus: "Accepted" }],
      },
    ]);
    apiMock.onGet(`${apiConferencePath}/tracks`).reply(200, [{ id: "track-1" }]);
  }

  it("số liệu đúng; sửa địa điểm gửi PUT với hạn đăng ký theo giờ nơi tổ chức", async () => {
    mockOverviewApis();
    apiMock.onPut(apiConferencePath).reply(204);
    const user = userEvent.setup();
    await renderApp(conferencePath);

    expect(await screen.findByText("phòng · 160 chỗ")).toBeInTheDocument();
    expect(screen.getByText("phiên · 1 cần xem")).toBeInTheDocument();
    expect(screen.getByText("1/2")).toBeInTheDocument();

    // Nút Lưu chỉ bật khi đã đổi
    const form = within(screen.getByRole("form", { name: viText.conferences.overview.info }));
    const saveButton = form.getByRole("button", { name: viText.conferences.overview.save });
    expect(saveButton).toBeDisabled();
    expect(screen.getByLabelText(viText.conference.fields.registrationCloseAt)).toHaveValue(
      "01/12/2027 23:59",
    );

    fillField(viText.conference.fields.venue, " Hội trường B ");
    await user.click(saveButton);

    expect(await screen.findByText(viText.conferences.overview.saved)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.put[0].data as string)).toEqual({
      nameVi: "Công nghệ Xanh 2027",
      nameEn: "Green Tech 2027",
      descriptionVi: null,
      descriptionEn: null,
      venue: "Hội trường B",
      registrationCloseAt: "2027-12-01T23:59:00+07:00",
      requireApproval: true,
    });
  });

  it("xóa: nêu những gì sẽ mất, gõ đúng tên mới xóa được, xong về danh sách", async () => {
    mockOverviewApis();
    apiMock.onDelete(apiConferencePath).reply(204);
    apiMock.onGet("/manage/conferences").reply(200, []);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(conferencePath);

    await user.click(await screen.findByRole("button", { name: /Xóa hội nghị/ }));
    const dialog = within(await screen.findByRole("dialog"));
    expect(
      await dialog.findByText(
        "Xóa vĩnh viễn 2 ngày, 2 khung nghỉ, 2 phòng, 1 track, 2 phiên, 3 lời mời và giờ rảnh đã khai. Chỉ hội nghị ở trạng thái Nháp mới xóa được.",
      ),
    ).toBeInTheDocument();

    const deleteButton = dialog.getByRole("button", { name: viText.common.delete });
    expect(deleteButton).toBeDisabled();
    await user.type(dialog.getByLabelText(viText.conferences.delete.confirmLabel), "Công nghệ");
    expect(deleteButton).toBeDisabled();
    await user.type(dialog.getByLabelText(viText.conferences.delete.confirmLabel), " Xanh 2027");
    await user.click(deleteButton);

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/manage/conferences"));
    expect(apiMock.history.delete).toHaveLength(1);
  });

  it("hội nghị không ở trạng thái Nháp thì không có nút xóa; không tồn tại → Không tìm thấy", async () => {
    mockOverviewApis();
    apiMock
      .onGet(apiConferencePath)
      .reply(200, { ...conferenceDetail, status: "RegistrationOpen" });
    apiMock.onGet("/manage/conferences/missing").reply(404, { code: "NotFound" });
    const { memoryRouter } = await renderApp(conferencePath);

    expect(await screen.findAllByText(viText.conference.status.RegistrationOpen)).not.toHaveLength(
      0,
    );
    expect(screen.queryByRole("button", { name: /Xóa hội nghị/ })).toBeNull();

    await memoryRouter.navigate("/manage/conferences/missing");
    expect(await screen.findByText(viText.conference.notFoundTitle)).toBeInTheDocument();
  });
});

describe("ngày và khung nghỉ", () => {
  it("khung nghỉ chồng → báo tên khung bị chồng, không gọi API; thêm đúng thì gửi POST", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet(apiConferencePath).reply(200, conferenceDetail);
    apiMock.onPost(`${apiConferencePath}/days/day-1/breaks`).reply(201, { id: "break-3" });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/days`);

    const addBreakButtons = await screen.findAllByRole("button", { name: /Khung nghỉ/ });
    await user.click(addBreakButtons[0]);
    const dialog = within(await screen.findByRole("dialog"));
    fillField(viText.days.fields.breakName, "Nghỉ giữa giờ");
    await user.click(dialog.getByLabelText(viText.days.fields.breakHours));
    await user.keyboard("11:00{Enter}");
    await user.keyboard("11:45{Enter}");
    await user.click(dialog.getByRole("button", { name: viText.common.save }));

    expect(
      await dialog.findByText('Khung nghỉ chồng với "Nghỉ trưa" (11:30 – 13:00)'),
    ).toBeInTheDocument();
    expect(apiMock.history.post.filter((request) => request.url?.includes("/breaks"))).toHaveLength(
      0,
    );

    await user.click(dialog.getByLabelText(viText.days.fields.breakHours));
    await user.keyboard("{Control>}a{/Control}14:00{Enter}");
    await user.keyboard("{Control>}a{/Control}14:15{Enter}");
    await user.click(dialog.getByRole("button", { name: viText.common.save }));

    expect(await screen.findByText(viText.days.breakSaved)).toBeInTheDocument();
    const breakRequest = apiMock.history.post.find((request) => request.url?.includes("/breaks"));
    expect(JSON.parse(breakRequest?.data as string)).toEqual({
      name: "Nghỉ giữa giờ",
      startTime: "14:00",
      endTime: "14:15",
    });
  });

  it("xóa ngày báo số khung nghỉ và giờ rảnh mất theo; còn 1 ngày thì nút xóa tắt", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet(apiConferencePath).replyOnce(200, conferenceDetail);
    apiMock.onDelete(`${apiConferencePath}/days/day-2`).reply(204);
    apiMock
      .onGet(apiConferencePath)
      .reply(200, { ...conferenceDetail, days: [conferenceDetail.days[0]] });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/days`);

    const deleteButtons = await screen.findAllByRole("button", { name: viText.common.delete });
    // Thứ tự nút Xóa: ngày 1, khung nghỉ ngày 1, ngày 2, khung nghỉ ngày 2
    await user.click(deleteButtons[2]);
    const dialog = within(await screen.findByRole("dialog"));
    expect(
      dialog.getByText("Xóa kèm 1 khung nghỉ và 2 khoảng giờ rảnh diễn giả đã khai cho ngày này."),
    ).toBeInTheDocument();
    await user.click(dialog.getByRole("button", { name: viText.common.delete }));

    expect(await screen.findByText(viText.days.dayDeleted)).toBeInTheDocument();
    await waitFor(() =>
      expect(screen.getAllByRole("button", { name: viText.common.delete })[0]).toBeDisabled(),
    );
  });

  it("thêm ngày trùng → lỗi DayDateTaken hiện dưới ô ngày", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet(apiConferencePath).reply(200, conferenceDetail);
    apiMock.onPost(`${apiConferencePath}/days`).reply(422, { code: "DayDateTaken" });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/days`);

    await user.click(await screen.findByRole("button", { name: /Thêm ngày/ }));
    const dialog = within(await screen.findByRole("dialog"));
    await user.click(dialog.getByLabelText(viText.days.fields.date));
    await user.keyboard("02/12/2027{Enter}");
    await user.click(dialog.getByRole("button", { name: viText.common.save }));

    expect(await dialog.findByText(viText.errors.DayDateTaken)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
      date: "2027-12-02",
      startTime: "08:00",
      endTime: "17:00",
    });
  });
});
