using ConfHub.Application.Accounts;
using ConfHub.Application.Common.Behaviors;
using ConfHub.Application.PublicConferences;
using ConfHub.Application.Registrations;
using ConfHub.Application.Schedules;
using ConfHub.Application.Speakers;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ConfHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(assembly);
            config.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<EmailTokenIssuer>();
        services.AddScoped<SessionIssuer>();
        services.AddScoped<SpeakerAvailabilityService>();
        services.AddScoped<WaitlistPromoter>();
        services.AddScoped<SchedulingInputLoader>();
        services.AddScoped<ScheduleRunStarter>();
        services.AddScoped<ScheduleVersionDetailBuilder>();
        services.AddScoped<ScheduleEmailContextLoader>();
        services.AddScoped<PublicProgramLoader>();

        return services;
    }
}
