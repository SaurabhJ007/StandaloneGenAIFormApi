using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace StandaloneGenAIFormApi.Services
{
    public class LlmSemanticService
    {
        private readonly string _llmEndpoint;
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;

        public LlmSemanticService(string llmEndpoint, string apiKey)
        {
            _llmEndpoint = llmEndpoint;
            _apiKey = apiKey;
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        }

        public async Task<LlmSemanticResult> ClassifyHeaderFooterAndBodyAsync(string header, string footer, string body)
        {
            // LLM Prompt for placeholder normalization and header/footer classification
            var prompt = $@"You are an expert in insurance document processing. Given the following extracted header, footer, and body text from a Word form, do the following:

1. For each placeholder (e.g., {{PN}}, {{PolicyNo}}, {{PolicyNumber}}, etc.), normalize it to a canonical name (e.g., 'PolicyNumber').
2. List all normalized placeholders found in the header, footer, and body.
3. For the header and footer, classify each as either 'placeholder' (if it only contains placeholders or template text) or 'real' (if it contains actual content).
4. Respond in this JSON format:
{{
  ""normalizedPlaceholders"": [""PolicyNumber"", ...],
  ""headerType"": ""placeholder"" | ""real"",
  ""footerType"": ""placeholder"" | ""real""
}}

Header: {header}
Footer: {footer}
Body: {body}";

            var requestBody = new
            {
                messages = new[]
                {
                    new { role = "user", content = prompt }
                }
            };
            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(_llmEndpoint, content);
            response.EnsureSuccessStatusCode();
            var resultJson = await response.Content.ReadAsStringAsync();
            // Parse the LLM's JSON response (assume it's in 'content' field)
            var doc = JsonDocument.Parse(resultJson);
            var contentText = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            var semanticResult = JsonSerializer.Deserialize<LlmSemanticResult>(contentText!);
            return semanticResult!;
        }
    }

    public class LlmSemanticResult
    {
        public string headerType { get; set; } = "PLACEHOLDER"; // or "REAL"
        public string footerType { get; set; } = "PLACEHOLDER"; // or "REAL"
        public bool bodyRequiresModification { get; set; }
        public Dictionary<string, List<string>> normalizedPlaceholders { get; set; } = new();
    }
}
