// RegisterResult.tsx — màn kết quả sau khi gửi đăng ký (mockup "Kết quả"): đã duyệt / chờ duyệt / danh sách
// chờ, kèm 2 nút về trang hội nghị và sang Đăng ký của tôi.
import { Button, Result } from "antd";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router";
import type { RegisterResponse } from "../types";

type RegisterResultProps = {
  conferenceId: string;
  result: RegisterResponse;
  email: string;
  ticketTypeName: string;
};

export function RegisterResult({
  conferenceId,
  result,
  email,
  ticketTypeName,
}: RegisterResultProps) {
  const { t } = useTranslation();
  const navigate = useNavigate();

  // Tiêu đề và câu giải thích theo trạng thái
  let status: "success" | "info" | "warning" = "info";
  let title = t("attend.result.pendingTitle");
  let subTitle = t("attend.result.pendingBody");
  if (result.status === "Approved") {
    status = "success";
    title = t("attend.result.approvedTitle");
    subTitle = t("attend.result.approvedBody", { email });
  } else if (result.status === "Waitlisted") {
    status = "warning";
    title = t("attend.result.waitlistTitle");
    subTitle = t("attend.result.waitlistBody", {
      ticket: ticketTypeName,
      position: result.waitlistPosition ?? 1,
    });
  }

  return (
    <Result
      status={status}
      title={title}
      subTitle={subTitle}
      extra={[
        <Button key="conference" onClick={() => void navigate(`/conferences/${conferenceId}`)}>
          {t("attend.result.backToConference")}
        </Button>,
        <Button
          key="mine"
          type="primary"
          onClick={() => void navigate(`/me/registrations/${conferenceId}`)}
        >
          {t("attend.result.viewMine")}
        </Button>,
      ]}
    />
  );
}
