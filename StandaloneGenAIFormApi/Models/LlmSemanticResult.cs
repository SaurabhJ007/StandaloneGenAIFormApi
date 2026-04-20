using System.Collections.Generic;

namespace StandaloneGenAIFormApi.Models
{
    public class LlmSemanticResult
    {
        // "PLACEHOLDER" | "REAL"
        public string headerType { get; set; } = "PLACEHOLDER";

        // "PLACEHOLDER" | "REAL"
        public string footerType { get; set; } = "PLACEHOLDER";

        public bool bodyRequiresModification { get; set; }

        // Canonical placeholder → list of variants found
        public Dictionary<string, List<string>> normalizedPlaceholders { get; set; }
            = new();
    }
}