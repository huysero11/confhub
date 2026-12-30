using ConfHub.Application.Tests.Conferences;
using ConfHub.Domain.Common;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Conferences.Events;
using ConfHub.Domain.ServiceItems;

namespace ConfHub.Application.Tests.ServiceItems;

public class BreakServiceTests
{
    private readonly Conference _conference = ConferenceTestData.Create();
    private readonly ServiceItem _lunch = ServiceItemTestData.Create(ServiceItemKind.Consumable);
    private readonly Guid _dayId;
    private readonly Guid _breakId;

    public BreakServiceTests()
    {
        _dayId = _conference.Days.First().Id;
        _breakId = _conference.AddBreak(_dayId, "Nghỉ trưa", TimeRange.Create(new TimeOnly(12, 0), new TimeOnly(13, 0))).Id;
    }

    // Chỉ phát sự kiện khi khung CHUYỂN thành gồm trong vé, không phát lại khi đang gồm sẵn.
    [Fact]
    public void EventIsRaisedOnlyWhenServiceBecomesIncluded()
    {
        _conference.SetBreakService(_dayId, _breakId, _lunch, isServiceOptional: true);
        Assert.Empty(_conference.DomainEvents);
        Assert.Equal([_breakId], _conference.GetSelectableBreakIds());
        Assert.Empty(_conference.GetIncludedBreakIds());

        _conference.SetBreakService(_dayId, _breakId, _lunch, isServiceOptional: false);
        var included = Assert.IsType<BreakServiceIncluded>(Assert.Single(_conference.DomainEvents));
        Assert.Equal(_breakId, included.BreakSlotId);
        Assert.Equal([_breakId], _conference.GetIncludedBreakIds());
        Assert.Empty(_conference.GetSelectableBreakIds());

        _conference.SetBreakService(_dayId, _breakId, _lunch, isServiceOptional: false);
        Assert.Single(_conference.DomainEvents);
    }

    [Fact]
    public void RemovingServiceClearsBreak()
    {
        _conference.SetBreakService(_dayId, _breakId, _lunch, isServiceOptional: true);
        Assert.True(_conference.UsesServiceItem(_lunch.Id));

        _conference.RemoveBreakService(_dayId, _breakId);

        Assert.False(_conference.HasBreakService());
        Assert.False(_conference.UsesServiceItem(_lunch.Id));
        Assert.Empty(_conference.GetSelectableBreakIds());
    }

    [Fact]
    public void RentalItemCannotBeServedInBreak()
    {
        var microphone = ServiceItemTestData.Create(ServiceItemKind.Rental);

        var exception = Assert.Throws<DomainException>(
            () => _conference.SetBreakService(_dayId, _breakId, microphone, isServiceOptional: false));

        Assert.Equal(ServiceErrorCodes.ServiceItemKindMismatch, exception.Code);
    }
}
