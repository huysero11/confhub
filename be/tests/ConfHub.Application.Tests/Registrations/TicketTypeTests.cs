using ConfHub.Domain.Common;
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

    // ---------- GIỮ CHỖ (BR50) ----------

    // Giữ được tới đúng số vé, chỗ tiếp theo báo false và HeldCount không vượt số vé.
    [Fact]
    public void TryHoldSeatStopsAtQuota()
    {
        var ticketType = TicketType.Create(Guid.NewGuid(), "Vé thường", "Regular ticket", 0m, 2);

        Assert.True(ticketType.TryHoldSeat());
        Assert.True(ticketType.TryHoldSeat());
        Assert.False(ticketType.TryHoldSeat());

        Assert.Equal(2, ticketType.HeldCount);
        Assert.Equal(0, ticketType.Remaining);
    }

    // Nhả chỗ giảm HeldCount; không còn chỗ nào đang giữ mà nhả là lỗi lập trình.
    [Fact]
    public void ReleaseSeatFreesOneSeat()
    {
        var ticketType = TicketType.Create(Guid.NewGuid(), "Vé thường", "Regular ticket", 0m, 2);
        ticketType.TryHoldSeat();

        ticketType.ReleaseSeat();

        Assert.Equal(0, ticketType.HeldCount);
        Assert.Throws<InvalidOperationException>(ticketType.ReleaseSeat);
    }

    // BR44: không giảm số vé xuống dưới số chỗ đang giữ.
    [Fact]
    public void QuotaCannotDropBelowHeldSeats()
    {
        var ticketType = TicketType.Create(Guid.NewGuid(), "Vé thường", "Regular ticket", 0m, 3);
        ticketType.TryHoldSeat();
        ticketType.TryHoldSeat();

        var exception = Assert.Throws<DomainException>(() => ticketType.Update("Vé thường", "Regular ticket", 0m, 1));

        Assert.Equal(RegistrationErrorCodes.QuotaBelowHeld, exception.Code);
        ticketType.Update("Vé thường", "Regular ticket", 0m, 2);
        Assert.Equal(2, ticketType.Quota);
    }
}
