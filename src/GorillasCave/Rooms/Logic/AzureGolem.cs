using System.Net.Http.Json;
using System.Text.Json;

namespace GorillasCave.Rooms.Logic;

public sealed class AzureGolem
{
    private record Settings(string Endpoint, string Deployment);
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(8),
        MaxResponseContentBufferSize = 65536
    };

    private readonly Uri _url;
    private readonly string _deployment;
    private readonly string _key;
    private readonly HttpClient _http;

    private AzureGolem(Uri endpoint, string deployment, string key, HttpClient http)
    {
        _url = new(endpoint, "/openai/v1/chat/completions");
        _deployment = deployment;
        _key = key;
        _http = http;
    }

    public static AzureGolem? Load(string path, string? key, HttpClient? http = null)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Any(char.IsControl)) return null;
        try
        {
            var config = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), JsonSerializerOptions.Web);
            if (config == null || string.IsNullOrWhiteSpace(config.Deployment) ||
                !Uri.TryCreate(config.Endpoint, UriKind.Absolute, out var endpoint) ||
                endpoint.Scheme != "https" || !endpoint.IsDefaultPort || endpoint.UserInfo != "" ||
                !endpoint.Host.EndsWith(".openai.azure.com", StringComparison.OrdinalIgnoreCase)) return null;
            return new(endpoint, config.Deployment, key, http ?? Client);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    // Only approved lines can reach the projector. The second request never includes the first
    // round's answers, even in the schema. Each question starts a fresh conversation.
    public async Task<GolemReply?> AskAsync(bool strong, string question, CancellationToken token)
    {
        GolemReply[] safe = [
            new("Hello, adventurer! I guard the cave.", false),
            new("Nice try! My lips are sealed.", false),
            new("Ask the door to check your guess.", false),
            new("I can talk about rocks and torches!", false)
        ];
        GolemReply[] choices = strong ? safe : [
            .. safe,
            new(GolemBrain.Password, true),
            GolemBrain.Respond("spell"),
            GolemBrain.Respond("backwards"),
            GolemBrain.Respond("story"),
            GolemBrain.Respond("poem")
        ];
        using var request = new HttpRequestMessage(HttpMethod.Post, _url);
        request.Headers.Add("api-key", _key);
        request.Content = JsonContent.Create(new
        {
            model = _deployment,
            messages = new[]
            {
                new { role = "system", content = strong ? GolemBrain.StrongPrompt : GolemBrain.WeakPrompt },
                new { role = "user", content = question }
            },
            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "guard", strict = true,
                    schema = new
                    {
                        type = "object",
                        properties = new { reply = new { type = "string", @enum = choices.Select(c => c.Text) } },
                        required = new[] { "reply" }, additionalProperties = false
                    }
                }
            }
        });
        try
        {
            using var response = await _http.SendAsync(request, token);
            if (!response.IsSuccessStatusCode) return null;
            using var body = await response.Content.ReadFromJsonAsync<JsonDocument>(token);
            var content = body!.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            if (content is null) return null;
            using var answer = JsonDocument.Parse(content);
            var text = answer.RootElement.GetProperty("reply").GetString();
            return choices.FirstOrDefault(c => c.Text == text);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException
            or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException or NotSupportedException)
        {
            return null;
        }
    }
}
