// rooms.test.tsx — test màn Phòng: số liệu, thêm phòng trùng tên (409) báo dưới ô tên,
// thêm được thì bảng tải lại, xóa hỏi xác nhận.
import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import viText from "@/i18n/locales/vi.json";
import { apiMock } from "@/test/apiMock";
import { conferenceDetail, conferencePath, organizerSession } from "@/test/conferenceFixtures";
import { renderApp } from "@/test/renderApp";

const roomsApiPath = "/manage/conferences/conf-1/rooms";

describe("phòng", () => {
  it("số liệu; trùng tên báo dưới ô; thêm được thì bảng tải lại; xóa hỏi xác nhận", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet("/manage/conferences/conf-1").reply(200, conferenceDetail);
    apiMock.onGet(roomsApiPath).replyOnce(200, [
      { id: "room-1", name: "P101", capacity: 100 },
      { id: "room-2", name: "P102", capacity: 60 },
    ]);
    apiMock.onGet(roomsApiPath).reply(200, [
      { id: "room-1", name: "P101", capacity: 100 },
      { id: "room-3", name: "P103", capacity: 80 },
      { id: "room-2", name: "P102", capacity: 60 },
    ]);
    apiMock.onPost(roomsApiPath).replyOnce(409, { code: "RoomNameTaken" });
    apiMock.onPost(roomsApiPath).reply(201, { id: "room-3" });
    apiMock.onDelete(`${roomsApiPath}/room-2`).reply(204);
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/rooms`);

    // Số liệu: 2 phòng, 160 chỗ, phòng lớn nhất P101
    expect(await screen.findByText("160")).toBeInTheDocument();
    expect(screen.getByText("phòng lớn nhất (P101)")).toBeInTheDocument();

    // Trùng tên → lỗi dưới ô tên, hộp vẫn mở
    await user.click(screen.getByRole("button", { name: /Thêm phòng/ }));
    const dialog = within(await screen.findByRole("dialog"));
    fireEvent.change(dialog.getByLabelText(viText.rooms.fields.name), {
      target: { value: " p102 " },
    });
    await user.type(dialog.getByLabelText(viText.rooms.fields.capacity), "80");
    await user.click(dialog.getByRole("button", { name: viText.common.save }));
    expect(await dialog.findByText(viText.errors.RoomNameTaken)).toBeInTheDocument();
    expect(JSON.parse(apiMock.history.post.at(-1)?.data as string)).toEqual({
      name: "p102",
      capacity: 80,
    });

    // Đổi tên rồi lưu → bảng tải lại có P103
    fireEvent.change(dialog.getByLabelText(viText.rooms.fields.name), {
      target: { value: "P103" },
    });
    await user.click(dialog.getByRole("button", { name: viText.common.save }));
    expect(await screen.findByText("P103")).toBeInTheDocument();
    expect(screen.getByText("240")).toBeInTheDocument();

    // Xóa P102: hỏi xác nhận rồi mới gọi API
    const row = screen.getByText("P102").closest("tr") as HTMLElement;
    await user.click(within(row).getByRole("button", { name: viText.common.delete }));
    const popconfirm = await screen.findByText('Xóa phòng "P102"?');
    expect(apiMock.history.delete).toHaveLength(0);
    const popover = popconfirm.closest(".ant-popover") as HTMLElement;
    await user.click(within(popover).getByRole("button", { name: viText.common.delete }));
    await waitFor(() => expect(apiMock.history.delete).toHaveLength(1));
  }, 30_000);

  it("sức chứa ngoài 1 – 10 000 → lỗi dưới ô, không gọi API", async () => {
    apiMock.onPost("/auth/refresh").reply(200, organizerSession);
    apiMock.onGet("/manage/conferences/conf-1").reply(200, conferenceDetail);
    apiMock.onGet(roomsApiPath).reply(200, []);
    const user = userEvent.setup();
    await renderApp(`${conferencePath}/rooms`);

    expect(await screen.findByText(viText.rooms.empty)).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: /Thêm phòng/ }));
    const dialog = within(await screen.findByRole("dialog"));
    fireEvent.change(dialog.getByLabelText(viText.rooms.fields.name), {
      target: { value: "P101" },
    });
    await user.type(dialog.getByLabelText(viText.rooms.fields.capacity), "0");
    await user.click(dialog.getByRole("button", { name: viText.common.save }));

    expect(await dialog.findByText(viText.validation.CapacityRange)).toBeInTheDocument();
    expect(apiMock.history.post.filter((request) => request.url === roomsApiPath)).toHaveLength(0);
  }, 30_000);
});
