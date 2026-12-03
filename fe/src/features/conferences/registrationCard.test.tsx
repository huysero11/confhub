// registrationCard.test.tsx — test thẻ "Đăng ký tham dự" ở Tổng quan: điều kiện mở khi Nháp, hộp mở đăng ký
// (gửi hạn theo giờ nơi tổ chức, lỗi backend dưới ô), Đang nhận (số liệu, Đóng ngay), Đã đóng (Mở lại),
// ô hạn trong form thông tin bị khóa khi đã mở.
import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import {
  conferenceDetail,
  conferencePath,
  fullOrganizerSession,
  pendingRegistrationPage,
  sessionList,
  ticketTypes,
} from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";
import type { ConferenceDetail } from "./types";

const apiPath = "/manage/conferences/conf-1";

function mockOverview(conference: ConferenceDetail, hasTicketTypes = true) {
  apiMock.onPost("/auth/refresh").reply(200, fullOrganizerSession);
  apiMock.onGet(apiPath).reply(200, conference);
  apiMock.onGet(`${apiPath}/rooms`).reply(200, []);
  apiMock.onGet(`${apiPath}/sessions`).reply(200, sessionList);
  apiMock.onGet(`${apiPath}/ticket-types`).reply(200, hasTicketTypes ? ticketTypes : []);
  apiMock.onGet(`${apiPath}/registrations`).reply(200, pendingRegistrationPage);
}

function getCard() {
  const title = screen.getByText(viText.registrationCard.title);

  return within(title.closest(".ant-card") as HTMLElement);
}

describe("thẻ Đăng ký tham dự", () => {
  it("Nháp chưa có loại vé: điều kiện ✕ kèm link, nút Mở đăng ký tắt", async () => {
    mockOverview(conferenceDetail, false);
    await renderApp(conferencePath);

    expect(await screen.findByText(viText.registrationCard.noTicketTypes)).toBeInTheDocument();
    const card = getCard();
    expect(card.getByText("Có 2 phiên")).toBeInTheDocument();
    expect(card.getByRole("link", { name: viText.registrationCard.addTicketType })).toHaveAttribute(
      "href",
      `${conferencePath}/tickets`,
    );
    expect(card.getByRole("button", { name: viText.registrationCard.open })).toBeDisabled();
  });

  it("Nháp đủ điều kiện: hộp điền sẵn hạn, lỗi backend dưới ô, mở được thì gửi hạn giờ nơi tổ chức", async () => {
    mockOverview(conferenceDetail);
    apiMock
      .onPost(`${apiPath}/registration/open`)
      .replyOnce(422, { code: "RegistrationCloseAfterStart" });
    apiMock
      .onPost(`${apiPath}/registration/open`)
      .reply(200, { status: "RegistrationOpen", registrationCloseAt: "2027-12-01T16:59:00Z" });
    const user = userEvent.setup();
    await renderApp(conferencePath);

    expect(await screen.findByText("Có 3 loại vé · 320 chỗ")).toBeInTheDocument();
    await user.click(getCard().getByRole("button", { name: viText.registrationCard.open }));
    const dialog = within(await screen.findByRole("dialog"));
    expect(dialog.getByLabelText(viText.conference.fields.registrationCloseAt)).toHaveValue(
      "01/12/2027 23:59",
    );
    expect(dialog.getByText(viText.registrationCard.approvalManual)).toBeInTheDocument();

    await user.click(dialog.getByRole("button", { name: viText.registrationCard.open }));
    expect(await dialog.findByText(viText.errors.RegistrationCloseAfterStart)).toBeInTheDocument();

    await user.click(dialog.getByRole("button", { name: viText.registrationCard.open }));
    expect(await screen.findByText(viText.registrationCard.openDone)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
      registrationCloseAt: "2027-12-01T23:59:00+07:00",
    });
  });

  it("Đang nhận đăng ký: số chỗ, chờ duyệt, danh sách chờ; Đóng ngay hỏi xác nhận; ô hạn bị khóa", async () => {
    mockOverview({ ...conferenceDetail, status: "RegistrationOpen" });
    apiMock
      .onPost(`${apiPath}/registration/close`)
      .reply(200, { status: "RegistrationClosed", registrationCloseAt: "2027-11-05T03:00:00Z" });
    const user = userEvent.setup();
    await renderApp(conferencePath);

    expect(await screen.findByText("288 / 320")).toBeInTheDocument();
    const card = getCard();
    expect(card.getByText("đến hạn 23:59 01/12/2027")).toBeInTheDocument();
    expect(card.getByRole("link", { name: viText.registrationCard.review })).toBeInTheDocument();

    // Ô hạn trong form thông tin: khóa, có chú thích
    expect(screen.getByLabelText(viText.conference.fields.registrationCloseAt)).toBeDisabled();
    expect(
      screen.getByText(viText.conference.fields.registrationCloseAtLocked),
    ).toBeInTheDocument();

    await user.click(card.getByRole("button", { name: viText.registrationCard.close }));
    const confirm = await screen.findByText(viText.registrationCard.closeTitle);
    const popover = confirm.closest(".ant-popover") as HTMLElement;
    await user.click(within(popover).getByRole("button", { name: viText.registrationCard.close }));

    await waitFor(() =>
      expect(apiMock.history.post.some((request) => request.url?.endsWith("/close"))).toBe(true),
    );
    expect(await screen.findByText(viText.registrationCard.closeDone)).toBeInTheDocument();
  });

  it("Đã đóng: tóm tắt số đã duyệt, danh sách chờ và nút Mở lại mở hộp chọn hạn", async () => {
    mockOverview({ ...conferenceDetail, status: "RegistrationClosed" });
    const user = userEvent.setup();
    await renderApp(conferencePath);

    expect(await screen.findByText(/252 đã duyệt · 2 danh sách chờ\./)).toBeInTheDocument();
    await user.click(getCard().getByRole("button", { name: viText.registrationCard.reopen }));
    expect(
      await screen.findByRole("dialog", { name: viText.registrationCard.reopenTitle }),
    ).toBeInTheDocument();
  });
});
