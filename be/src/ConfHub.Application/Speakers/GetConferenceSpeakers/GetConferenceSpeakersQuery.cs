using MediatR;

namespace ConfHub.Application.Speakers.GetConferenceSpeakers;

public sealed record GetConferenceSpeakersQuery(Guid ConferenceId) : IRequest<List<ConferenceSpeakerResponse>>;
