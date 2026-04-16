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
            var prompt = $@"SYSTEM PROMPT:
            You are an enterprise document analysis assistant used in a Duck Creek–style form processing system. Your role is strictly limited to semantic analysis and classification. You must NOT generate, rewrite, or modify document content. You must NOT suggest formatting, Word structure, or OpenXML changes. You must only classify text and normalize placeholder meanings. All outputs must follow the provided JSON schema exactly.

            USER PROMPT:
            You are given extracted plain text from the header, footer, and body of a Word insurance form. The document may contain placeholders instead of real values. The placeholders may appear in different synonymous formats (e.g., ""PN"", ""PolicyNo"", ""Policy Number""), but they represent the same business concept.

            Your task is to analyze the text semantically and answer the following:
            1. Determine whether the header content is a placeholder header or a real finalized header.
            2. Determine whether the footer content is a placeholder footer or a real finalized footer.
            3. Determine whether the body content requires modification when a common or category?level header/footer is applied.
            4. Identify and normalize any placeholder terms found, grouping synonymous placeholders under a single canonical meaning. Only use the following canonical placeholder names for normalization:

            PolicyNumber, PolicyStatus, PolicyType, TransactionType, TransactionEffectiveDate,
            EffectiveDate, ExpirationDate, IssueDate, WrittenDate,
            InsuredName, NamedInsured, PolicyHolderName, PrimaryInsuredName,
            InsuredAddressLine1, InsuredAddressLine2, City, State, PostalCode, Country,
            TotalPremium, WrittenPremium, AnnualPremium, Fees, Taxes,
            LineOfBusiness, JurisdictionState, RiskState,
            FormNumber, FormName, FormEdition, EditionDate,
            QuoteNumber, QuoteEffectiveDate,
            ProducerName, AgencyName, UnderwriterName,
            CancellationDate, ReinstatementDate, EndorsementNumber, EndorsementEffectiveDate

            Rules:
            - Do NOT generate or rewrite any document content.
            - Do NOT assume real values exist; all inputs contain placeholders only.
            - Base decisions purely on semantic meaning, not exact word matching.
            - If content is generic, instructional, or clearly incomplete, classify it as a placeholder.

            Input:
            Header Text:
            {header}

            Footer Text:
            {footer}

            Body Text:
            {body}

            Respond ONLY in the following JSON format.
            {{
              ""headerType"": ""PLACEHOLDER | REAL"",
              ""footerType"": ""PLACEHOLDER | REAL"",
              ""bodyRequiresModification"": true | false,
              ""normalizedPlaceholders"": {{
                ""PolicyNumber"": [""PN"", ""PolicyNo"", ""Policy Number""],
                ""EffectiveDate"": [""EffDate"", ""Effective Dt""]
                // ...
              }}
            }}";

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
