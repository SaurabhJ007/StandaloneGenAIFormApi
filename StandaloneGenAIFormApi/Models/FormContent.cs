namespace StandaloneGenAIFormApi.Models
{
    public class FormContent
    {
        public string? Category { get; set; }
        public string FormPath { get; set; } = "";
        public string HeaderText { get; set; } = "";
        public string FooterText { get; set; } = "";
        public string BodyText { get; set; } = "";

        // OpenXML raw parts for deterministic manipulation
        public string? HeaderXml { get; set; }
        public string? FooterXml { get; set; }
        public string? BodyXml { get; set; }

        // LLM semantic results
        public string? HeaderType { get; set; } // placeholder or real
        public string? FooterType { get; set; } // placeholder or real
        public bool? AlterBody { get; set; }
        public List<string>? MeaningfulMergeFields { get; set; }
        public List<string>? IrrelevantMergeFields { get; set; }
    }
}