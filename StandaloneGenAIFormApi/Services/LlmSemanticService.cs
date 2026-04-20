using System.Text.Json;
using StandaloneGenAIFormApi.Services.Llm;
using StandaloneGenAIFormApi.Models;
namespace StandaloneGenAIFormApi.Services
{
    public class LlmSemanticService
    {
        private readonly CommonLlmClient _llmClient;

        public LlmSemanticService(CommonLlmClient llmClient)
        {
            _llmClient = llmClient;
        }

        public async Task<LlmSemanticResult> ClassifyHeaderFooterAndBodyAsync(
            string header, string footer, string body)
        {
            var systemPrompt =
                "You are an enterprise Duck Creek style document classification service. " +
                "Classification only. No rewriting. No generation.";

            var userPrompt = $@"
HEADER TEXT:
{header}

FOOTER TEXT:
{footer}

BODY TEXT:
{body}

Classify header/footer as PLACEHOLDER or REAL.
Determine if body requires modification.
Normalize placeholder meanings using canonical names only.
Return strictly valid JSON.
";

            var response = await _llmClient.SendAsync(systemPrompt, userPrompt);
            return JsonSerializer.Deserialize<LlmSemanticResult>(response)!;
        }
    }
}
