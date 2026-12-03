// sessions.test.tsx — test màn Phiên: thanh track, lọc / tìm, câu cảnh báo, hộp track, ngăn kéo
// thêm / sửa / xóa phiên, mời / mời lại / gỡ diễn giả (axios giả thay backend).
import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import {
  conferenceDetail,
  conferencePath,
  organizerSession,
  sessionDetail,
  sessionList,
  tracks,
} from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";

const apiPath = "/manage/conferences/conf-1";

function mockSessionsPage() {
  apiMock.onPost("/auth/refresh").reply(200, organizerSession);
  apiMock.onGet(apiPath).reply(200, conferenceDetail);
  apiMock.onGet(`${apiPath}/tracks`).reply(200, tracks);
  apiMock.onGet(`${apiPath}/sessions`).reply(200, sessionList);
  apiMock.onGet(`${apiPath}/rooms`).reply(200, [{ id: "room-1", name: "P101", capacity: 100 }]);
  apiMock.onGet(`${apiPath}/sessions/session-1`).reply(200, sessionDetail);
}

function fillField(container: HTMLElement, label: string, text: string) {
  fireEvent.change(within(container).getByLabelText(label), { target: { value: text } });
}

describe("màn Phiên", () => {
  it("thanh track, câu cảnh báo có số, lọc theo track và tìm theo tiêu đề", async () => {
    mockSessionsPage();
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/sessions`);

    expect(await screen.findByText("Track (2/5):")).toBeInTheDocument();
    expect(screen.getByText("Quy mô 150 lớn hơn phòng lớn nhất (100 chỗ)")).toBeInTheDocument();
    expect(screen.getByText("Không ngày nào có khoảng liền đủ 240 phút")).toBeInTheDocument();
    expect(screen.getByText(viText.sessions.warnings.NoAcceptedSpeaker)).toBeInTheDocument();
    expect(screen.getByText(viText.sessions.estimated)).toBeInTheDocument();
    expect(screen.getByText("Trần Long ✓")).toBeInTheDocument();
    // Cột Quan tâm (G4)
    const aiRow = screen.getByText("AI trong nông nghiệp").closest("tr") as HTMLElement;
    expect(within(aiRow).getByText("142")).toBeInTheDocument();

    // Lọc theo track Kinh tế → chỉ còn phiên của track đó
    const filter = screen.getByRole("radiogroup");
    await user.click(within(filter).getByText("Kinh tế"));
    expect(screen.queryByText("AI trong nông nghiệp")).toBeNull();
    expect(screen.getByText("Kinh tế tuần hoàn")).toBeInTheDocument();

    // Tất cả + tìm "ai" (không phân biệt hoa thường)
    await user.click(within(filter).getByText(viText.sessions.all));
    await user.type(screen.getByLabelText(viText.sessions.search), "ai");
    expect(screen.getByText("AI trong nông nghiệp")).toBeInTheDocument();
    expect(screen.queryByText("Kinh tế tuần hoàn")).toBeNull();
  });

  it("thêm track trùng tên báo dưới ô; xóa track đang dùng báo TrackInUse", async () => {
    mockSessionsPage();
    apiMock.onPost(`${apiPath}/tracks`).replyOnce(409, { code: "TrackNameTaken" });
    apiMock.onPost(`${apiPath}/tracks`).reply(201, { id: "track-3" });
    apiMock.onDelete(`${apiPath}/tracks/track-1`).reply(409, { code: "TrackInUse" });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/sessions`);

    // Thêm: lần 1 trùng tên, lần 2 được
    await user.click(await screen.findByRole("button", { name: /Track$/ }));
    let dialog = await screen.findByRole("dialog");
    fillField(dialog, viText.conference.fields.nameVi, "kinh tế");
    fillField(dialog, viText.conference.fields.nameEn, "Economy 2");
    await user.click(within(dialog).getByRole("button", { name: viText.common.save }));
    expect(await within(dialog).findByText(viText.errors.TrackNameTaken)).toBeInTheDocument();
    fillField(dialog, viText.conference.fields.nameVi, "Khởi nghiệp");
    await user.click(within(dialog).getByRole("button", { name: viText.common.save }));
    expect(await screen.findByText(viText.tracks.saved)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
      nameVi: "Khởi nghiệp",
      nameEn: "Economy 2",
    });

    // Xóa track đang có phiên → backend chặn, báo trong hộp
    await user.click(screen.getByRole("button", { name: "Sửa track Công nghệ" }));
    dialog = await screen.findByRole("dialog");
    await user.click(within(dialog).getByRole("button", { name: viText.tracks.delete }));
    const confirm = await screen.findByText('Xóa track "Công nghệ"?');
    const popover = confirm.closest(".ant-popover") as HTMLElement;
    await user.click(within(popover).getByRole("button", { name: viText.common.delete }));
    expect(await within(dialog).findByText(viText.errors.TrackInUse)).toBeInTheDocument();
  });

  it("đủ 5 track thì nút thêm track tắt", async () => {
    mockSessionsPage();
    const fiveTracks = [];
    for (let index = 1; index <= 5; index++) {
      fiveTracks.push({ id: `track-${index}`, nameVi: `Track ${index}`, nameEn: `Track ${index}` });
    }
    apiMock.onGet(`${apiPath}/tracks`).reply(200, fiveTracks);
    await renderApp(`${conferencePath}/sessions`);

    expect(await screen.findByText("Track (5/5):")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /Track$/ })).toBeDisabled();
  });

  it("thêm phiên: gửi đúng body, ngăn kéo chuyển sang sửa phiên vừa tạo để mời diễn giả", async () => {
    mockSessionsPage();
    apiMock.onPost(`${apiPath}/sessions`).reply(201, { id: "session-9" });
    apiMock.onGet(`${apiPath}/sessions/session-9`).reply(200, {
      ...sessionDetail,
      id: "session-9",
      titleVi: "Điện mặt trời áp mái",
      titleEn: "Rooftop solar",
      trackId: null,
      speakers: [],
    });
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/sessions`);

    await user.click(await screen.findByRole("button", { name: /Thêm phiên/ }));
    const drawer = await screen.findByRole("dialog");
    expect(within(drawer).getByText(viText.sessions.addTitle)).toBeInTheDocument();

    // Để trống → lỗi bắt buộc, không gọi API
    await user.click(within(drawer).getByRole("button", { name: viText.common.save }));
    expect(
      await within(drawer).findAllByText(viText.validation.NotEmptyValidator),
    ).not.toHaveLength(0);

    fillField(drawer, viText.sessions.fields.titleVi, " Điện mặt trời áp mái ");
    fillField(drawer, viText.sessions.fields.titleEn, "Rooftop solar");
    const duration = within(drawer).getByLabelText(viText.sessions.fields.duration);
    await user.clear(duration);
    await user.type(duration, "50");
    await user.click(within(drawer).getByRole("button", { name: viText.common.save }));
    expect(await within(drawer).findByText(viText.validation.DurationStep)).toBeInTheDocument();

    await user.clear(duration);
    await user.type(duration, "90");
    await user.click(within(drawer).getByRole("button", { name: viText.common.save }));

    expect(await within(drawer).findByText(viText.sessions.editTitle)).toBeInTheDocument();
    expect(await within(drawer).findByText("Diễn giả (0/5)")).toBeInTheDocument();
    const createRequest = apiMock.history.post.find(
      (request) => request.url === `${apiPath}/sessions`,
    );
    expect(JSON.parse(createRequest?.data as string)).toEqual({
      titleVi: "Điện mặt trời áp mái",
      titleEn: "Rooftop solar",
      abstractVi: null,
      abstractEn: null,
      trackId: null,
      durationMinutes: 90,
      expectedSize: null,
    });
  });

  it("diễn giả trong phiên: mời email chưa có tài khoản báo dưới ô; mời lại; gỡ người đã nhận lời hỏi rõ", async () => {
    mockSessionsPage();
    apiMock
      .onPost(`${apiPath}/sessions/session-1/speakers`)
      .replyOnce(422, { code: "SpeakerAccountNotFound" });
    apiMock.onPost(`${apiPath}/sessions/session-1/speakers`).reply(201, { id: "x" });
    apiMock.onPost(`${apiPath}/sessions/session-1/speakers/speaker-3/reinvite`).reply(204);
    apiMock.onDelete(`${apiPath}/sessions/session-1/speakers/speaker-1`).reply(204);
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/sessions`);

    await user.click(await screen.findByText("AI trong nông nghiệp"));
    const drawer = await screen.findByRole("dialog");
    expect(await within(drawer).findByText("Diễn giả (2/5)")).toBeInTheDocument();
    expect(within(drawer).getByText("long@vidu.com · ĐH Nông nghiệp")).toBeInTheDocument();

    // Mời: email chưa có tài khoản → lỗi dưới ô; email đúng → gửi
    fillField(drawer, viText.speakers.emailLabel, "nobody@vidu.com");
    await user.click(within(drawer).getByRole("button", { name: viText.speakers.invite }));
    expect(
      await within(drawer).findByText(viText.errors.SpeakerAccountNotFound),
    ).toBeInTheDocument();
    fillField(drawer, viText.speakers.emailLabel, " an@vidu.com ");
    await user.click(within(drawer).getByRole("button", { name: viText.speakers.invite }));
    expect(await screen.findByText(viText.speakers.invited)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
      email: "an@vidu.com",
    });

    // Người đã từ chối có "Mời lại"
    await user.click(within(drawer).getByRole("button", { name: viText.speakers.reinvite }));
    await waitFor(() =>
      expect(apiMock.history.post.some((request) => request.url?.endsWith("/reinvite"))).toBe(true),
    );

    // Gỡ người đã nhận lời: câu hỏi nói rõ đã nhận lời
    const removeButtons = within(drawer).getAllByRole("button", { name: viText.speakers.remove });
    await user.click(removeButtons[0]);
    const confirm = await screen.findByText("Trần Long đã nhận lời. Gỡ khỏi phiên?");
    const popover = confirm.closest(".ant-popover") as HTMLElement;
    await user.click(within(popover).getByRole("button", { name: viText.speakers.remove }));
    await waitFor(() => expect(apiMock.history.delete).toHaveLength(1));
  });

  it("xóa phiên hỏi kèm số lời mời và số người quan tâm (G4) rồi đóng ngăn kéo", async () => {
    mockSessionsPage();
    apiMock.onDelete(`${apiPath}/sessions/session-1`).reply(204);
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/sessions`);

    await user.click(await screen.findByText("AI trong nông nghiệp"));
    const drawer = await screen.findByRole("dialog");
    await user.click(await within(drawer).findByRole("button", { name: viText.sessions.delete }));
    const confirm = await screen.findByText("Xóa phiên kèm 2 lời mời?");
    const popover = confirm.closest(".ant-popover") as HTMLElement;
    expect(
      within(popover).getByText(
        "142 người tham dự đã đánh dấu quan tâm phiên này — các dấu quan tâm sẽ bị xóa theo.",
      ),
    ).toBeInTheDocument();
    await user.click(within(popover).getByRole("button", { name: viText.common.delete }));

    expect(await screen.findByText(viText.sessions.deleted)).toBeInTheDocument();
    await waitFor(() => expect(screen.queryByText(viText.sessions.editTitle)).toBeNull());
  });

  it("thiếu Speaker.Manage: không có mục Diễn giả, ngăn kéo không có phần mời; mở thẳng trang → 403", async () => {
    mockSessionsPage();
    apiMock.onPost("/auth/refresh").reply(200, {
      ...organizerSession,
      user: { ...organizerSession.user, permissions: ["Conference.Manage", "Session.Manage"] },
    });
    const user = userEvent.setup();
    const { memoryRouter } = await renderApp(`${conferencePath}/sessions`);

    await user.click(await screen.findByText("AI trong nông nghiệp"));
    const drawer = await screen.findByRole("dialog");
    expect(
      await within(drawer).findByLabelText(viText.sessions.fields.titleVi),
    ).toBeInTheDocument();
    expect(within(drawer).queryByText("Diễn giả (2/5)")).toBeNull();

    await memoryRouter.navigate(`${conferencePath}/speakers`);
    expect(await screen.findByText(viText.forbidden.title)).toBeInTheDocument();
  });
});
