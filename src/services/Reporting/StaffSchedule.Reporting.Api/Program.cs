using StaffSchedule.Reporting.Api.Endpoints;
using StaffSchedule.Reporting.Api.Services;
using StaffSchedule.Shared.Clients;
using StaffSchedule.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

// Reporting owns no data of its own: it composes answers from the Employee and
// Schedule services, so there is no DbContext here by design.
builder.Services.AddStaffScheduleAuth(builder.Configuration);

builder.Services.AddEmployeeServiceClient(
    builder.Configuration["Services:EmployeeApi"] ?? "http://localhost:5101");
builder.Services.AddScheduleServiceClient(
    builder.Configuration["Services:ScheduleApi"] ?? "http://localhost:5102");

builder.Services.AddScoped<HoursReportService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Staff Schedule - Reporting Service", Version = "v1" });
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

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/swagger/v1/swagger.json", "Reporting Service v1"));
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "reporting" }))
   .AllowAnonymous()
   .WithTags("Health");

app.MapReportEndpoints();

app.Run();
