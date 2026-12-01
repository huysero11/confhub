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
    // nowUtc: để trả trạng thái hiệu lực (BR42).
    public static ConferenceDetailResponse FromConference(
        Conference conference,
        Dictionary<Guid, int> availabilityCounts,
        DateTime nowUtc)
    {
        var days = new List<ConferenceDayResponse>();
        foreach (var day in conference.Days.OrderBy(day => day.Date))
        {
            availabilityCounts.TryGetValue(day.Id, out var availabilityCount);
            days.Add(ConferenceDayResponse.FromConferenceDay(day, availabilityCount));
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
