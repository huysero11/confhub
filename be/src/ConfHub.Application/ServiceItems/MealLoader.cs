using ConfHub.Application.Common.Persistence;
using ConfHub.Application.ServiceItems.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.ServiceItems;

namespace ConfHub.Application.ServiceItems;

public static class MealLoader
{
    // Các suất của hội nghị theo ngày rồi theo giờ. Cần conference đã nạp ngày + khung nghỉ.
    public static async Task<List<MealResponse>> LoadAsync(
        IReadRepository<ServiceItem> serviceItemRepository,
        Conference conference,
        CancellationToken cancellationToken)
    {
        var meals = new List<MealResponse>();
        if (!conference.HasBreakService())
        {
            return meals;
        }

        var serviceItems = await serviceItemRepository.ListAsync(
            new ServiceItemsByConferenceSpec(conference.Id), cancellationToken);
        foreach (var day in conference.Days.OrderBy(day => day.Date))
        {
            foreach (var breakSlot in day.Breaks.OrderBy(breakSlot => breakSlot.Time.Start))
            {
                var serviceItem = serviceItems.Find(serviceItem => serviceItem.Id == breakSlot.ServiceItemId);
                if (serviceItem is null)
                {
                    continue;
                }

                meals.Add(new MealResponse(
                    breakSlot.Id,
                    day.Date,
                    breakSlot.Name,
                    breakSlot.Time.Start,
                    breakSlot.Time.End,
                    serviceItem.NameVi,
                    serviceItem.NameEn,
                    breakSlot.IsServiceOptional));
            }
        }

        return meals;
    }
}
