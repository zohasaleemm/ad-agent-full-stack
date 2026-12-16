using System.Net;
using System.Text;
using System.Text.Json;
using AdAgent.Data;
using AdAgent.Models;
using AdAgent.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// AI content generation with Google Gemini. Writes a headline, caption, description, hashtags and a
// WhatsApp message for one campaign; nothing is saved here - the user edits and saves it in the app.
[Route("api/ai")]
public class AiController : AppControllerBase
{
    private const string GeminiUrl = "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent";

    // One HttpClient for the whole app (creating one per request wastes sockets).
    // Each call sets its own time limit below.
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    private readonly IConfiguration _config;
    private readonly ILogger<AiController> _logger;

    public AiController(ApplicationDbContext db, IConfiguration config, ILogger<AiController> logger) : base(db)
    {
        _config = config;
        _logger = logger;
    }

    // GET api/ai/status -> { enabled } so the app can show or hide the AI button.
    [HttpGet("status")]
    public IActionResult Status() => Ok(new { enabled = ApiKey != null });

    // POST api/ai/generate  { campaignId, platformId?, tone?, language?, instructions? }
    [HttpPost("generate")]
    public async Task<IActionResult> Generate(AiGenerateRequest model, CancellationToken ct)
    {
        var key = ApiKey;
        if (key == null)
            return StatusCode(503, new { message = "AI is not set up yet: add Gemini:ApiKey to the backend's appsettings.json." });

        // Owner check: users can only generate for their own campaigns.
        var campaign = await AccessibleCampaigns().AsNoTracking()
            .Include(c => c.Category)
            .Include(c => c.Location)
            .FirstOrDefaultAsync(c => c.Id == model.CampaignId, ct);
        if (campaign == null) return NotFound(new { message = "Campaign not found." });

        string? platform = null;
        if (model.PlatformId.HasValue)
        {
            platform = await _db.Platforms.Where(p => p.Id == model.PlatformId.Value)
                .Select(p => p.Name).FirstOrDefaultAsync(ct);
            if (platform == null) return BadRequest(new { message = "Platform does not exist." });
        }

        var prompt = BuildPrompt(campaign, platform, model);

        foreach (var modelName in ModelNames)
        {
            var result = await CallGeminiAsync(modelName, key, prompt, ct);
            if (result.Content != null)
            {
                result.Content.Model = modelName;
                return Ok(result.Content);
            }
            if (result.Fatal != null)
                return StatusCode(502, new { message = result.Fatal });
            // otherwise busy / slow / bad answer -> try the next model
        }

        return StatusCode(503, new { message = "The AI service is busy right now. Please try again in a minute." });
    }

    private string? ApiKey
    {
        get
        {
            var key = _config["Gemini:ApiKey"];
            return string.IsNullOrWhiteSpace(key) || key.StartsWith("PUT-YOUR", StringComparison.OrdinalIgnoreCase)
                ? null
                : key.Trim();
        }
    }

    // Main model first, then the fallbacks (Gemini:Model and Gemini:FallbackModels in appsettings).
    private IEnumerable<string> ModelNames
    {
        get
        {
            var main = _config["Gemini:Model"] ?? "gemini-3.8-flash";
            var fallbacks = (_config["Gemini:FallbackModels"] ?? "gemini-3.5-flash-lite")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return new[] { main }.Concat(fallbacks).Distinct();
        }
    }

    private int TimeoutSeconds => int.TryParse(_config["Gemini:TimeoutSeconds"], out var s) && s > 0 ? s : 30;

    private static string BuildPrompt(Campaign c, string? platform, AiGenerateRequest m)
    {
        var language = string.IsNullOrWhiteSpace(m.Language) ? "English" : m.Language.Trim();
        var tone = string.IsNullOrWhiteSpace(m.Tone) ? "Friendly" : m.Tone.Trim();
        var where = c.Location != null
            ? $"{c.Location.Name}{(string.IsNullOrWhiteSpace(c.Location.City) ? "" : ", " + c.Location.City)}"
            : "Pakistan";

        var sb = new StringBuilder();
        sb.AppendLine("You are a marketing copywriter for small businesses in Pakistan.");
        sb.AppendLine("Write ad content for this campaign:");
        sb.AppendLine($"- Campaign: {c.Name}");
        sb.AppendLine($"- Product: {c.ProductName}");
        sb.AppendLine($"- Category: {c.Category?.Name ?? "General"}");
        sb.AppendLine($"- Price: PKR {c.Price:N0}");
        sb.AppendLine($"- Target audience: {(string.IsNullOrWhiteSpace(c.TargetAudience) ? "general public" : c.TargetAudience)}");
        sb.AppendLine($"- Goal: {(string.IsNullOrWhiteSpace(c.Goal) ? "increase sales" : c.Goal)}");
        sb.AppendLine($"- Location: {where}");
        sb.AppendLine($"- Runs: {c.StartDate:dd MMM yyyy} to {c.EndDate:dd MMM yyyy}");
        sb.AppendLine($"- Platform: {platform ?? "any social media"}");
        sb.AppendLine($"- Tone: {tone}");
        sb.AppendLine($"- Language: {language} (if Roman Urdu, write Urdu in English letters)");
        if (!string.IsNullOrWhiteSpace(m.Instructions))
            sb.AppendLine($"- Extra instructions: {m.Instructions.Trim()}");
        sb.AppendLine();
        sb.AppendLine("Return ONLY a JSON object with these string fields:");
        sb.AppendLine("\"headline\": catchy, at most 80 characters;");
        sb.AppendLine("\"caption\": 1-2 sentences suited to the platform, at most 300 characters;");
        sb.AppendLine("\"description\": a short paragraph about the offer, at most 600 characters;");
        sb.AppendLine("\"hashtags\": 4 to 8 hashtags separated by spaces, each starting with #;");
        sb.AppendLine("\"whatsAppMessage\": a ready-to-send WhatsApp message with a call to action, at most 500 characters.");
        sb.AppendLine("Do not invent phone numbers, websites, discounts or prices that are not given above.");
        return sb.ToString();
    }

    private record GeminiResult(AiGeneratedContent? Content, string? Fatal);

    private async Task<GeminiResult> CallGeminiAsync(string modelName, string key, string prompt, CancellationToken ct)
    {
        var body = new
        {
            contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
            generationConfig = new { responseMimeType = "application/json", temperature = 0.9 }
        };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

        using var request = new HttpRequestMessage(HttpMethod.Post, string.Format(GeminiUrl, modelName))
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-goog-api-key", key);

        try
        {
            using var response = await Http.SendAsync(request, timeout.Token);
            var text = await response.Content.ReadAsStringAsync(timeout.Token);

            if (response.StatusCode is HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500 ||
                response.StatusCode == HttpStatusCode.NotFound) // model not available -> next one
            {
                _logger.LogWarning("Gemini model {Model} unavailable ({Status}).", modelName, (int)response.StatusCode);
                return new GeminiResult(null, null);
            }
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                _logger.LogWarning("Gemini refused the request ({Status}).", (int)response.StatusCode);
                return new GeminiResult(null, "Gemini refused the request. Check that the Gemini API key is correct.");
            }
            if (!response.IsSuccessStatusCode)
                return new GeminiResult(null, null);

            var content = Parse(text);
            if (content == null)
                _logger.LogWarning("Gemini model {Model} returned an answer that could not be read.", modelName);
            return new GeminiResult(content, null);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Gemini model {Model} did not answer within {Seconds}s.", modelName, TimeoutSeconds);
            return new GeminiResult(null, null);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Could not reach Gemini.");
            return new GeminiResult(null, "Could not reach the AI service. Check the internet connection.");
        }
    }

    // Gemini's reply: candidates[0].content.parts[0].text holds our JSON object as a string.
    private static AiGeneratedContent? Parse(string responseJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            var text = doc.RootElement.GetProperty("candidates")[0]
                .GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            if (string.IsNullOrWhiteSpace(text)) return null;

            // Remove ```json fences if the model added them.
            text = text.Trim();
            if (text.StartsWith("```"))
            {
                var start = text.IndexOf('{');
                var end = text.LastIndexOf('}');
                if (start < 0 || end <= start) return null;
                text = text[start..(end + 1)];
            }

            var result = JsonSerializer.Deserialize<AiGeneratedContent>(text,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (result == null || string.IsNullOrWhiteSpace(result.Headline)) return null;

            // Keep within the database column sizes (Content and PromotionalMessage models).
            result.Headline = Cut(result.Headline, 200);
            result.Caption = Cut(result.Caption, 2000);
            result.Description = Cut(result.Description, 4000);
            result.Hashtags = Cut(result.Hashtags, 500);
            result.WhatsAppMessage = Cut(result.WhatsAppMessage, 4000);
            return result;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string Cut(string? s, int max)
    {
        s = (s ?? string.Empty).Trim();
        return s.Length <= max ? s : s[..max];
    }
}
