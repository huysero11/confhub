using MediatR;

namespace ConfHub.Application.PublicConferences.GetProgram;

public sealed record GetProgramQuery(Guid ConferenceId) : IRequest<ProgramResponse>;
