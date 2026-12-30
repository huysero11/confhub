// attend.test.tsx — test phía người tham dự (UC12, UC13): Form đăng ký (gửi đúng dữ liệu, 3 kiểu kết quả,
// lỗi số vé vừa đổi, đã đăng ký thì chuyển trang, không nhận đăng ký, khách phải đăng nhập),
// Đăng ký của tôi (danh sách, rỗng, menu người dùng), Chi tiết đăng ký (sửa chế độ ăn / phiên, khóa, từ chối),
// Lịch của tôi (T5.3: theo ngày, trùng giờ, bỏ sao, chưa công bố).
import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import {
  guestProgram,
  meals,
  myRegistration,
  myRegistrationItems,
  publicConference,
  registeredProgram,
} from "@/test/browseFixtures";
import { attendeeSession } from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";
import type { PublicConferenceDetail } from "@/features/browse/types";
import type { MyAgenda, MyRegistration, RegisterResponse } from "./types";

const conferenceApiPath = "/conferences/conf-1";
const registerPath = "/conferences/conf-1/register";

function mockRegisterPage(conference: PublicConferenceDetail = publicConference) {
  apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
  apiMock.onGet(conferenceApiPath).reply(200, conference);
  apiMock.onGet(`${conferenceApiPath}/program`).reply(200, guestProgram);
}

function mockMyRegistrationPage(registration: MyRegistration) {
  apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
  apiMock.onGet("/me/registrations/conf-1").reply(200, registration);
  apiMock.onGet(`${conferenceApiPath}/program`).reply(200, registeredProgram);
}

// Chọn vé sinh viên (hết vé), suất chay, dị ứng hải sản, 1 phiên quan tâm rồi gửi.
async function fillAndSubmit(user: ReturnType<typeof userEvent.setup>) {
  await user.click(await screen.findByRole("radio", { name: /Vé sinh viên/ }));
  await user.click(screen.getByText(viText.registrations.diet.Vegetarian));
  await user.click(screen.getByRole("checkbox", { name: viText.registrations.allergies.Seafood }));
  await user.click(screen.getByRole("checkbox", { name: /AI trong nông nghiệp/ }));
  await user.click(screen.getByRole("button", { name: viText.attend.submit }));
}

describe("Form đăng ký", () => {
  it("gửi đúng loại vé, chế độ ăn, phiên quan tâm; hết vé → kết quả danh sách chờ kèm vị trí", async () => {
    mockRegisterPage();
    const waitlisted: RegisterResponse = { status: "Waitlisted", waitlistPosition: 3 };
    apiMock.onPost(`${conferenceApiPath}/registrations`).reply(201, waitlisted);
    const user = userEvent.setup();
    await renderApp(registerPath);

    expect(await screen.findByText("Hạn đăng ký: 17:00 01/12/2026")).toBeInTheDocument();
    expect(
      screen.getByText("Hết vé — đăng ký vào danh sách chờ (4 người đang chờ)"),
    ).toBeInTheDocument();
    await fillAndSubmit(user);

    expect(await screen.findByText(viText.attend.result.waitlistTitle)).toBeInTheDocument();
    expect(screen.getByText(/Vé sinh viên đã hết, bạn ở vị trí 3/)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
      ticketTypeId: "ticket-2",
      dietType: "Vegetarian",
      allergies: ["Seafood"],
      sessionIds: ["session-1"],
      optionalBreakIds: [],
    });
  });

  it("được duyệt ngay → báo email đã gửi, bấm Xem đăng ký của tôi", async () => {
    mockRegisterPage({ ...publicConference, requireApproval: false });
    apiMock
      .onPost(`${conferenceApiPath}/registrations`)
      .reply(201, { status: "Approved", waitlistPosition: null });
    apiMock.onGet("/me/registrations/conf-1").reply(200, myRegistration);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(registerPath);

    expect(await screen.findByText(viText.attend.approvalAuto)).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: viText.attend.submit }));

    expect(await screen.findByText(viText.attend.result.approvedTitle)).toBeInTheDocument();
    expect(screen.getByText(/an@example\.com/)).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: viText.attend.result.viewMine }));
    await waitFor(() =>
      expect(memoryRouter.state.location.pathname).toBe("/me/registrations/conf-1"),
    );
  });

  it("chờ duyệt → báo ban tổ chức sẽ duyệt", async () => {
    mockRegisterPage();
    apiMock
      .onPost(`${conferenceApiPath}/registrations`)
      .reply(201, { status: "Pending", waitlistPosition: null });
    const user = userEvent.setup();
    await renderApp(registerPath);

    await user.click(await screen.findByRole("button", { name: viText.attend.submit }));

    expect(await screen.findByText(viText.attend.result.pendingTitle)).toBeInTheDocument();
    expect(screen.getByText(viText.attend.result.pendingBody)).toBeInTheDocument();
  });

  it("người khác vừa giữ chỗ cuối (409 ConcurrencyConflict) → báo kiểm tra lại, vẫn ở form", async () => {
    mockRegisterPage();
    apiMock
      .onPost(`${conferenceApiPath}/registrations`)
      .reply(409, { code: "ConcurrencyConflict" });
    const user = userEvent.setup();
    await renderApp(registerPath);

    await user.click(await screen.findByRole("button", { name: viText.attend.submit }));

    expect(await screen.findByText(viText.attend.concurrencyError)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: viText.attend.submit })).toBeInTheDocument();
  });

  it("đã đăng ký hội nghị này → chuyển sang Chi tiết đăng ký", async () => {
    mockRegisterPage({
      ...publicConference,
      myRegistration: { status: "Pending", waitlistPosition: null },
    });
    apiMock.onGet("/me/registrations/conf-1").reply(200, myRegistration);
    const { memoryRouter } = await renderApp(registerPath);

    await waitFor(() =>
      expect(memoryRouter.state.location.pathname).toBe("/me/registrations/conf-1"),
    );
  });

  it("hội nghị không nhận đăng ký → báo, không có form", async () => {
    mockRegisterPage({ ...publicConference, status: "RegistrationClosed" });
    await renderApp(registerPath);

    expect(await screen.findByText(viText.attend.notOpenTitle)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: viText.attend.submit })).toBeNull();
  });

  it("khách mở form → sang trang đăng nhập", async () => {
    const { memoryRouter } = await renderApp(registerPath);

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/login"));
  });
});

describe("Đăng ký của tôi", () => {
  it("menu người dùng có mục Đăng ký của tôi; danh sách có trạng thái, bấm thẻ sang chi tiết", async () => {
    mockMyRegistrationPage(myRegistration);
    apiMock.onGet("/me/registrations").reply(200, myRegistrationItems);
    apiMock.onGet("/conferences").reply(200, { items: [], page: 1, pageSize: 12, total: 0 });
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/");

    await user.click(await screen.findByRole("button", { name: /Tài khoản của Trần An/ }));
    await user.click(
      await screen.findByRole("menuitem", { name: viText.auth.userMenu.myRegistrations }),
    );

    expect(await screen.findByText("Công nghệ Xanh 2026")).toBeInTheDocument();
    expect(screen.getByText(viText.registrations.status.Pending)).toBeInTheDocument();
    expect(screen.getByText(/vị trí 2/)).toBeInTheDocument();
    expect(screen.getByText(/Hội trường A · Vé thường/)).toBeInTheDocument();

    await user.click(screen.getByText("Công nghệ Xanh 2026"));
    await waitFor(() =>
      expect(memoryRouter.state.location.pathname).toBe("/me/registrations/conf-1"),
    );
  });

  it("chưa đăng ký hội nghị nào → nút Tìm hội nghị về trang chủ", async () => {
    apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
    apiMock.onGet("/me/registrations").reply(200, []);
    apiMock.onGet("/conferences").reply(200, { items: [], page: 1, pageSize: 12, total: 0 });
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/me/registrations");

    expect(await screen.findByText(viText.attend.myEmpty)).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: viText.attend.findConference }));

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/"));
  });
});

describe("Chi tiết đăng ký", () => {
  it("sửa chế độ ăn: Lưu chỉ bật khi đã đổi, gửi chế độ ăn + dị ứng", async () => {
    mockMyRegistrationPage(myRegistration);
    apiMock.onPut("/me/registrations/conf-1").reply(204);
    const user = userEvent.setup();
    await renderApp("/me/registrations/conf-1");

    expect(await screen.findByText(/Vé thường · 300\.000/)).toBeInTheDocument();
    const mealForm = screen.getByRole("form", { name: viText.attend.mealTitle });
    const saveButtons = screen.getAllByRole("button", { name: viText.common.save });
    expect(saveButtons[0]).toBeDisabled();

    await user.click(screen.getByText(viText.registrations.diet.Vegetarian));
    await user.click(saveButtons[0] as HTMLElement);

    expect(await screen.findByText(viText.attend.saved)).toBeInTheDocument();
    expect(mealForm).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.put[0]?.data as string)).toEqual({
      dietType: "Vegetarian",
      allergies: ["Seafood"],
    });
  });

  it("sửa phiên quan tâm: gửi cả bộ phiên đã chọn", async () => {
    mockMyRegistrationPage(myRegistration);
    apiMock.onPut("/me/registrations/conf-1/interests").reply(204);
    const user = userEvent.setup();
    await renderApp("/me/registrations/conf-1");

    await user.click(
      await screen.findByRole("checkbox", { name: /Blockchain cho tín chỉ carbon/ }),
    );
    expect(screen.getByText("Đã chọn 2")).toBeInTheDocument();
    await user.click(screen.getAllByRole("button", { name: viText.common.save })[1] as HTMLElement);

    await waitFor(() => expect(apiMock.history.put).toHaveLength(1));
    expect(JSON.parse(apiMock.history.put[0]?.data as string)).toEqual({
      sessionIds: ["session-1", "session-2"],
    });
  });

  it("đã đóng đăng ký → chỉ xem: báo khóa, không có nút Lưu", async () => {
    mockMyRegistrationPage({ ...myRegistration, canEdit: false, canEditInterests: false });
    await renderApp("/me/registrations/conf-1");

    expect(await screen.findByText(viText.attend.lockedNote)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: viText.common.save })).toBeNull();
    expect(screen.getByRole("checkbox", { name: /AI trong nông nghiệp/ })).toBeDisabled();
  });

  it("bị từ chối → báo, không còn phần chế độ ăn / phiên quan tâm", async () => {
    mockMyRegistrationPage({ ...myRegistration, status: "Rejected", canEdit: false });
    await renderApp("/me/registrations/conf-1");

    expect(await screen.findByText(viText.attend.rejectedNote)).toBeInTheDocument();
    expect(screen.queryByText(viText.attend.mealTitle)).toBeNull();
  });

  it("chưa đăng ký hội nghị này → 404", async () => {
    apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
    apiMock.onGet("/me/registrations/conf-9").reply(404, { code: "NotFound" });
    apiMock.onGet("/conferences/conf-9/program").reply(200, guestProgram);
    await renderApp("/me/registrations/conf-9");

    expect(await screen.findByText(viText.attend.notRegistered)).toBeInTheDocument();
  });
});

describe("Lịch của tôi (T5.3)", () => {
  const agendaPath = "/me/registrations/conf-1/agenda";

  // Đã công bố: phiên 1 (09:00–10:00) và phiên 2 (09:30–10:15) cùng ngày trùng giờ; phiên 3 chưa có giờ.
  const scheduledAgenda: MyAgenda = {
    isScheduled: true,
    registrationStatus: "Approved",
    conflictPairCount: 1,
    canEditInterests: true,
    days: [
      {
        date: "2026-12-03",
        items: [
          {
            sessionId: "session-1",
            titleVi: "AI trong nông nghiệp",
            titleEn: "AI in agriculture",
            colorIndex: 0,
            startTime: "09:00",
            endTime: "10:00",
            roomName: "P101",
            speakerNames: ["Trần Long"],
            conflictsWith: ["session-2"],
          },
          {
            sessionId: "session-2",
            titleVi: "Blockchain cho tín chỉ carbon",
            titleEn: "Blockchain for carbon credits",
            colorIndex: 0,
            startTime: "09:30",
            endTime: "10:15",
            roomName: "P102",
            speakerNames: [],
            conflictsWith: ["session-1"],
          },
        ],
      },
    ],
    unscheduled: [
      {
        sessionId: "session-3",
        titleVi: "Keynote: Kinh tế tuần hoàn",
        titleEn: "Keynote: Circular economy",
        colorIndex: null,
        durationMinutes: 90,
        speakerNames: ["Đỗ An"],
      },
    ],
  };

  const scheduledRegistration: MyRegistration = {
    ...myRegistration,
    status: "Approved",
    conferenceStatus: "Scheduled",
    interestSessionIds: ["session-1", "session-2", "session-3"],
    canEdit: false,
    canEditInterests: true,
  };

  function mockAgendaPage(registration: MyRegistration, agenda: MyAgenda) {
    mockMyRegistrationPage(registration);
    apiMock.onGet(agendaPath).reply(200, agenda);
  }

  it("theo ngày: giờ, phòng, cặp trùng giờ; bỏ sao gửi lại cả bộ phiên quan tâm", async () => {
    mockAgendaPage(scheduledRegistration, scheduledAgenda);
    apiMock.onPut("/me/registrations/conf-1/interests").reply(204);
    const user = userEvent.setup();
    await renderApp(agendaPath);

    expect(await screen.findByText(/1 cặp phiên trùng giờ/)).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: viText.attend.tabAgenda })).toHaveAttribute(
      "aria-selected",
      "true",
    );
    expect(screen.getByText("Thứ Năm 03/12")).toBeInTheDocument();
    expect(screen.getByText("P101 · Trần Long")).toBeInTheDocument();
    expect(screen.getByText("Trùng giờ với «Blockchain cho tín chỉ carbon»")).toBeInTheDocument();
    expect(screen.getByText(viText.attend.agenda.unscheduledTitle)).toBeInTheDocument();

    await user.click(
      screen.getByRole("button", { name: "Bỏ «Blockchain cho tín chỉ carbon» khỏi lịch của tôi" }),
    );

    await waitFor(() => expect(apiMock.history.put).toHaveLength(1));
    expect(JSON.parse(apiMock.history.put[0]?.data as string)).toEqual({
      sessionIds: ["session-1", "session-3"],
    });
  });

  it("tab Đăng ký sau công bố: chế độ ăn khóa, phiên quan tâm vẫn sửa được", async () => {
    mockAgendaPage(scheduledRegistration, scheduledAgenda);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(agendaPath);

    await user.click(await screen.findByRole("tab", { name: viText.attend.tabRegistration }));

    await waitFor(() =>
      expect(memoryRouter.state.location.pathname).toBe("/me/registrations/conf-1"),
    );
    expect(await screen.findByText(viText.attend.interestsOnlyNote)).toBeInTheDocument();
    expect(screen.getByRole("checkbox", { name: /AI trong nông nghiệp/ })).toBeEnabled();
  });

  it("chưa công bố: phiên quan tâm không có giờ, sao khóa", async () => {
    mockAgendaPage(
      { ...myRegistration, canEdit: false, canEditInterests: false },
      {
        ...scheduledAgenda,
        isScheduled: false,
        registrationStatus: "Pending",
        conflictPairCount: 0,
        canEditInterests: false,
        days: [],
      },
    );
    await renderApp(agendaPath);

    expect(await screen.findByText(viText.attend.agenda.notPublished)).toBeInTheDocument();
    expect(screen.getByText(viText.attend.agenda.notApproved)).toBeInTheDocument();
    expect(screen.getByText("90 phút · Đỗ An")).toBeInTheDocument();
    expect(
      screen.getByRole("button", { name: "Bỏ «Keynote: Kinh tế tuần hoàn» khỏi lịch của tôi" }),
    ).toBeDisabled();
  });
});

describe("Suất ăn trong khung nghỉ (T6.2)", () => {
  it("form đăng ký: suất gồm trong vé tick sẵn và khóa, chọn suất tự chọn → gửi đúng khung", async () => {
    mockRegisterPage({ ...publicConference, meals });
    apiMock
      .onPost(`${conferenceApiPath}/registrations`)
      .reply(201, { status: "Pending", waitlistPosition: null });
    const user = userEvent.setup();
    await renderApp(registerPath);

    const included = await screen.findByRole("checkbox", { name: /Cơm trưa/ });
    expect(included).toBeChecked();
    expect(included).toBeDisabled();
    await user.click(screen.getByRole("checkbox", { name: /Tea break/ }));
    await user.click(screen.getByRole("button", { name: viText.attend.submit }));

    expect(await screen.findByText(viText.attend.result.pendingTitle)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toMatchObject({
      optionalBreakIds: ["break-2"],
    });
  });

  it("chi tiết đăng ký: bỏ suất tự chọn → Lưu gọi cả chế độ ăn lẫn suất", async () => {
    mockMyRegistrationPage({ ...myRegistration, meals, selectedBreakIds: ["break-2"] });
    apiMock.onPut("/me/registrations/conf-1").reply(204);
    apiMock.onPut("/me/registrations/conf-1/meals").reply(204);
    const user = userEvent.setup();
    await renderApp("/me/registrations/conf-1");

    const optional = await screen.findByRole("checkbox", { name: /Tea break/ });
    expect(optional).toBeChecked();
    await user.click(optional);
    const mealForm = screen.getByRole("form", { name: viText.attend.mealTitle });
    await user.click(within(mealForm).getByRole("button", { name: viText.common.save }));

    expect(await screen.findByText(viText.attend.saved)).toBeInTheDocument();
    expect(apiMock.history.put.map((request) => request.url)).toEqual([
      "/me/registrations/conf-1",
      "/me/registrations/conf-1/meals",
    ]);
    expect(JSON.parse(apiMock.history.put[1].data as string)).toEqual({ breakIds: [] });
  });

  it("đã đóng đăng ký → suất tự chọn chỉ còn xem", async () => {
    mockMyRegistrationPage({
      ...myRegistration,
      meals,
      selectedBreakIds: ["break-2"],
      canEdit: false,
      canEditInterests: false,
    });
    await renderApp("/me/registrations/conf-1");

    expect(await screen.findByRole("checkbox", { name: /Tea break/ })).toBeDisabled();
    expect(screen.getByText(viText.attend.lockedNote)).toBeInTheDocument();
  });
});
