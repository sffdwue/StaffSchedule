using Microsoft.EntityFrameworkCore;
using StaffSchedule.Schedule.Api.Data;
using StaffSchedule.Schedule.Api.Endpoints;
using StaffSchedule.Schedule.Api.Services;
using StaffSchedule.Shared.Clients;
using StaffSchedule.Shared.Domain;
using StaffSchedule.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ScheduleDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ScheduleDb")));

builder.Services.AddStaffScheduleAuth(builder.Configuration);
builder.Services.AddSingleton<JwtTokenFactory>();

builder.Services.AddEmployeeServiceClient(
    builder.Configuration["Services:EmployeeApi"] ?? "http://localhost:5101");

builder.Services.AddScoped<WeeklyScheduleBuilder>();
builder.Services.AddScoped<SampleWeekSeeder>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Staff Schedule - Schedule Service", Version = "v1" });
});

builder.Services.AddProblemDetails();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ScheduleDbContext>();
    await db.Database.MigrateAsync();

    // Best effort: fills the current week from the sample roster if the table is empty.
    await scope.ServiceProvider.GetRequiredService<SampleWeekSeeder>().SeedAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/swagger/v1/swagger.json", "Schedule Service v1"));
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "schedule" }))
   .AllowAnonymous()
   .WithTags("Health");

// Manual trigger for the sample data, in case the Employee service was down at startup.
app.MapPost("/schedule/seed-sample-week", async (SampleWeekSeeder seeder, CancellationToken ct) =>
{
    await seeder.SeedAsync(ct);
    return Results.Ok(new { seeded = true });
})
.RequireAuthorization(Policies.AdminOnly)
.WithTags("Schedule")
.WithSummary("Seeds the current week from the sample roster if no shifts exist yet.");

app.MapScheduleEndpoints();

app.Run();
