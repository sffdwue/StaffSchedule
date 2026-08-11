using StaffSchedule.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

// Single entry point for the Angular app: one origin, one CORS policy, one URL to configure.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// The gateway validates tokens too, so a bad token is rejected at the edge. Each
// downstream service still enforces its own authorization rules.
builder.Services.AddStaffScheduleAuth(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

app.UseCors();

// Serves the built Angular app from wwwroot. Because the UI and the API share this
// origin, the browser makes same-origin calls to /api and CORS never comes into play —
// which is what makes phones on the local network work without extra configuration.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "gateway" }));

app.MapReverseProxy();

// Deep links like /schedule and /reports are Angular routes, not files on disk, so
// anything that is not an API call or a real file falls back to the SPA shell.
app.MapFallbackToFile("index.html");

app.Run();
