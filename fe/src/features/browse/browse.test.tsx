// browse.test.tsx — test trang công khai (Shell B — UC10, UC11, UC13): Trang chủ (thẻ, tìm, lọc, rỗng),
// ô tìm ở header, chi tiết hội nghị theo người xem (khách / đã đăng ký / đã đóng), sao quan tâm,
// lọc phiên, ngăn kéo chi tiết phiên, tab Giới thiệu, 404; chương trình đã công bố theo ngày / theo track (T5.3).
import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import {
  guestProgram,
  publicConference,
  publicConferencePage,
  publicSession,
  registeredProgram,
  scheduledProgram,
} from "@/test/browseFixtures";
import { attendeeSession } from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";
import type { Program, PublicConferenceDetail } from "./types";

const conferenceApiPath = "/conferences/conf-1";

function mockConference(conference: PublicConferenceDetail, program: Program) {
  apiMock.onGet(conferenceApiPath).reply(200, conference);
  apiMock.onGet(`${conferenceApiPath}/program`).reply(200, program);
}

// Tham số của lần gọi danh sách gần nhất.
function lastListParams() {
  const listCalls = apiMock.history.get.filter((call) => call.url === "/conferences");
  return listCalls[listCalls.length - 1]?.params as Record<string, unknown>;
}

describe("Trang chủ", () => {
  it("hiện thẻ hội nghị: hạn đăng ký, ngày · địa điểm, số phiên, giá thấp nhất / miễn phí", async () => {
    apiMock.onGet("/conferences").reply(200, publicConferencePage);
    await renderApp("/");

    expect(screen.getByRole("heading", { name: viText.browse.title })).toBeInTheDocument();
    const firstCard = await screen.findByRole("link", { name: "Công nghệ Xanh 2026" });
    expect(within(firstCard).getByText("Nhận đăng ký đến 01/12")).toBeInTheDocument();
    expect(within(firstCard).getByText(/Hội trường A/)).toBeInTheDocument();
    expect(within(firstCard).getByText("12 phiên")).toBeInTheDocument();
    expect(within(firstCard).getByText(/Từ 100\.000/)).toBeInTheDocument();

    const secondCard = screen.getByRole("link", { name: "Hội thảo Dữ liệu mở" });
    expect(
      within(secondCard).getByText(viText.conference.status.RegistrationClosed),
    ).toBeInTheDocument();
    expect(within(secondCard).getByText(viText.ticketTypes.free)).toBeInTheDocument();
    expect(screen.getByText("2 hội nghị")).toBeInTheDocument();
    expect(lastListParams()).toEqual({ filter: "upcoming", page: 1 });
  });

  it("tìm và đổi bộ lọc gọi lại API; không có kết quả → Xóa bộ lọc về mặc định", async () => {
    apiMock.onGet("/conferences").reply((config) => {
      const params = config.params as { q?: string };
      return [
        200,
        params.q ? { ...publicConferencePage, items: [], total: 0 } : publicConferencePage,
      ];
    });
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/");
    await screen.findByRole("link", { name: "Công nghệ Xanh 2026" });

    await user.click(screen.getByText(viText.browse.filters.open));
    await waitFor(() => expect(lastListParams()).toEqual({ filter: "open", page: 1 }));

    await user.type(screen.getByLabelText(viText.browse.search), "xyz{Enter}");
    expect(await screen.findByText(viText.browse.empty)).toBeInTheDocument();
    expect(lastListParams()).toEqual({ filter: "open", page: 1, q: "xyz" });
    expect(memoryRouter.state.location.search).toBe("?q=xyz&filter=open");

    await user.click(screen.getByRole("button", { name: viText.browse.clearFilters }));
    expect(await screen.findByRole("link", { name: "Công nghệ Xanh 2026" })).toBeInTheDocument();
    expect(memoryRouter.state.location.search).toBe("");
  });

  it("ô tìm ở header dẫn về trang chủ lọc theo chữ đã gõ", async () => {
    apiMock.onGet("/conferences").reply(200, publicConferencePage);
    mockConference(publicConference, guestProgram);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/conferences/conf-1");
    await screen.findByRole("heading", { name: "Công nghệ Xanh 2026" });

    await user.type(screen.getByLabelText(viText.shell.search), "xanh{Enter}");

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/"));
    expect(memoryRouter.state.location.search).toBe("?q=xanh");
    expect(screen.getByLabelText(viText.browse.search)).toHaveValue("xanh");
    await waitFor(() =>
      expect(lastListParams()).toEqual({ filter: "upcoming", page: 1, q: "xanh" }),
    );
  });

  it("bấm thẻ sang trang chi tiết hội nghị", async () => {
    apiMock.onGet("/conferences").reply(200, publicConferencePage);
    mockConference(publicConference, guestProgram);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/");

    await user.click(await screen.findByRole("link", { name: "Công nghệ Xanh 2026" }));

    expect(await screen.findByRole("heading", { name: "Công nghệ Xanh 2026" })).toBeInTheDocument();
    expect(memoryRouter.state.location.pathname).toBe("/conferences/conf-1");
  });
});

describe("Chi tiết hội nghị", () => {
  it("khách: hạn đăng ký, nút Đăng ký tham dự (cần đăng nhập), phiên gom theo track, không có sao", async () => {
    mockConference(publicConference, guestProgram);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp("/conferences/conf-1");

    expect(await screen.findByText("Nhận đăng ký đến 17:00 01/12/2026")).toBeInTheDocument();
    expect(screen.getByText(viText.browse.programHintGuest)).toBeInTheDocument();
    expect(screen.getByText("60 phút · Trần Long (Viện Công nghệ)")).toBeInTheDocument();
    expect(screen.getByText(`45 phút · ${viText.browse.speakersPending}`)).toBeInTheDocument();
    expect(screen.getAllByText(viText.browse.otherTrack).length).toBeGreaterThan(0);
    expect(screen.queryByRole("button", { name: /Quan tâm:/ })).toBeNull();

    await user.click(screen.getByRole("button", { name: viText.browse.register }));

    await waitFor(() => expect(memoryRouter.state.location.pathname).toBe("/login"));
  });

  it("tab Giới thiệu: mô tả, ngày tổ chức, chế độ duyệt, loại vé còn chỗ / hết vé", async () => {
    mockConference(publicConference, guestProgram);
    const user = userEvent.setup();
    await renderApp("/conferences/conf-1");

    await user.click(await screen.findByRole("tab", { name: viText.browse.about }));

    expect(await screen.findByText(publicConference.descriptionVi ?? "")).toBeInTheDocument();
    expect(screen.getByText(/08:00–12:00/)).toBeInTheDocument();
    expect(screen.getByText(viText.browse.approvalManual)).toBeInTheDocument();
    expect(screen.getByText("Còn 12 chỗ")).toBeInTheDocument();
    expect(screen.getByText("Hết vé · 4 người chờ")).toBeInTheDocument();
    expect(screen.getByText("Hết vé")).toBeInTheDocument();
  });

  it("lọc phiên theo track và theo tiêu đề", async () => {
    mockConference(publicConference, guestProgram);
    const user = userEvent.setup();
    await renderApp("/conferences/conf-1");
    await screen.findByText("AI trong nông nghiệp");

    // Chip "Khác" đứng trước tiêu đề nhóm "Khác"
    await user.click(screen.getAllByText(viText.browse.otherTrack)[0] as HTMLElement);
    expect(screen.queryByText("AI trong nông nghiệp")).toBeNull();
    expect(screen.getByText("Keynote: Kinh tế tuần hoàn")).toBeInTheDocument();

    await user.click(screen.getByText(viText.browse.allTracks));
    await user.type(screen.getByLabelText(viText.browse.searchSessions), "blockchain");
    expect(screen.getByText("Blockchain cho tín chỉ carbon")).toBeInTheDocument();
    expect(screen.queryByText("AI trong nông nghiệp")).toBeNull();

    await user.type(screen.getByLabelText(viText.browse.searchSessions), "xyz");
    expect(screen.getByText(viText.browse.noMatch)).toBeInTheDocument();
  });

  it("bấm tiêu đề phiên mở ngăn kéo: track, tóm tắt, diễn giả kèm đơn vị và tiểu sử", async () => {
    mockConference(publicConference, guestProgram);
    apiMock.onGet(`${conferenceApiPath}/sessions/session-1`).reply(200, publicSession);
    const user = userEvent.setup();
    await renderApp("/conferences/conf-1");

    await user.click(await screen.findByText("AI trong nông nghiệp"));

    const drawer = await screen.findByRole("dialog");
    expect(await within(drawer).findByText(publicSession.abstractVi ?? "")).toBeInTheDocument();
    expect(within(drawer).getByText("Công nghệ")).toBeInTheDocument();
    expect(within(drawer).getByText("Viện Công nghệ")).toBeInTheDocument();
    expect(within(drawer).getByText(publicSession.speakers[0]?.bio ?? "")).toBeInTheDocument();
    expect(within(drawer).getByText(viText.browse.timeNote)).toBeInTheDocument();
  });

  it("đã đăng ký: nhãn trạng thái + link, bấm sao lưu ngay cả bộ phiên quan tâm", async () => {
    apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
    mockConference(
      { ...publicConference, myRegistration: { status: "Pending", waitlistPosition: null } },
      registeredProgram,
    );
    apiMock.onPut("/me/registrations/conf-1/interests").reply(204);
    const user = userEvent.setup();
    await renderApp("/conferences/conf-1");

    expect(await screen.findByText(viText.registrations.status.Pending)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: viText.browse.viewMyRegistration })).toHaveAttribute(
      "href",
      "/me/registrations/conf-1",
    );
    expect(screen.queryByRole("button", { name: viText.browse.register })).toBeNull();
    expect(screen.getByText(viText.browse.programHintRegistered)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Quan tâm: AI trong nông nghiệp" })).toHaveAttribute(
      "aria-pressed",
      "true",
    );

    await user.click(
      screen.getByRole("button", { name: "Quan tâm: Blockchain cho tín chỉ carbon" }),
    );

    await waitFor(() => expect(apiMock.history.put).toHaveLength(1));
    expect(JSON.parse(apiMock.history.put[0]?.data as string)).toEqual({
      sessionIds: ["session-1", "session-2"],
    });
  });

  it("đã đóng đăng ký: nhãn trạng thái, sao bị khóa, khách thấy câu không nhận đăng ký", async () => {
    apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
    mockConference(
      {
        ...publicConference,
        status: "RegistrationClosed",
        myRegistration: { status: "Approved", waitlistPosition: null },
      },
      { ...registeredProgram, canEditInterests: false },
    );
    await renderApp("/conferences/conf-1");

    expect(await screen.findByText(viText.browse.programHintLocked)).toBeInTheDocument();
    expect(screen.getByText(viText.conference.status.RegistrationClosed)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Quan tâm: AI trong nông nghiệp" })).toBeDisabled();
  });

  it("khách xem hội nghị đã đóng: không có nút đăng ký", async () => {
    mockConference({ ...publicConference, status: "RegistrationClosed" }, guestProgram);
    await renderApp("/conferences/conf-1");

    expect(await screen.findByText(viText.browse.notAccepting)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: viText.browse.register })).toBeNull();
  });

  it("hội nghị không có (hoặc còn Nháp) → 404, nút về trang chủ", async () => {
    apiMock.onGet("/conferences/missing").reply(404, { code: "NotFound" });
    apiMock.onGet("/conferences/missing/program").reply(404, { code: "NotFound" });
    apiMock.onGet("/conferences").reply(200, publicConferencePage);
    const user = userEvent.setup();
    await renderApp("/conferences/missing");

    expect(await screen.findByText(viText.browse.notFound)).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: viText.browse.backHome }));

    expect(await screen.findByRole("heading", { name: viText.browse.title })).toBeInTheDocument();
  });
});

describe("Chương trình đã công bố (T5.3)", () => {
  const scheduledConference: PublicConferenceDetail = {
    ...publicConference,
    status: "Scheduled",
    myRegistration: { status: "Approved", waitlistPosition: null },
  };

  it("theo ngày: giờ, phòng, khung nghỉ, nhãn trùng giờ, nhóm chưa có giờ; theo track kèm ngày", async () => {
    apiMock.onPost("/auth/refresh").reply(200, attendeeSession);
    mockConference(scheduledConference, scheduledProgram);
    const user = userEvent.setup();
    await renderApp("/conferences/conf-1");

    expect(await screen.findByText("Thứ Năm 03/12")).toBeInTheDocument();
    expect(screen.getByText(viText.browse.programHintScheduled)).toBeInTheDocument();
    expect(screen.getByText("09:00–10:00 · P101 · Trần Long (Viện Công nghệ)")).toBeInTheDocument();
    expect(screen.getByText("12:00–13:00")).toBeInTheDocument();
    expect(screen.getByText("Nghỉ trưa")).toBeInTheDocument();
    expect(screen.getByText(viText.browse.unscheduledGroup)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: viText.browse.myAgenda })).toHaveAttribute(
      "href",
      "/me/registrations/conf-1/agenda",
    );

    // Chỉ phiên 2 (chưa chọn, trùng giờ phiên 1 đã chọn) có nhãn vàng
    expect(screen.getAllByText(viText.browse.conflictLabel)).toHaveLength(1);

    await user.click(screen.getByText(viText.browse.byTrack));

    expect(
      await screen.findByText("Thứ Năm 03/12 · 09:00–10:00 · P101 · Trần Long (Viện Công nghệ)"),
    ).toBeInTheDocument();
    expect(screen.queryByText("12:00–13:00")).toBeNull();
  });

  it("khách: không có sao, không có nhãn trùng giờ, câu mời đăng ký để có lịch cá nhân", async () => {
    mockConference(
      { ...publicConference, status: "Scheduled" },
      { ...scheduledProgram, myInterestSessionIds: null, canEditInterests: false },
    );
    await renderApp("/conferences/conf-1");

    expect(await screen.findByText(viText.browse.programHintGuestScheduled)).toBeInTheDocument();
    expect(screen.queryByText(viText.browse.conflictLabel)).toBeNull();
    expect(screen.queryByRole("button", { name: /Quan tâm:/ })).toBeNull();
    expect(screen.queryByRole("link", { name: viText.browse.myAgenda })).toBeNull();
  });
});
