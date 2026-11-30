using SeatingPlanner.Modules.Attendees;
using SeatingPlanner.Modules.Events;
using SeatingPlanner.Server.Authentication;
using SeatingPlanner.Shared.IntegrationEvents;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Cross-cutting: caller identity (ADR-0005) and the in-process integration-event dispatcher (ADR-0003).
builder.AddApiAuthentication();
builder.Services.AddIntegrationEvents();

// Modules
builder.AddEventsModule();
builder.AddAttendeesModule();

// Add services to the container.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var api = app.MapGroup("/api");
api.MapEventsEndpoints();
api.MapAttendeesEndpoints();

app.MapDefaultEndpoints();

app.UseFileServer();

// Client-side routes (e.g. /events/{id}/attendees) serve the SPA when the page is refreshed or deep-linked.
// Unknown /api/* paths are excluded so they still return 404 instead of index.html.
app.MapFallbackToFile("{*path:regex(^(?!api/).*$)}", "index.html");

app.Run();
