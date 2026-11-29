using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SeatingPlanner.Modules.Attendees.Features.GetAttendees;
using SeatingPlanner.Modules.Attendees.Persistence;
using SeatingPlanner.Shared.Persistence;

namespace SeatingPlanner.Modules.Attendees;

/// <summary>
/// Public contract of the Attendees module. Everything else in this assembly is internal.
/// </summary>
public static class AttendeesModule
{
    public static IHostApplicationBuilder AddAttendeesModule(this IHostApplicationBuilder builder)
    {
        builder.AddModuleDbContext<AttendeesDbContext>(AttendeesDbContext.Schema);
        builder.Services.AddScoped<IModuleDatabaseInitializer, AttendeesDatabaseInitializer>();

        return builder;
    }

    public static IEndpointRouteBuilder MapAttendeesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/attendees").WithTags("Attendees");

        group.MapGetAttendees();

        return endpoints;
    }
}
