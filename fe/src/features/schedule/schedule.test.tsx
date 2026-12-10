// schedule.test.tsx — test trang Lịch (BTC, G5): chưa có bản → chạy (gửi phương pháp + trọng số); bản nháp → lưới,
// chỉ số, cột chưa xếp + lý do, ngăn kéo đặt vị trí; công bố đủ điều kiện / bị chặn; bản công bố có vi phạm →
// cảnh báo, chấm đỏ ở sidebar, xếp lại gửi phiên ghim; các bản → xóa; thẻ Lịch ở Tổng quan; xóa phòng báo số phiên.
import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import { conferencePath, pendingRegistrationPage, sessionList } from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";
import {
  closedConference,
  draftDetail,
  draftVersionList,
  publishedOnlyList,
  readyDraftDetail,
  scheduledConference,
  scheduleOrganizerSession,
  stalePublishedDetail,
} from "@/test/scheduleFixtures";
import type { ConferenceDetail } from "@/features/conferences/types";
import type { ScheduleVersionDetail, ScheduleVersionList } from "./types";

const apiPath = "/manage/conferences/conf-1";
const versionsPath = `${apiPath}/schedule-versions`;
const schedulePath = `${conferencePath}/schedule`;

// Màn rộng: antd Grid đọc matchMedia("(min-width: …)") → trả true để trang vẽ lưới (không phải danh sách điện thoại).
beforeEach(() => {
  Object.defineProperty(window, "matchMedia", {
    writable: true,
    configurable: true,
    value: (query: string): MediaQueryList => ({
      matches: query.includes("min-width"),
      media: query,
      onchange: null,
      addListener: () => undefined,
      removeListener: () => undefined,
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
      dispatchEvent: () => false,
    }),
  });
});

function mockSchedule(
  conference: ConferenceDetail,
  versionList: ScheduleVersionList,
  details: ScheduleVersionDetail[],
) {
  apiMock.onPost("/auth/refresh").reply(200, scheduleOrganizerSession);
  apiMock.onGet(apiPath).reply(200, conference);
  apiMock.onGet(`${apiPath}/rooms`).reply(200, [
    { id: "room-1", name: "P101", capacity: 100, publishedSessionCount: 2 },
    { id: "room-2", name: "P102", capacity: 60, publishedSessionCount: 1 },
  ]);
  apiMock.onGet(`${apiPath}/sessions`).reply(200, sessionList);
  apiMock.onGet(`${apiPath}/ticket-types`).reply(200, []);
  apiMock.onGet(`${apiPath}/registrations`).reply(200, pendingRegistrationPage);
  apiMock.onGet(versionsPath).reply(200, versionList);
  for (const detail of details) {
    apiMock.onGet(`${versionsPath}/${detail.id}`).reply(200, detail);
  }
}

// Mở ô chọn antd rồi bấm lựa chọn có chữ đúng bằng label.
async function chooseOption(
  user: ReturnType<typeof userEvent.setup>,
  label: string,
  option: string,
) {
  await user.click(screen.getByRole("combobox", { name: label }));
  const options = await screen.findAllByTitle(option);
  await user.click(options[options.length - 1]);
}

describe("trang Lịch", () => {
  it("chưa có bản: thẻ điều kiện; chạy với M3 gửi phương pháp + trọng số rồi mở bản đang chạy", async () => {
    const emptyList: ScheduleVersionList = {
      runningVersionId: null,
      publishedVersionId: null,
      items: [],
    };
    mockSchedule(closedConference, emptyList, []);
    const runningList: ScheduleVersionList = {
      runningVersionId: "version-1",
      publishedVersionId: null,
      items: [{ ...draftVersionList.items[0], id: "version-1", number: 1, status: "Running" }],
    };
    apiMock.onPost(versionsPath).reply(202, { id: "version-1", number: 1, status: "Running" });
    apiMock.onGet(`${versionsPath}/version-1`).reply(200, {
      ...draftDetail,
      id: "version-1",
      number: 1,
      status: "Running",
      metrics: null,
      publishCheck: null,
      items: [],
    });
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(schedulePath);

    expect(await screen.findByText(viText.schedule.empty.title)).toBeInTheDocument();
    expect(screen.getByText(viText.schedule.empty.closed)).toBeInTheDocument();
    expect(await screen.findByText("2 phòng")).toBeInTheDocument();

    apiMock.onGet(versionsPath).reply(200, runningList);
    await user.click(screen.getByRole("button", { name: /Chạy xếp lịch/ }));
    const dialog = within(await screen.findByRole("dialog"));
    expect(
      dialog.getByText("Tạo Bản 1 từ dữ liệu hiện tại. Các bản cũ được giữ để so sánh."),
    ).toBeInTheDocument();
    await user.click(dialog.getByText(viText.schedule.run.advanced));
    await user.click(await dialog.findByText("M3"));
    await user.click(dialog.getByRole("button", { name: viText.schedule.run.ok }));

    await waitFor(() =>
      expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
        method: "LocalSearch",
        weights: { conflict: 0.7, load: 0.2, waste: 0.1 },
      }),
    );
    expect(await screen.findByText("Đang xếp lịch — Bản 1 (M4 — luyện kim)…")).toBeInTheDocument();
    expect(memoryRouter.state.location.search).toBe("?version=version-1");
  });

  it("bản nháp: lưới, chỉ số, cột chưa xếp + lý do; ngăn kéo đặt phiên chưa xếp vào vị trí chọn", async () => {
    mockSchedule(closedConference, draftVersionList, [draftDetail]);
    apiMock.onGet(`${versionsPath}/version-3/items/session-3/options`).reply(200, {
      cells: [
        { dayId: "day-1", startTime: "09:00", roomId: "room-1", codes: ["H3"] },
        { dayId: "day-1", startTime: "10:00", roomId: "room-1", codes: [] },
        { dayId: "day-1", startTime: "10:00", roomId: "room-2", codes: [] },
      ],
    });
    apiMock
      .onPut(`${versionsPath}/version-3/items/session-3/placement`)
      .reply(200, readyDraftDetail);
    const user = userEvent.setup();
    await renderApp(schedulePath);

    expect(await screen.findByLabelText("AI trong nông nghiệp")).toBeInTheDocument();
    expect(screen.getByText("2/3")).toBeInTheDocument();
    expect(screen.getByText("92%")).toBeInTheDocument();
    expect(screen.getByText("Chưa xếp (1)")).toBeInTheDocument();
    expect(
      screen.getByText("Lý do chính: hết phòng trống (H2 ở 6 mốc, H5 ở 2 mốc)"),
    ).toBeInTheDocument();
    expect(screen.getByText("Nghỉ trưa 11:30–13:00")).toBeInTheDocument();

    await user.click(screen.getByText("Nông nghiệp tuần hoàn"));
    const drawer = within(await screen.findByRole("dialog"));
    await chooseOption(user, viText.schedule.drawer.startTime, "10:00");
    expect(await drawer.findByText(viText.schedule.drawer.valid)).toBeInTheDocument();
    await user.click(drawer.getByRole("button", { name: viText.schedule.drawer.place }));

    await waitFor(() =>
      expect(JSON.parse(apiMock.history.put.at(-1)?.data as string)).toEqual({
        dayId: "day-1",
        startTime: "10:00",
        roomId: "room-1",
      }),
    );
    expect(await screen.findByText(viText.schedule.drawer.placed)).toBeInTheDocument();
    expect(await screen.findByText("Chưa xếp (0)")).toBeInTheDocument();
  });

  it("công bố khi còn phiên chưa xếp: hộp bị chặn, nút Công bố tắt", async () => {
    mockSchedule(closedConference, draftVersionList, [draftDetail]);
    const user = userEvent.setup();
    await renderApp(schedulePath);

    await user.click(await screen.findByRole("button", { name: /Công bố/ }));
    const dialog = within(await screen.findByRole("dialog"));
    expect(dialog.getByText("Chưa công bố được Bản 3")).toBeInTheDocument();
    expect(dialog.getByText(/1 phiên chưa xếp/)).toBeInTheDocument();
    expect(dialog.getByRole("button", { name: viText.schedule.publish.ok })).toBeDisabled();
  });

  it("công bố đủ điều kiện: nêu số người nhận email, gửi POST, báo đã công bố", async () => {
    mockSchedule(closedConference, draftVersionList, [readyDraftDetail]);
    apiMock.onPost(`${versionsPath}/version-3/publish`).reply(200, {
      versionId: "version-3",
      conferenceStatus: "Scheduled",
      changedSessionCount: 1,
      recipientCount: 41,
    });
    const user = userEvent.setup();
    await renderApp(schedulePath);

    await user.click(await screen.findByRole("button", { name: /Công bố/ }));
    const dialog = within(await screen.findByRole("dialog"));
    expect(dialog.getByText("Công bố Bản 3?")).toBeInTheDocument();
    expect(
      dialog.getByText("Công bố lại: 1 phiên đổi vị trí — email tới 41 người bị ảnh hưởng."),
    ).toBeInTheDocument();
    await user.click(dialog.getByRole("button", { name: viText.schedule.publish.ok }));

    expect(
      await screen.findByText("Đã công bố Bản 3. Email đang được gửi tới 41 người."),
    ).toBeInTheDocument();
    expect(apiMock.history.post.at(-1)?.url).toBe(`${versionsPath}/version-3/publish`);
  });

  it("bản công bố có vi phạm: cảnh báo, chấm đỏ ở sidebar; xếp lại gửi đúng phiên ghim đã chọn", async () => {
    mockSchedule(scheduledConference, publishedOnlyList, [stalePublishedDetail]);
    apiMock.onPost(`${versionsPath}/version-2/reschedule`).reply(202, {
      id: "version-4",
      number: 4,
      status: "Running",
    });
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(schedulePath);

    expect(
      await screen.findByText(
        "Lịch đã công bố có 1 vi phạm do dữ liệu thay đổi. Chương trình công khai chưa đổi.",
      ),
    ).toBeInTheDocument();
    expect(screen.getByLabelText(viText.shellA.scheduleIssues)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Công bố/ })).not.toBeInTheDocument();

    const rescheduleButtons = screen.getAllByRole("button", {
      name: viText.schedule.toolbar.reschedule,
    });
    await user.click(rescheduleButtons[0]);
    const dialog = within(await screen.findByRole("dialog"));
    expect(dialog.getByText("Phiên ghim · đã ghim 1 / 3")).toBeInTheDocument();
    await user.click(dialog.getByRole("checkbox", { name: "AI trong nông nghiệp" }));
    await user.click(dialog.getByRole("checkbox", { name: "Kinh tế tuần hoàn" }));
    await user.click(dialog.getByRole("button", { name: viText.schedule.reschedule.ok }));

    await waitFor(() =>
      expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
        lockedSessionIds: ["session-2"],
      }),
    );
    await waitFor(() => expect(memoryRouter.state.location.search).toBe("?version=version-4"));
  });

  it("các bản: bảng so sánh, mở bản đang công bố, xóa bản nháp", async () => {
    mockSchedule(closedConference, draftVersionList, [draftDetail, stalePublishedDetail]);
    apiMock.onDelete(`${versionsPath}/version-3`).reply(204);
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(schedulePath);

    await user.click(await screen.findByRole("button", { name: /Các bản/ }));
    const drawer = within(await screen.findByRole("dialog"));
    const draftRow = within(drawer.getByText("Bản 3").closest("tr") as HTMLElement);
    expect(draftRow.getByText("2/3")).toBeInTheDocument();
    expect(draftRow.getByText("1,8 s")).toBeInTheDocument();

    await user.click(draftRow.getByRole("button", { name: viText.common.delete }));
    const popconfirm = await screen.findByText("Xóa Bản 3?");
    const popover = popconfirm.closest(".ant-popover") as HTMLElement;
    await user.click(within(popover).getByRole("button", { name: viText.common.delete }));
    await waitFor(() =>
      expect(apiMock.history.delete.at(-1)?.url).toBe(`${versionsPath}/version-3`),
    );

    const publishedRow = within(drawer.getByText("Bản 2").closest("tr") as HTMLElement);
    await user.click(publishedRow.getByRole("button", { name: viText.schedule.versions.open }));
    await waitFor(() => expect(memoryRouter.state.location.search).toBe("?version=version-2"));
  });

  it("Tổng quan có thẻ Lịch: đã công bố bản nào, lúc nào; không vi phạm thì không có chấm đỏ", async () => {
    mockSchedule(scheduledConference, publishedOnlyList, [
      { ...stalePublishedDetail, violations: [] },
    ]);
    await renderApp(conferencePath);

    expect(
      await screen.findByText(
        "Đã công bố Bản 2 lúc 09:12 01/12/2027 · 3/3 phiên · 7 lượt xung đột.",
      ),
    ).toBeInTheDocument();
    expect(screen.queryByLabelText(viText.shellA.scheduleIssues)).not.toBeInTheDocument();
  });

  it("xóa phòng nêu số phiên của lịch đã công bố ở phòng đó", async () => {
    mockSchedule(scheduledConference, publishedOnlyList, [stalePublishedDetail]);
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/rooms`);

    const row = within((await screen.findByText("P101")).closest("tr") as HTMLElement);
    await user.click(row.getByRole("button", { name: viText.common.delete }));
    expect(
      await screen.findByText(
        "2 phiên của lịch đã công bố đang ở phòng này sẽ thành chưa có giờ — cần xếp lại.",
      ),
    ).toBeInTheDocument();
  });
});
