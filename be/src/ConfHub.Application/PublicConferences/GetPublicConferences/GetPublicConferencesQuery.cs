using MediatR;

namespace ConfHub.Application.PublicConferences.GetPublicConferences;

public sealed record GetPublicConferencesQuery(string? Q, string? Filter, int Page) : IRequest<PublicConferencePageResponse>;
