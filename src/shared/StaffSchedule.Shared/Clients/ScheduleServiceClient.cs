using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using StaffSchedule.Shared.Contracts;

namespace StaffSchedule.Shared.Clients;

/// <summary>
/// Read-only access to the Schedule service. Used by Reporting, which owns no roster
/// data of its own and composes its answers from the other two services.
/// </summary>
public class ScheduleServiceClient(HttpClient http, IHttpContextAccessor contextAccessor)
{
    public async Task<List<ScheduleEntryDto>> GetEntriesAsync(
        DateOnly from, DateOnly to, Guid? employeeId = null, CancellationToken ct = default)
    {
        var path = $"/schedule/entries?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        if (employeeId is { } id) path += $"&employeeId={id}";

        using var request = BuildRequest(HttpMethod.Get, path);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<ScheduleEntryDto>>(ct) ?? [];
    }

    private HttpRequestMessage BuildRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);

        var incoming = contextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(incoming) &&
            AuthenticationHeaderValue.TryParse(incoming, out var header))
        {
            request.Headers.Authorization = header;
        }

        return request;
    }
}

public static class ScheduleServiceClientExtensions
{
    public static IServiceCollection AddScheduleServiceClient(
        this IServiceCollection services, string baseAddress)
    {
        services.AddHttpContextAccessor();
        services.AddHttpClient<ScheduleServiceClient>(client =>
        {
            client.BaseAddress = new Uri(baseAddress);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return services;
    }
}
