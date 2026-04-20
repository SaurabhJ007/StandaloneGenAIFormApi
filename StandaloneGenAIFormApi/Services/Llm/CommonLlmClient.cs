using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace StandaloneGenAIFormApi.Services.Llm
{
    public class CommonLlmClient
    {
        private readonly HttpClient _httpClient;
        private readonly CommonLlmOptions _options;

        public CommonLlmClient(IOptions<CommonLlmOptions> options)
        {
            _options = options.Value;

            if (string.IsNullOrWhiteSpace(_options.Endpoint))
                throw new InvalidOperationException("LLM Endpoint is missing");

            if (string.IsNullOrWhiteSpace(_options.Model))
                throw new InvalidOperationException("LLM Model is missing");

            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(60)
            };

            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                // Works for Quasar / Gemini style keys
                _httpClient.DefaultRequestHeaders.Add("x-api-key", _options.ApiKey);
            }

            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        }

        public async Task<string> SendAsync(string systemPrompt, string userPrompt, int maxTokens = 800, double temperature = 0.2)
        {
            var requestBody = new
            {
                model = _options.Model,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                },
                temperature = temperature,
                max_tokens = maxTokens
            };

            var content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync(_options.Endpoint, content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new ApplicationException(
                    $"LLM ERROR {(int)response.StatusCode}: {error}");
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString()!;
        }
    }
}