using ConfHub.Application.Speaking.RespondInvitation;

namespace ConfHub.Application.Tests.Speaking;

public class RespondInvitationCommandValidatorTests
{
    private readonly RespondInvitationCommandValidator _validator = new();

    // Chỉ nhận Accepted hoặc Declined.
    [Theory]
    [InlineData("Accepted", true)]
    [InlineData("Declined", true)]
    [InlineData("Pending", false)]
    [InlineData("accepted", false)]
    [InlineData("1", false)]
    public void OnlyAcceptedOrDeclinedPass(string response, bool isValid)
    {
        var command = new RespondInvitationCommand(Guid.NewGuid(), response);

        Assert.Equal(isValid, _validator.Validate(command).IsValid);
    }
}
