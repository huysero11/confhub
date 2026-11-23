using ConfHub.Domain.Common;

namespace ConfHub.Domain.Speakers;

public sealed class SpeakerAvailability : BaseEntity, IAggregateRoot
{
    private SpeakerAvailability()
    {
    }

    public Guid ConferenceDayId { get; private set; }
    public Guid SpeakerId { get; private set; }
    public TimeRange Time { get; private set; } = null!;

    public static SpeakerAvailability Create(Guid conferenceDayId, Guid speakerId, TimeRange time)
    {
        return new SpeakerAvailability
        {
            ConferenceDayId = conferenceDayId,
            SpeakerId = speakerId,
            Time = time
        };
    }

    public void ChangeTime(TimeRange time)
    {
        Time = time;
    }
}
