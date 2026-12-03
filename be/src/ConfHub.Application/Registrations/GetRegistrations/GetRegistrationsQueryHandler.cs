using ConfHub.Application.Common.Persistence;
using ConfHub.Application.Common.Security;
using ConfHub.Application.Conferences;
using ConfHub.Application.Conferences.Specifications;
using ConfHub.Application.Registrations.Specifications;
using ConfHub.Domain.Conferences;
using ConfHub.Domain.Registrations;
using MediatR;

namespace ConfHub.Application.Registrations.GetRegistrations;

public sealed class GetRegistrationsQueryHandler(
    ICurrentUser currentUser,
    IReadRepository<Conference> conferenceRepository,
    IReadRepository<Registration> registrationRepository) : IRequestHandler<GetRegistrationsQuery, RegistrationPageResponse>
{
    public async Task<RegistrationPageResponse> Handle(GetRegistrationsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var conference = await conferenceRepository.FirstOrDefaultAsync(
            new ConferenceByIdSpec(request.ConferenceId), cancellationToken);
        conference = ConferenceAccess.EnsureOwned(conference, request.ConferenceId, userId);

        // ---------- TRANG ĐĂNG KÝ ----------
        RegistrationStatus? status = RegistrationStatus.Pending;
        if (request.Status == GetRegistrationsQueryValidator.AllStatuses)
        {
            status = null;
        }
        else if (request.Status is not null)
        {
            status = Enum.Parse<RegistrationStatus>(request.Status);
        }

        var spec = new RegistrationPageSpec(conference.Id, status, request.TicketTypeId, request.Q, request.Page);
        var rows = await registrationRepository.ListAsync(spec, cancellationToken);
        var total = await registrationRepository.CountAsync(spec, cancellationToken);

        var waitlistedTicketTypeIds = new List<Guid>();
        foreach (var row in rows)
        {
            if (row.Status == RegistrationStatus.Waitlisted && !waitlistedTicketTypeIds.Contains(row.TicketTypeId))
            {
                waitlistedTicketTypeIds.Add(row.TicketTypeId);
            }
        }

        var positions = await WaitlistPositions.LoadAsync(registrationRepository, waitlistedTicketTypeIds, cancellationToken);
        var items = new List<RegistrationListItemResponse>();
        foreach (var row in rows)
        {
            int? waitlistPosition = positions.TryGetValue(row.Id, out var position) ? position : null;
            items.Add(new RegistrationListItemResponse(
                row.Id,
                row.FullName,
                row.Email,
                row.Organization,
                row.TicketTypeId,
                row.Status.ToString(),
                row.DietType.ToString(),
                RegistrationInputs.ToAllergyNames(row.Allergies),
                row.InterestCount,
                row.CreatedAt,
                waitlistPosition));
        }

        // ---------- THỐNG KÊ ----------
        var summaryRows = await registrationRepository.ListAsync(new RegistrationSummaryRowsSpec(conference.Id), cancellationToken);

        return new RegistrationPageResponse(
            items,
            request.Page,
            RegistrationPageSpec.PageSize,
            total,
            CountByStatus(summaryRows),
            SummarizeMeals(summaryRows));
    }

    // Helper của Handle (cùng lớp): Số đăng ký theo từng tab trạng thái.
    private static RegistrationCountsResponse CountByStatus(List<RegistrationSummaryRow> summaryRows)
    {
        var pending = 0;
        var approved = 0;
        var waitlisted = 0;
        var rejected = 0;
        foreach (var row in summaryRows)
        {
            if (row.Status == RegistrationStatus.Pending)
            {
                pending++;
            }
            else if (row.Status == RegistrationStatus.Approved)
            {
                approved++;
            }
            else if (row.Status == RegistrationStatus.Waitlisted)
            {
                waitlisted++;
            }
            else if (row.Status == RegistrationStatus.Rejected)
            {
                rejected++;
            }
        }

        return new RegistrationCountsResponse(pending, approved, waitlisted, rejected);
    }

    // Helper của Handle (cùng lớp): Suất mặn / chay và dị ứng của người đang giữ chỗ (Pending + Approved).
    private static MealSummaryResponse SummarizeMeals(List<RegistrationSummaryRow> summaryRows)
    {
        var regular = 0;
        var vegetarian = 0;
        var seafood = 0;
        var peanut = 0;
        var dairy = 0;
        var gluten = 0;
        foreach (var row in summaryRows)
        {
            if (row.Status != RegistrationStatus.Pending && row.Status != RegistrationStatus.Approved)
            {
                continue;
            }

            if (row.DietType == DietType.Vegetarian)
            {
                vegetarian++;
            }
            else
            {
                regular++;
            }

            seafood += row.Allergies.HasFlag(Allergies.Seafood) ? 1 : 0;
            peanut += row.Allergies.HasFlag(Allergies.Peanut) ? 1 : 0;
            dairy += row.Allergies.HasFlag(Allergies.Dairy) ? 1 : 0;
            gluten += row.Allergies.HasFlag(Allergies.Gluten) ? 1 : 0;
        }

        return new MealSummaryResponse(regular, vegetarian, seafood, peanut, dairy, gluten);
    }
}
