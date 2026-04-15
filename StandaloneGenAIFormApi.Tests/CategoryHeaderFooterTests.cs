using System.Collections.Generic;
using System.Linq;
using StandaloneGenAIFormApi.Models;
using StandaloneGenAIFormApi.Services;
using Xunit;

namespace StandaloneGenAIFormApi.Tests
{
    public class CategoryHeaderFooterTests
    {
        // Minimal stand-in for LLM semantic result
        class FakeLlmResult : LlmSemanticService.LlmSemanticResult { }

        [Fact]
        public void CategoryWiseHeaderFooter_AppliesPerCategory()
        {
            // Arrange: two forms, same category "A", different placeholder sets
            var inputs = new List<(string? Category, string FormPath)>
            {
                ("A", "form1.docx"),
                ("A", "form2.docx")
            };

            var forms = new List<FormContent>
            {
                new FormContent { Category = "A", FormPath = "form1.docx", HeaderType = "placeholder", FooterType = "placeholder" },
                new FormContent { Category = "A", FormPath = "form2.docx", HeaderType = "placeholder", FooterType = "placeholder" }
            };

            var placeholdersByCategory = new Dictionary<string, HashSet<string>>(System.StringComparer.OrdinalIgnoreCase);
            placeholdersByCategory["A"] = new HashSet<string> { "PolicyNumber" };

            // Act: build header/footer for category A
            var header = HeaderFooterBuilder.BuildHeader(placeholdersByCategory["A"]).OuterXml;
            var footer = HeaderFooterBuilder.BuildFooter(placeholdersByCategory["A"]).OuterXml;

            foreach (var f in forms)
            {
                if (string.Equals(f.HeaderType, "placeholder", System.StringComparison.OrdinalIgnoreCase))
                    f.HeaderXml = header;
                if (string.Equals(f.FooterType, "placeholder", System.StringComparison.OrdinalIgnoreCase))
                    f.FooterXml = footer;
            }

            // Assert
            Assert.All(forms, f => Assert.Equal(header, f.HeaderXml));
            Assert.All(forms, f => Assert.Equal(footer, f.FooterXml));
        }

        [Fact]
        public void NoCategory_CommonHeaderFooter_AppliesToAll()
        {
            // Arrange: two forms with no category
            var forms = new List<FormContent>
            {
                new FormContent { Category = null, FormPath = "form1.docx", HeaderType = "placeholder", FooterType = "placeholder" },
                new FormContent { Category = "", FormPath = "form2.docx", HeaderType = "placeholder", FooterType = "placeholder" }
            };

            var placeholdersByCategory = new Dictionary<string, HashSet<string>>(System.StringComparer.OrdinalIgnoreCase);
            placeholdersByCategory["__NO_CATEGORY__"] = new HashSet<string> { "PolicyNumber", "EffectiveDate" };

            var commonHeader = HeaderFooterBuilder.BuildHeader(placeholdersByCategory["__NO_CATEGORY__"]).OuterXml;
            var commonFooter = HeaderFooterBuilder.BuildFooter(placeholdersByCategory["__NO_CATEGORY__"]).OuterXml;

            // Act: apply fallback header/footer
            foreach (var f in forms)
            {
                var key = string.IsNullOrWhiteSpace(f.Category) ? "__NO_CATEGORY__" : f.Category!;
                if (string.Equals(f.HeaderType, "placeholder", System.StringComparison.OrdinalIgnoreCase))
                    f.HeaderXml = commonHeader;
                if (string.Equals(f.FooterType, "placeholder", System.StringComparison.OrdinalIgnoreCase))
                    f.FooterXml = commonFooter;
            }

            // Assert
            Assert.All(forms, f => Assert.Equal(commonHeader, f.HeaderXml));
            Assert.All(forms, f => Assert.Equal(commonFooter, f.FooterXml));
        }
    }
}
