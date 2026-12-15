using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;

namespace AdAgent.App.Services;

// The only class that talks to the backend. Every screen uses it through @inject ApiClient Api.
public class ApiClient
{
    private readonly HttpClient _http;
    private readonly NavigationManager _nav;

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ApiClient(HttpClient http, NavigationManager nav)
    {
        _http = http;
        _nav = nav;
    }

    public string BaseUrl => _http.BaseAddress!.ToString().TrimEnd('/');

    public Task<T?> GetAsync<T>(string url) =>
        SendAsync<T>(new HttpRequestMessage(HttpMethod.Get, url));

    public Task<T?> PostAsync<T>(string url, object body) =>
        SendAsync<T>(JsonRequest(HttpMethod.Post, url, body));

    public async Task PostAsync(string url, object body) =>
        await SendAsync<object>(JsonRequest(HttpMethod.Post, url, body), readBody: false);

    public async Task PutAsync(string url, object body) =>
        await SendAsync<object>(JsonRequest(HttpMethod.Put, url, body), readBody: false);

    public async Task DeleteAsync(string url) =>
        await SendAsync<object>(new HttpRequestMessage(HttpMethod.Delete, url), readBody: false);

    public Task<T?> UploadAsync<T>(string url, MultipartFormDataContent form, HttpMethod method) =>
        SendAsync<T>(new HttpRequestMessage(method, url) { Content = form });

    // "/uploads/ads/x.png" -> "https://localhost:7070/uploads/ads/x.png"
    public string ImageUrl(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return string.Empty;
        if (filePath.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return filePath;
        return $"{BaseUrl}/{filePath.TrimStart('/')}";
    }

    private static HttpRequestMessage JsonRequest(HttpMethod method, string url, object body) =>
        new(method, url) { Content = JsonContent.Create(body, body.GetType(), options: JsonOptions) };

    private async Task<T?> SendAsync<T>(HttpRequestMessage request, bool readBody = true)
    {
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(
                $"Cannot reach the server. Make sure the AdAgent backend is running at {BaseUrl}.", 0);
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                if (!readBody || response.StatusCode == HttpStatusCode.NoContent) return default;
                var text = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(text)) return default;
                return JsonSerializer.Deserialize<T>(text, JsonOptions);
            }

            var message = await ReadErrorAsync(response);

            // Session expired / not logged in -> go to login (but not for a failed login attempt).
            var path = request.RequestUri?.OriginalString ?? string.Empty;
            if (response.StatusCode == HttpStatusCode.Unauthorized &&
                !path.StartsWith("api/account/login", StringComparison.OrdinalIgnoreCase))
            {
                _nav.NavigateTo("/login");
            }

            throw new ApiException(message, (int)response.StatusCode);
        }
    }

    // Turns the backend's error JSON ({message}, {errors:[...]}, or a validation problem) into one line.
    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync();
            if (!string.IsNullOrWhiteSpace(text))
            {
                using var doc = JsonDocument.Parse(text);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                        return msg.GetString()!;

                    if (root.TryGetProperty("errors", out var errors))
                    {
                        var parts = new List<string>();
                        if (errors.ValueKind == JsonValueKind.Array)
                        {
                            parts.AddRange(errors.EnumerateArray().Select(e => e.ToString()));
                        }
                        else if (errors.ValueKind == JsonValueKind.Object)
                        {
                            foreach (var field in errors.EnumerateObject())
                                if (field.Value.ValueKind == JsonValueKind.Array)
                                    parts.AddRange(field.Value.EnumerateArray().Select(e => e.ToString()));
                        }
                        if (parts.Count > 0) return string.Join(" ", parts);
                    }

                    if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                        return title.GetString()!;
                }
            }
        }
        catch (JsonException)
        {
            // not JSON - fall through to the generic message
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Please log in.",
            HttpStatusCode.Forbidden => "You don't have permission to do that.",
            HttpStatusCode.NotFound => "Not found.",
            _ => $"Something went wrong (error {(int)response.StatusCode})."
        };
    }
}
