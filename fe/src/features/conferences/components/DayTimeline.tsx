// DayTimeline.tsx — thanh thời gian của một ngày: cả thanh là giờ của ngày, khúc tô màu là khung nghỉ.
// Vị trí tính theo phần trăm độ dài ngày; mốc giờ mỗi 2 tiếng. Chỉ để nhìn (danh sách khung nghỉ
// bên dưới đã có đủ chữ) nên ẩn khỏi trình đọc màn hình.
import { Typography, theme } from "antd";
import type { ConferenceDay } from "../types";
import { toMinutes } from "../venueTime";

type DayTimelineProps = {
  day: ConferenceDay;
};

export function DayTimeline({ day }: DayTimelineProps) {
  const { token } = theme.useToken();
  const dayStart = toMinutes(day.startTime);
  const dayLength = toMinutes(day.endTime) - dayStart;

  // Phút trong ngày → phần trăm tính từ đầu thanh
  function toPercent(minutes: number) {
    return ((minutes - dayStart) / dayLength) * 100;
  }

  return (
    <div aria-hidden style={{ marginBlock: token.marginMD }}>
      {/* Thanh giờ của ngày và các khúc nghỉ */}
      <div
        style={{
          position: "relative",
          height: token.controlHeightSM,
          background: token.colorPrimaryBg,
          borderRadius: token.borderRadiusSM,
          overflow: "hidden",
        }}
      >
        {day.breaks.map((breakSlot) => (
          <div
            key={breakSlot.id}
            title={breakSlot.name}
            style={{
              position: "absolute",
              top: 0,
              bottom: 0,
              left: `${toPercent(toMinutes(breakSlot.startTime))}%`,
              width: `${toPercent(toMinutes(breakSlot.endTime)) - toPercent(toMinutes(breakSlot.startTime))}%`,
              background: token.colorWarningBg,
              borderInline: `${token.lineWidth}px ${token.lineType} ${token.colorWarningBorder}`,
            }}
          />
        ))}
      </div>

      {/* Mốc giờ bên dưới thanh */}
      <div style={{ position: "relative", height: token.controlHeightSM }}>
        {getTicks(day.startTime, day.endTime).map((tick, index, ticks) => (
          <Typography.Text
            key={tick}
            type="secondary"
            style={{
              position: "absolute",
              top: token.paddingXXS,
              left: `${toPercent(toMinutes(tick))}%`,
              transform: getTickTransform(index, ticks.length),
              fontSize: token.fontSizeSM,
              whiteSpace: "nowrap",
            }}
          >
            {tick}
          </Typography.Text>
        ))}
      </div>
    </div>
  );
}

// ---------- MỐC GIỜ ----------

// Helper của DayTimeline (cùng file): giờ bắt đầu, các giờ chẵn cách nhau 2 tiếng, giờ kết thúc.
// Bỏ mốc giữa nằm quá gần giờ kết thúc (< 60 phút) để chữ không đè nhau.
function getTicks(startTime: string, endTime: string) {
  const start = toMinutes(startTime);
  const end = toMinutes(endTime);
  const ticks = [startTime];

  let minutes = Math.ceil((start + 1) / 120) * 120;
  while (minutes < end - 60) {
    ticks.push(formatMinutes(minutes));
    minutes += 120;
  }

  ticks.push(endTime);
  return ticks;
}

// Helper của DayTimeline (cùng file): mốc đầu canh trái, mốc cuối canh phải, mốc giữa canh giữa.
function getTickTransform(index: number, tickCount: number) {
  if (index === 0) {
    return "none";
  }

  if (index === tickCount - 1) {
    return "translateX(-100%)";
  }

  return "translateX(-50%)";
}

// Helper của getTicks (cùng file): 600 → "10:00".
function formatMinutes(minutes: number) {
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;

  return `${String(hours).padStart(2, "0")}:${String(rest).padStart(2, "0")}`;
}
