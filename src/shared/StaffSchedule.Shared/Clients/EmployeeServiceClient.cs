using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using StaffSchedule.Shared.Contracts;

namespace StaffSchedule.Shared.Clients;

/// <summary>
/// Talks to the Employee service. The caller's bearer token is forwarded so the
/// Employee service applies the same authorization rules it would for a direct call.
/// </summary>
public class EmployeeServiceClient(HttpClient http, IHttpContextAccessor contextAccessor)
{
    /// <summary>Staff who should appear as rows in the weekly grid, in display order.</summary>
    public Task<List<EmployeeDto>> GetRosterAsync(
        CancellationToken ct = default, string? bearerToken = null) =>
        GetAsync("/employees?rosterOnly=true", bearerToken, ct);

    /// <summary>Every active employee, including non-rostered admin accounts.</summary>
    public Task<List<EmployeeDto>> GetAllAsync(
        bool includeInactive = false, CancellationToken ct = default, string? bearerToken = null) =>
        GetAsync($"/employees?includeInactive={(includeInactive ? "true" : "false")}", bearerToken, ct);

    public async Task<EmployeeDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/employees/{id}", null);
        using var response = await http.SendAsync(request, ct);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<EmployeeDto>(ct);
    }

    private async Task<List<EmployeeDto>> GetAsync(string path, string? bearerToken, CancellationToken ct)
    {
        using var request = BuildRequest(HttpMethod.Get, path, bearerToken);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<EmployeeDto>>(ct) ?? [];
    }

    /// <summary>
    /// Uses the explicit token when one is supplied (background work with no HTTP context),
    /// otherwise forwards the caller's own Authorization header.
    /// </summary>
    private HttpRequestMessage BuildRequest(HttpMethod method, string path, string? bearerToken)
    {
        var request = new HttpRequestMessage(method, path);

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
            return request;
        }

        var incoming = contextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(incoming) &&
            AuthenticationHeaderValue.TryParse(incoming, out var header))
        {
            request.Headers.Authorization = header;
        }

        return request;
    }
}

public static class EmployeeServiceClientExtensions
{
    /// <summary>Registers the typed client against the URL in Services:EmployeeApi.</summary>
    public static IServiceCollection AddEmployeeServiceClient(
        this IServiceCollection services, string baseAddress)
    {
        services.AddHttpContextAccessor();
        services.AddHttpClient<EmployeeServiceClient>(client =>
        {
            client.BaseAddress = new Uri(baseAddress);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return services;
    }
}
