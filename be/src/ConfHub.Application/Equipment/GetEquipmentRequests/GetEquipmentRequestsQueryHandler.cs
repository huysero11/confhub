using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Equipment.Specifications;
using ConfHub.Application.PublicConferences;
using ConfHub.Application.ServiceItems.Specifications;
using ConfHub.Application.Sessions.Specifications;
using ConfHub.Domain.Accounts;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Equipment;
using ConfHub.Domain.ServiceItems;
using ConfHub.Domain.Sessions;
using MediatR;

namespace ConfHub.Application.Equipment.GetEquipmentRequests;

public sealed class GetEquipmentRequestsQueryHandler(
    IReadRepository<Conference> conferenceRepository,
    ICurrentUser currentUser,
    IReadRepository<Session> sessionRepository,
    IReadRepository<SessionEquipmentRequest> equipmentRequestRepository,
    IReadRepository<ServiceItem> serviceItemRepository,
    IReadRepository<User> userRepository) : IRequestHandler<GetEquipmentRequestsQuery, List<EquipmentRequestResponse>>
{
    public async Task<List<EquipmentRequestResponse>> Handle(GetEquipmentRequestsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        // ---------- PHIÊN, YÊU CẦU, MẶT HÀNG, DIỄN GIẢ: MỖI THỨ ĐỌC MỘT LẦN ----------
        var sessions = await sessionRepository.ListAsync(new SessionsByConferenceSpec(conference.Id), cancellationToken);
        var sessionsById = sessions.ToDictionary(session => session.Id);
        var equipmentRequests = await equipmentRequestRepository.ListAsync(
            new EquipmentRequestsBySessionsSpec(sessionsById.Keys.ToList()), cancellationToken);
        var serviceItems = await serviceItemRepository.ListAsync(
            new ServiceItemsByConferenceSpec(conference.Id), cancellationToken);
        var serviceItemsById = serviceItems.ToDictionary(serviceItem => serviceItem.Id);
        var profiles = await PublicSpeakerLoader.LoadAcceptedAsync(userRepository, sessions, cancellationToken);

        // Chờ duyệt lên đầu (enum Pending = 0); trong cùng trạng thái giữ thứ tự gửi.
        var responses = new List<EquipmentRequestResponse>();
        foreach (var equipmentRequest in equipmentRequests.OrderBy(equipmentRequest => equipmentRequest.Status))
        {
            var session = sessionsById[equipmentRequest.SessionId];
            var serviceItem = serviceItemsById[equipmentRequest.ServiceItemId];
            var speakerNames = new List<string>();
            foreach (var sessionSpeaker in PublicSpeakerLoader.AcceptedSessionSpeakers(session))
            {
                if (profiles.TryGetValue(sessionSpeaker.SpeakerId, out var profile))
                {
                    speakerNames.Add(profile.FullName);
                }
            }

            responses.Add(new EquipmentRequestResponse(
                equipmentRequest.Id,
                session.Id,
                session.TitleVi,
                session.TitleEn,
                speakerNames,
                serviceItem.Id,
                serviceItem.NameVi,
                serviceItem.NameEn,
                equipmentRequest.Quantity,
                equipmentRequest.Status.ToString()));
        }

        return responses;
    }
}
