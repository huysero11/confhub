// CreateConferencePage.tsx — trang Tạo hội nghị (/manage/conferences/new): đường dẫn quay về
// danh sách + tiêu đề + form tạo.
import { Breadcrumb } from "antd";
import { useTranslation } from "react-i18next";
import { Link } from "react-router";
import { PageHeader } from "@/components/PageHeader";
import { CreateConferenceForm } from "../components/CreateConferenceForm";

export function CreateConferencePage() {
  const { t } = useTranslation();

  return (
    <>
      <Breadcrumb
        items={[
          { title: <Link to="/manage/conferences">{t("conferences.list.title")}</Link> },
          { title: t("conferences.create.title") },
        ]}
      />
      <PageHeader title={t("conferences.create.title")} />
      <CreateConferenceForm />
    </>
  );
}
