// MyRegistrationPage.tsx — Chi tiết đăng ký của tôi (cần đăng nhập — UC12, UC13, UC18), hai tab theo route:
// - /me/registrations/:conferenceId — trạng thái, loại vé, thời gian; sửa suất ăn khi còn nhận đăng ký (canEdit —
//   BR54), sửa phiên quan tâm khi còn nhận đăng ký hoặc đã công bố lịch (canEditInterests — BR55, BR76).
// - /me/registrations/:conferenceId/agenda — Lịch của tôi (MyAgendaTab).
import { useState } from "react";
import {
  Alert,
  App,
  Breadcrumb,
  Button,
  Card,
  Descriptions,
  Flex,
  Form,
  Tabs,
  Typography,
  theme,
} from "antd";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useParams } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { PublicQueryFallback } from "@/features/browse/components/PublicQueryFallback";
import { useProgram } from "@/features/browse/hooks/usePublicConference";
import type { Program } from "@/features/browse/types";
import { getConferenceName } from "@/features/conferences/conferenceName";
import { formatDateRange } from "@/features/conferences/dateText";
import { fromVenueIso } from "@/features/conferences/venueTime";
import { RegistrationStatusTag } from "@/features/registrations/components/RegistrationStatusTag";
import { formatPrice } from "@/features/ticketTypes/priceText";
import { getErrorMessage } from "@/i18n/errorMessage";
import { InterestPicker } from "../components/InterestPicker";
import { MealFields } from "../components/MealFields";
import { MyAgendaTab } from "../components/MyAgendaTab";
import { useMyRegistration } from "../hooks/useMyRegistrations";
import { useUpdateInterests, useUpdateMealChoices } from "../hooks/useRegistrationMutations";
import type { MealChoices, MyRegistration } from "../types";

type MyRegistrationTab = "registration" | "agenda";

type MyRegistrationPageProps = {
  activeTab?: MyRegistrationTab;
};

export function MyRegistrationPage({ activeTab = "registration" }: MyRegistrationPageProps) {
  const { t, i18n } = useTranslation();
  const { token } = theme.useToken();
  const navigate = useNavigate();
  const conferenceId = useParams().conferenceId ?? "";
  const registrationQuery = useMyRegistration(conferenceId);
  const programQuery = useProgram(conferenceId);
  const registration = registrationQuery.data;
  const program = programQuery.data;

  if (!registration) {
    return (
      <PublicQueryFallback
        error={registrationQuery.error}
        onRetry={() => void registrationQuery.refetch()}
        notFoundTitle={t("attend.notRegistered")}
        backLabel={t("attend.myTitle")}
        backPath="/me/registrations"
      />
    );
  }

  const name = getConferenceName(registration, i18n.language);
  const isRejected = registration.status === "Rejected" || registration.status === "Cancelled";
  const ticketName =
    i18n.language === "en" ? registration.ticketType.nameEn : registration.ticketType.nameVi;
  const basePath = `/me/registrations/${conferenceId}`;

  // Nội dung tab "Đăng ký"
  const registrationContent = (
    <Flex vertical gap="middle">
      {/* Bị từ chối / đã khóa chế độ ăn (còn sửa được phiên quan tâm hay không) */}
      {isRejected && <Alert type="error" showIcon message={t("attend.rejectedNote")} />}
      {!isRejected && !registration.canEdit && registration.canEditInterests && (
        <Alert type="info" showIcon message={t("attend.interestsOnlyNote")} />
      )}
      {!isRejected && !registration.canEdit && !registration.canEditInterests && (
        <Alert type="warning" showIcon message={t("attend.lockedNote")} />
      )}

      {/* Loại vé, thời gian, đăng ký lúc */}
      <Card>
        <Descriptions
          column={{ xs: 1, md: 3 }}
          items={[
            {
              key: "ticket",
              label: t("attend.fields.ticket"),
              children: `${ticketName} · ${formatPrice(t, i18n.language, registration.ticketType.price)}`,
            },
            {
              key: "dates",
              label: t("attend.fields.dates"),
              children: formatDateRange(
                registration.firstDate,
                registration.lastDate,
                i18n.language,
              ),
            },
            {
              key: "registeredAt",
              label: t("attend.fields.registeredAt"),
              children: fromVenueIso(registration.registeredAt).format("HH:mm DD/MM/YYYY"),
            },
          ]}
        />
      </Card>

      {/* Suất ăn, phiên quan tâm (vẽ lại theo dữ liệu mới sau mỗi lần lưu) */}
      {!isRejected && (
        <MealCard
          key={`${registration.dietType}-${registration.allergies.join(",")}-${registration.selectedBreakIds.join(",")}`}
          registration={registration}
        />
      )}
      {!isRejected && program && (
        <InterestsCard
          key={registration.interestSessionIds.join(",")}
          registration={registration}
          program={program}
        />
      )}
    </Flex>
  );

  return (
    <>
      <Breadcrumb
        style={{ marginBottom: token.marginSM }}
        items={[
          { title: <Link to="/me/registrations">{t("attend.myTitle")}</Link> },
          { title: name },
        ]}
      />
      <PageHeader
        title={name}
        tags={
          <RegistrationStatusTag
            status={registration.status}
            waitlistPosition={registration.waitlistPosition}
          />
        }
        extra={<Link to={`/conferences/${conferenceId}`}>{t("attend.conferencePage")}</Link>}
      />

      {/* Đăng ký / Lịch của tôi (mỗi tab một route; bị từ chối thì không có lịch) */}
      <Tabs
        activeKey={activeTab}
        onChange={(key) => void navigate(key === "agenda" ? `${basePath}/agenda` : basePath)}
        items={[
          {
            key: "registration",
            label: t("attend.tabRegistration"),
            children: activeTab === "registration" ? registrationContent : null,
          },
          ...(isRejected
            ? []
            : [
                {
                  key: "agenda",
                  label: t("attend.tabAgenda"),
                  children:
                    activeTab === "agenda" ? <MyAgendaTab registration={registration} /> : null,
                },
              ]),
        ]}
      />
    </>
  );
}

// ---------- SUẤT ĂN ----------

type RegistrationCardProps = {
  registration: MyRegistration;
};

// Helper của MyRegistrationPage (cùng file): thẻ sửa chế độ ăn và suất tự chọn, nút Lưu chỉ bật khi đã đổi.
function MealCard({ registration }: RegistrationCardProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [form] = Form.useForm<MealChoices>();
  const [isChanged, setIsChanged] = useState(false);
  const updateMealChoices = useUpdateMealChoices(registration.conferenceId);

  function submit(fields: MealChoices) {
    updateMealChoices.mutate(
      {
        dietType: fields.dietType,
        allergies: fields.allergies,
        optionalBreakIds: fields.optionalBreakIds,
      },
      {
        onSuccess: () => void message.success(t("attend.saved")),
        onError: (failure) => void message.error(getErrorMessage(t, failure)),
      },
    );
  }

  return (
    <Card title={t("attend.mealTitle")}>
      <Form
        form={form}
        aria-label={t("attend.mealTitle")}
        layout="vertical"
        initialValues={{
          dietType: registration.dietType,
          allergies: registration.allergies,
          optionalBreakIds: registration.selectedBreakIds,
        }}
        onValuesChange={() => setIsChanged(true)}
        onFinish={submit}
        disabled={!registration.canEdit || updateMealChoices.isPending}
      >
        <MealFields meals={registration.meals} disabled={!registration.canEdit} />
        {registration.canEdit && (
          <Button
            type="primary"
            htmlType="submit"
            disabled={!isChanged}
            loading={updateMealChoices.isPending}
          >
            {t("common.save")}
          </Button>
        )}
      </Form>
    </Card>
  );
}

// ---------- PHIÊN QUAN TÂM ----------

type InterestsCardProps = RegistrationCardProps & {
  program: Program;
};

// Helper của MyRegistrationPage (cùng file): thẻ sửa phiên quan tâm (gửi cả bộ khi Lưu).
function InterestsCard({ registration, program }: InterestsCardProps) {
  const { t } = useTranslation();
  const { message } = App.useApp();
  const [sessionIds, setSessionIds] = useState(registration.interestSessionIds);
  const [isChanged, setIsChanged] = useState(false);
  const updateInterests = useUpdateInterests(registration.conferenceId);

  function save() {
    updateInterests.mutate(sessionIds, {
      onSuccess: () => void message.success(t("attend.saved")),
      onError: (failure) => void message.error(getErrorMessage(t, failure)),
    });
  }

  return (
    <Card
      title={t("attend.interestsTitle")}
      extra={
        <Typography.Text type="secondary">
          {t("attend.picked", { count: sessionIds.length })}
        </Typography.Text>
      }
    >
      <Flex vertical gap="middle" align="flex-start">
        <InterestPicker
          program={program}
          value={sessionIds}
          disabled={!registration.canEditInterests || updateInterests.isPending}
          onChange={(nextIds) => {
            setSessionIds(nextIds);
            setIsChanged(true);
          }}
        />
        {registration.canEditInterests && (
          <Button
            type="primary"
            disabled={!isChanged}
            loading={updateInterests.isPending}
            onClick={save}
          >
            {t("common.save")}
          </Button>
        )}
      </Flex>
    </Card>
  );
}
