using ConfHub.Domain.Registrations;

namespace ConfHub.Application.Tests.Registrations;

public class TicketTypeTests
{
    // Tạo loại vé cắt khoảng trắng, chưa giữ chỗ nào nên còn đủ số vé.
    [Fact]
    public void CreateTrimsNamesAndStartsWithNoHeldSeats()
    {
        var conferenceId = Guid.NewGuid();
        var ticketType = TicketType.Create(conferenceId, "  Vé thường ", " Regular ticket ", 300_000m, 250);

        Assert.Equal(conferenceId, ticketType.ConferenceId);
        Assert.Equal("Vé thường", ticketType.NameVi);
        Assert.Equal("Regular ticket", ticketType.NameEn);
        Assert.Equal(300_000m, ticketType.Price);
        Assert.Equal(250, ticketType.Quota);
        Assert.Equal(0, ticketType.HeldCount);
        Assert.Equal(250, ticketType.Remaining);
    }

    // Sửa đổi được tên, giá, số vé khi chưa ai giữ chỗ.
    // Trường hợp số vé nhỏ hơn số chỗ đang giữ (QuotaBelowHeld) kiểm ở T4.4, khi có TryHoldSeat để tăng HeldCount.
    [Fact]
    public void UpdateChangesEveryField()
    {
        var ticketType = TicketType.Create(Guid.NewGuid(), "Vé thường", "Regular ticket", 300_000m, 250);

        ticketType.Update(" Vé sinh viên ", " Student ticket ", 100_000m, 50);

        Assert.Equal("Vé sinh viên", ticketType.NameVi);
        Assert.Equal("Student ticket", ticketType.NameEn);
        Assert.Equal(100_000m, ticketType.Price);
        Assert.Equal(50, ticketType.Quota);
        Assert.Equal(50, ticketType.Remaining);
    }
}
