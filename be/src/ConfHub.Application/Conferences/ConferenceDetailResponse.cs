using ConfHub.Domain.Conferences;

namespace ConfHub.Application.Conferences;

public sealed record ConferenceDetailResponse(
    Guid Id,
    string NameVi,
    string NameEn,
    string? DescriptionVi,
    string? DescriptionEn,
    string Venue,
    DateTime RegistrationCloseAt,
    bool RequireApproval,
    string Status,
    List<ConferenceDayResponse> Days)
{
    // availabilityCounts: số dòng giờ rảnh theo Id ngày (BR25: giao diện báo trước khi xóa ngày).
    // publishedSessionCounts: số phiên của bản lịch đang công bố theo Id ngày (BR78: cũng báo trước khi xóa ngày).
    // voucherCounts: số voucher theo Id khung nghỉ (BR94).
    // nowUtc: để trả trạng thái hiệu lực (BR42).
    public static ConferenceDetailResponse FromConference(
        Conference conference,
        Dictionary<Guid, int> availabilityCounts,
        Dictionary<Guid, int> publishedSessionCounts,
        Dictionary<Guid, int> voucherCounts,
        DateTime nowUtc)
    {
        var days = new List<ConferenceDayResponse>();
        foreach (var day in conference.Days.OrderBy(day => day.Date))
        {
            availabilityCounts.TryGetValue(day.Id, out var availabilityCount);
            publishedSessionCounts.TryGetValue(day.Id, out var publishedSessionCount);
            days.Add(ConferenceDayResponse.FromConferenceDay(day, availabilityCount, publishedSessionCount, voucherCounts));
        }

        return new ConferenceDetailResponse(
            conference.Id,
            conference.NameVi,
            conference.NameEn,
            conference.DescriptionVi,
            conference.DescriptionEn,
            conference.Venue,
            conference.RegistrationCloseAt,
            conference.RequireApproval,
            conference.GetStatus(nowUtc).ToString(),
            days);
    }
}
