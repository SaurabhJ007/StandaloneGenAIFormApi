using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StandaloneGenAIFormApi.Services
{
    public static class PlaceholderNormalizer
    {
        // Map of known placeholder variants to canonical names
        private static readonly Dictionary<string, string> _map = new()
        {
            { "PN", "PolicyNumber" },
            { "Policyno", "PolicyNumber" },
            { "PolicyNo", "PolicyNumber" },
            { "Policy_Number", "PolicyNumber" },
            // Add more mappings as needed
        };

        public static string Normalize(string placeholder)
        {
            var cleaned = placeholder.Trim().Replace(" ", "").Replace("_", "");
            if (_map.TryGetValue(cleaned, out var canonical))
                return canonical;
            return cleaned;
        }

        // Extract all placeholders from text (e.g., {{PN}}, {Policyno}, etc.)
        public static IEnumerable<string> ExtractPlaceholders(string text)
        {
            var matches = Regex.Matches(text, @"[{]{1,2}([A-Za-z0-9_ ]+)[}]{1,2}");
            foreach (Match match in matches)
            {
                yield return Normalize(match.Groups[1].Value);
            }
        }
    }
}
