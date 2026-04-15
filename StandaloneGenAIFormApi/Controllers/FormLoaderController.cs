using Microsoft.AspNetCore.Mvc;
using StandaloneGenAIFormApi.Services;
using StandaloneGenAIFormApi.Models;

namespace StandaloneGenAIFormApi.Controllers
{
    [ApiController]
    [Route("api/forms")]
    public class FormLoaderController : ControllerBase
    {
        private readonly ExcelFormReader _excelReader = new();
        private readonly WordFormReader _wordReader = new();
        // TODO: Move these to config
        private readonly LlmSemanticService _llmService = new(
            "https://quasarmarket.coforge.com/qag/llmrouter-api/v2/chat/completions", // endpoint
            "c9e3354a-1a36-4114-9471-2d7b25b57995" // replace with your real key or inject via config
        );

        [HttpPost("load-excel")]
        public async Task<IActionResult> LoadExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Excel file missing");

            using var stream = file.OpenReadStream();

            var categoryAndFormPaths = _excelReader.ReadCategoryAndFormPaths(stream);


            var forms = new List<FormContent>();

            // Collect normalized placeholders per category (use sentinel for missing category)
            var placeholdersByCategory = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            // First pass: LLM normalization and classification
            foreach (var (category, formPath) in categoryAndFormPaths)
            {
                var form = _wordReader.Read(formPath, category);
                var llmResult = await _llmService.ClassifyHeaderFooterAndBodyAsync(
                    form.HeaderText, form.FooterText, form.BodyText);
                form.HeaderType = llmResult.headerType;
                form.FooterType = llmResult.footerType;

                var categoryKey = string.IsNullOrWhiteSpace(category) ? "__NO_CATEGORY__" : category!;
                if (!placeholdersByCategory.TryGetValue(categoryKey, out var set))
                {
                    set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    placeholdersByCategory[categoryKey] = set;
                }

                if (llmResult.normalizedPlaceholders != null)
                {
                    foreach (var ph in llmResult.normalizedPlaceholders.Keys)
                        set.Add(ph);
                }

                forms.Add(form);
            }

            // Build headers/footers per category
            var headerByCategory = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var footerByCategory = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in placeholdersByCategory)
            {
                var header = HeaderFooterBuilder.BuildHeader(kv.Value);
                var footer = HeaderFooterBuilder.BuildFooter(kv.Value);
                headerByCategory[kv.Key] = header.OuterXml;
                footerByCategory[kv.Key] = footer.OuterXml;
            }

            // Also produce a union/common header/footer for response (union of all placeholders)
            var allNormalizedPlaceholders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var hs in placeholdersByCategory.Values)
                foreach (var ph in hs)
                    allNormalizedPlaceholders.Add(ph);

            var commonHeader = HeaderFooterBuilder.BuildHeader(allNormalizedPlaceholders);
            var commonFooter = HeaderFooterBuilder.BuildFooter(allNormalizedPlaceholders);

            // Deterministically apply header/footer per form based on its category (fallback to __NO_CATEGORY__)
            foreach (var form in forms)
            {
                var key = string.IsNullOrWhiteSpace(form.Category) ? "__NO_CATEGORY__" : form.Category!;

                headerByCategory.TryGetValue(key, out var headerXml);
                footerByCategory.TryGetValue(key, out var footerXml);

                // fallback to overall no-category group if specific group not present
                if (headerXml == null && headerByCategory.TryGetValue("__NO_CATEGORY__", out var overallHeader))
                    headerXml = overallHeader;
                if (footerXml == null && footerByCategory.TryGetValue("__NO_CATEGORY__", out var overallFooter))
                    footerXml = overallFooter;

                if (!string.IsNullOrEmpty(headerXml) && string.Equals(form.HeaderType, "placeholder", StringComparison.OrdinalIgnoreCase))
                {
                    form.HeaderXml = headerXml;
                }
                if (!string.IsNullOrEmpty(footerXml) && string.Equals(form.FooterType, "placeholder", StringComparison.OrdinalIgnoreCase))
                {
                    form.FooterXml = footerXml;
                }
            }

            // Group by category if present, else treat as one group
            var grouped = forms.GroupBy(f => string.IsNullOrWhiteSpace(f.Category) ? "__NO_CATEGORY__" : f.Category)
                .ToDictionary(g => g.Key, g => g.ToList());

            // Output for review (shows normalized placeholders and header/footer structure)
            var result = new {
                Placeholders = allNormalizedPlaceholders.ToList(),
                CommonHeaderXml = commonHeader.OuterXml,
                CommonFooterXml = commonFooter.OuterXml,
                Forms = forms.Select(f => new {
                    f.FormPath,
                    f.Category,
                    f.HeaderType,
                    f.FooterType,
                    f.HeaderXml,
                    f.FooterXml
                })
            };

            return Ok(result);
        }
    }
}