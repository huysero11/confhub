using ConfHub.Application.Sessions.InviteSpeaker;

namespace ConfHub.Application.Tests.Sessions;

public class InviteSpeakerCommandValidatorTests
{
    private readonly InviteSpeakerCommandValidator _validator = new();

    // Email phải có và đúng định dạng.
    [Theory]
    [InlineData("long@vidu.com", true)]
    [InlineData("", false)]
    [InlineData("khong-phai-email", false)]
    public void EmailIsValidated(string email, bool isValid)
    {
        var command = new InviteSpeakerCommand(Guid.NewGuid(), Guid.NewGuid(), email);

        Assert.Equal(isValid, _validator.Validate(command).IsValid);
    }
}
