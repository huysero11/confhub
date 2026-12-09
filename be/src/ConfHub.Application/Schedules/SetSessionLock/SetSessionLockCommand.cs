using MediatR;

namespace ConfHub.Application.Schedules.SetSessionLock;

public sealed record SetSessionLockCommand(Guid ConferenceId, Guid VersionId, Guid SessionId, bool IsLocked) : IRequest;
