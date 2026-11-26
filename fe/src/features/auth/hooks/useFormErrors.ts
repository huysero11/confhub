// useFormErrors.ts — lấy lỗi backend trả về rồi hiện nó lên form, giống hệt lỗi của rule.
/* 
  Rule chỉ kiểm được những gì trình duyệt biết, ví dụ ô trống, quá dài, giờ sai bước. 
  Có những lỗi chỉ backend biết, như "phòng tên này đã có", "ngày này đã có". 
  Backend trả lỗi về, nhưng antd không tự hiện lỗi đó dưới ô. useFormErrors làm phần việc đó.
*/
import { useEffect, useRef } from "react";
import type { FormInstance } from "antd";
import { useTranslation } from "react-i18next";
import { getErrorMessage } from "@/i18n/errorMessage";
import { ApiError, isApiError } from "@/lib/apiError";

export type FormErrorOptions = {
  // Tên trường trong lỗi backend → tên ô trên form khi khác nhau (vd startDate, endDate → dates).
  fieldNames?: Record<string, string>;
  // Mã lỗi nghiệp vụ (409 / 422) → ô hiện lỗi đó (vd RoomNameTaken → name).
  codeFields?: Record<string, string>;
};

// Mặc định của các form tài khoản (G1). Form khác truyền hằng số riêng, khai ngoài component
// để không tạo object mới mỗi lần vẽ (effect bên dưới phụ thuộc options).
const accountFormOptions: FormErrorOptions = { codeFields: { EmailTaken: "email" } };

export function useFormErrors(
  form: FormInstance,
  failure: unknown,
  options: FormErrorOptions = accountFormOptions,
) {
  const { t, i18n } = useTranslation();
  const previousLanguage = useRef(i18n.language);

  useEffect(() => {
    let isCancelled = false;

    async function showErrors() {
      // ---------------- KIỂM TRA LẠI KHI ĐỔI NGÔN NGỮ ----------------

      // antd giữ nguyên chuỗi lỗi đang hiện → đổi ngôn ngữ thì kiểm tra lại bằng rule (đã dịch) mới.
      // Làm TRƯỚC khi gán lỗi backend, nếu không lần kiểm tra lại sẽ xóa mất lỗi backend.
      if (previousLanguage.current !== i18n.language) {
        previousLanguage.current = i18n.language;
        await form.validateFields({ dirty: true }).catch(() => undefined);
      }

      // ---------------- GÁN LỖI BACKEND VÀO TỪNG Ô ----------------

      if (isCancelled || !isApiError(failure)) {
        return;
      }

      // Gom theo tên ô: 2 trường backend có thể cùng một ô (startTime, endTime → hours).
      const errorsByField = new Map<string, string[]>();

      for (const [backendField, codes] of Object.entries(failure.fieldErrors)) {
        const fieldName = options.fieldNames?.[backendField] ?? backendField;
        const errors = errorsByField.get(fieldName) ?? [];

        for (const code of codes) {
          // Mã của validator backend (vd EmailValidator) nằm ở validation.*, mã nghiệp vụ ở errors.*.
          const fallbackMessage = getErrorMessage(t, new ApiError(failure.status, code));
          const message = t(`validation.${code}`, { defaultValue: fallbackMessage });

          if (!errors.includes(message)) {
            errors.push(message);
          }
        }

        errorsByField.set(fieldName, errors);
      }

      const codeField = options.codeFields?.[failure.code];
      if (codeField) {
        errorsByField.set(codeField, [getErrorMessage(t, failure)]);
      }

      const fields = [];
      for (const [name, errors] of errorsByField) {
        fields.push({ name, errors });
      }

      if (fields.length > 0) {
        form.setFields(fields);
      }
    }

    // Bỏ qua kết quả cũ khi effect chạy lại hoặc form bị tháo khỏi giao diện.
    void showErrors();

    return () => {
      isCancelled = true;
    };
  }, [failure, form, i18n.language, options, t]);

  // ---------- LỖI CHO ALERT ----------

  // Lỗi kiểm tra dữ liệu (400) và mã đã gán vào ô thì không hiện lại ở Alert.
  if (isApiError(failure)) {
    if (failure.code === "Validation" || options.codeFields?.[failure.code]) {
      return null;
    }
  }

  return failure ?? null;
}
