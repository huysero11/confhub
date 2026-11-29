// speakers.test.tsx — test màn Diễn giả: bảng gộp dòng theo người, tóm tắt giờ rảnh, mời lại;
// hộp sửa thay giờ rảnh (AvailabilityEditor): kiểm chồng khoảng, chặn mọi ngày không tham gia,
// gửi đủ mọi ngày.
import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import {
  conferenceDetail,
  conferencePath,
  conferenceSpeakers,
  organizerSession,
  undeclaredAvailability,
} from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";

const apiPath = "/manage/conferences/conf-1";

function mockSpeakersPage() {
  apiMock.onPost("/auth/refresh").reply(200, organizerSession);
  apiMock.onGet(apiPath).reply(200, conferenceDetail);
  apiMock.onGet(`${apiPath}/speakers`).reply(200, conferenceSpeakers);
  apiMock.onGet(`${apiPath}/speakers/speaker-3/availability`).reply(200, undeclaredAvailability);
}

describe("màn Diễn giả", () => {
  it("gộp dòng theo người, tóm tắt giờ rảnh đã khai / chưa khai, mời lại người đã từ chối", async () => {
    mockSpeakersPage();
    apiMock.onPost(`${apiPath}/sessions/session-2/speakers/speaker-3/reinvite`).reply(204);
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/speakers`);

    // Trần Long có 2 phiên nhưng tên, giờ rảnh chỉ hiện 1 lần (ô gộp dọc)
    expect(await screen.findAllByText("Trần Long")).toHaveLength(1);
    expect(screen.getByText("AI trong nông nghiệp")).toBeInTheDocument();
    expect(screen.getByText("Blockchain cho tín chỉ carbon")).toBeInTheDocument();
    expect(screen.getByText(viText.availability.declared)).toBeInTheDocument();
    expect(screen.getByText("09:00–11:00")).toBeInTheDocument();
    expect(screen.getByText(viText.availability.modes.Unavailable)).toBeInTheDocument();
    expect(screen.getByText(/Khoảng rảnh dài nhất ngắn hơn/)).toBeInTheDocument();

    // Phạm Bình chưa khai → coi là rảnh mọi lúc; đã từ chối → Mời lại
    expect(screen.getByText(viText.availability.notDeclared)).toBeInTheDocument();
    expect(screen.getByText(viText.availability.alwaysFree)).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: viText.speakers.reinvite }));
    expect(await screen.findByText(viText.speakers.reinvited)).toBeInTheDocument();
  }, 30_000);

  it("sửa thay giờ rảnh: chặn khoảng chồng và mọi ngày không tham gia; gửi đủ mọi ngày", async () => {
    mockSpeakersPage();
    apiMock.onPut(`${apiPath}/speakers/speaker-3/availability`).reply(200, {
      ...undeclaredAvailability,
      declared: true,
    });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/speakers`);

    // Mở hộp của Phạm Bình (nút Giờ rảnh thứ 2)
    const availabilityButtons = await screen.findAllByRole("button", {
      name: viText.speakers.availabilityButton,
    });
    await user.click(availabilityButtons[1]);
    const dialog = await screen.findByRole("dialog");
    expect(
      await within(dialog).findByText(viText.availability.notDeclaredHint),
    ).toBeInTheDocument();
    expect(
      within(dialog).getByText("Khung nghỉ để tham khảo: 11:30–13:00 Nghỉ trưa"),
    ).toBeInTheDocument();

    // Mọi ngày "Không tham gia" → báo lỗi, không gửi
    const unavailableOptions = within(dialog).getAllByText(viText.availability.modes.Unavailable);
    await user.click(unavailableOptions[0]);
    await user.click(unavailableOptions[1]);
    await user.click(within(dialog).getByRole("button", { name: viText.common.save }));
    expect(await within(dialog).findByText(viText.errors.NoAvailability)).toBeInTheDocument();
    expect(apiMock.history.put).toHaveLength(0);

    // Ngày 1 "Một số khung giờ": sẵn 1 khoảng = giờ của ngày; thêm khoảng thứ 2 trùng → báo chồng
    await user.click(within(dialog).getAllByText(viText.availability.modes.Ranges)[0]);
    await user.click(within(dialog).getByRole("button", { name: /Thêm khoảng/ }));
    await user.click(within(dialog).getByRole("button", { name: viText.common.save }));
    expect(
      await within(dialog).findAllByText("Khoảng 08:00–17:00 chồng với khoảng 08:00–17:00"),
    ).not.toHaveLength(0);
    expect(apiMock.history.put).toHaveLength(0);

    // Bỏ khoảng thứ 2 → lưu được, gửi đủ 2 ngày
    const removeButtons = within(dialog).getAllByRole("button", {
      name: viText.availability.removeRange,
    });
    await user.click(removeButtons[1]);
    await user.click(within(dialog).getByRole("button", { name: viText.common.save }));

    expect(await screen.findByText(viText.availability.saved)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.put[0].data as string)).toEqual({
      days: [
        { dayId: "day-1", mode: "Ranges", ranges: [{ startTime: "08:00", endTime: "17:00" }] },
        { dayId: "day-2", mode: "Unavailable", ranges: [] },
      ],
    });
    await waitFor(() => expect(screen.queryByText(viText.speakers.editOnBehalf)).toBeNull());
  }, 30_000);
});
