// ConferenceRegisterPage.tsx — Form đăng ký tham dự (/conferences/:conferenceId/register, cần đăng nhập — UC12):
// 1. loại vé · 2. suất ăn · 3. phiên quan tâm → Gửi → màn kết quả (đã duyệt / chờ duyệt / danh sách chờ).
// Đã đăng ký rồi thì chuyển sang Chi tiết đăng ký; hội nghị không nhận đăng ký thì báo, không hiện form.
import { useState } from "react";
import { Alert, Breadcrumb, Button, Card, Flex, Form, Result, Typography, theme } from "antd";
import { useTranslation } from "react-i18next";
import { Link, Navigate, useNavigate, useParams } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { useAuthSession } from "@/features/auth/hooks/useAuthSession";
import { formatDeadline } from "@/features/browse/browseText";
import { PublicQueryFallback } from "@/features/browse/components/PublicQueryFallback";
import { usePublicConference, useProgram } from "@/features/browse/hooks/usePublicConference";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { getErrorMessage } from "@/i18n/errorMessage";
import { isApiError } from "@/lib/apiError";
import { InterestPicker } from "../components/InterestPicker";
import { MealFields } from "../components/MealFields";
import { RegisterResult } from "../components/RegisterResult";
import { TicketTypePicker } from "../components/TicketTypePicker";
import { useRegister } from "../hooks/useRegistrationMutations";
import type { RegisterRequest, RegisterResponse } from "../types";

// Kết quả gửi kèm loại vé đã chọn (câu "Vé sinh viên đã hết, bạn ở vị trí 3").
type SubmittedResult = {
  response: RegisterResponse;
  ticketTypeId: string;
};

export function ConferenceRegisterPage() {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const navigate = useNavigate();
  const conferenceId = useParams().conferenceId ?? "";
  const session = useAuthSession();
  const conferenceQuery = usePublicConference(conferenceId);
  const programQuery = useProgram(conferenceId);
  const register = useRegister(conferenceId);
  const [form] = Form.useForm<RegisterRequest>();
  const sessionIds = Form.useWatch("sessionIds", form);
  const [result, setResult] = useState<SubmittedResult | null>(null);
  const conference = conferenceQuery.data;
  const program = programQuery.data;

  if (!conference || !program) {
    return (
      <PublicQueryFallback
        error={conferenceQuery.error ?? programQuery.error}
        onRetry={() => {
          void conferenceQuery.refetch();
          void programQuery.refetch();
        }}
        notFoundTitle={t("browse.notFound")}
        backLabel={t("browse.backHome")}
        backPath="/"
      />
    );
  }

  const conferenceName = getConferenceName(conference, i18n.language);

  // ---------- KẾT QUẢ ----------

  if (result) {
    const selectedTicketType = conference.ticketTypes.find(
      (ticketType) => ticketType.id === result.ticketTypeId,
    );

    return (
      <RegisterResult
        conferenceId={conferenceId}
        result={result.response}
        email={session?.user.email ?? ""}
        ticketTypeName={
          selectedTicketType
            ? i18n.language === "en"
              ? selectedTicketType.nameEn
              : selectedTicketType.nameVi
            : ""
        }
      />
    );
  }

  // Đã đăng ký → sang Chi tiết đăng ký (mỗi người một đăng ký mỗi hội nghị — BR53)
  if (conference.myRegistration) {
    return <Navigate to={`/me/registrations/${conferenceId}`} replace />;
  }

  // Hội nghị không nhận đăng ký (chưa mở / đã đóng / đã diễn ra)
  if (conference.status !== "RegistrationOpen") {
    return (
      <Result
        status="info"
        title={t("attend.notOpenTitle")}
        subTitle={conferenceName}
        extra={
          <Button onClick={() => void navigate(`/conferences/${conferenceId}`)}>
            {t("attend.result.backToConference")}
          </Button>
        }
      />
    );
  }

  // ---------- GỬI ----------

  function submit(fields: RegisterRequest) {
    if (register.isPending) {
      return;
    }

    register.mutate(
      {
        ticketTypeId: fields.ticketTypeId,
        dietType: fields.dietType,
        allergies: fields.allergies,
        sessionIds: fields.sessionIds,
        // Hội nghị không có suất ăn thì form không có ô này
        optionalBreakIds: fields.optionalBreakIds ?? [],
      },
      { onSuccess: (response) => setResult({ response, ticketTypeId: fields.ticketTypeId }) },
    );
  }

  // Người khác vừa giữ chỗ cuối (BR52): báo riêng, số chỗ đã tải lại sau lỗi
  const isConcurrencyError =
    isApiError(register.error) && register.error.code === "ConcurrencyConflict";

  return (
    <>
      <Breadcrumb
        style={{ marginBottom: token.marginSM }}
        items={[
          { title: <Link to={`/conferences/${conferenceId}`}>{conferenceName}</Link> },
          { title: t("attend.registerTitle") },
        ]}
      />
      <PageHeader title={t("attend.registerTitle")} />
      <Typography.Paragraph type="secondary">
        {t("attend.deadline", { deadline: formatDeadline(conference.registrationCloseAt) })}
      </Typography.Paragraph>

      <Form
        form={form}
        aria-label={t("attend.registerTitle")}
        layout="vertical"
        initialValues={{
          ticketTypeId: conference.ticketTypes[0]?.id,
          dietType: "Regular",
          allergies: [],
          sessionIds: [],
          optionalBreakIds: [],
        }}
        onFinish={submit}
        disabled={register.isPending}
      >
        <Flex vertical gap="middle">
          {/* Lỗi gửi */}
          {register.error && (
            <Alert
              type="error"
              showIcon
              message={
                isConcurrencyError
                  ? t("attend.concurrencyError")
                  : getErrorMessage(t, register.error)
              }
            />
          )}

          {/* 1. Loại vé */}
          <Card title={t("attend.sections.ticket")}>
            <Form.Item
              name="ticketTypeId"
              rules={[{ required: true, message: t("attend.ticketRequired") }]}
              extra={
                conference.requireApproval ? t("attend.approvalManual") : t("attend.approvalAuto")
              }
            >
              <TicketTypePicker ticketTypes={conference.ticketTypes} />
            </Form.Item>
          </Card>

          {/* 2. Suất ăn */}
          <Card title={t("attend.sections.meal")}>
            <MealFields meals={conference.meals} />
          </Card>

          {/* 3. Phiên quan tâm */}
          <Card
            title={t("attend.sections.interests")}
            extra={
              <Typography.Text type="secondary">
                {t("attend.picked", { count: sessionIds?.length ?? 0 })}
              </Typography.Text>
            }
          >
            <Typography.Paragraph type="secondary">
              {t("attend.interestsHelp")}
            </Typography.Paragraph>
            <Form.Item name="sessionIds" noStyle>
              <InterestPicker program={program} />
            </Form.Item>
          </Card>

          {/* Nút */}
          <Flex justify="flex-end" gap="small">
            <Button onClick={() => void navigate(`/conferences/${conferenceId}`)}>
              {t("common.cancel")}
            </Button>
            <Button type="primary" htmlType="submit" loading={register.isPending}>
              {t("attend.submit")}
            </Button>
          </Flex>
        </Flex>
      </Form>
    </>
  );
}
