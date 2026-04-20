using System.Text;
using System.Text.Json;

namespace FormsSplitter.Api.Services.Llm;

public class QuasarLlmClient : ILlmClient
{
    private readonly HttpClient _httpClient;
    private readonly string _endpoint;

    public QuasarLlmClient(string endpoint, string apiKey)
    {
        _endpoint = endpoint;
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(60)
        };
        _httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
    }

    public async Task<string> SendAsync(string prompt)
    {
        var request = new
        {
            model = "gpt-5",
            messages = new[]
            {
                new { role = "system", content = "DuckCreek merge field validator. Reply only yes or no." },
                new { role = "user", content = prompt }
            },
            temperature = 0
        };

        var response = await _httpClient.PostAsync(
            _endpoint,
            new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"));

        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString()!;
    }
}