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
            var allNormalizedPlaceholders = new HashSet<string>();

            // First pass: LLM normalization and classification
            foreach (var (category, formPath) in categoryAndFormPaths)
            {
                var form = _wordReader.Read(formPath, category);
                var llmResult = await _llmService.ClassifyHeaderFooterAndBodyAsync(
                    form.HeaderText, form.FooterText, form.BodyText);
                form.HeaderType = llmResult.headerType;
                form.FooterType = llmResult.footerType;
                // Collect all normalized placeholders for common header/footer
                if (llmResult.normalizedPlaceholders != null)
                {
                    foreach (var ph in llmResult.normalizedPlaceholders.Keys)
                        allNormalizedPlaceholders.Add(ph);
                }
                forms.Add(form);
            }

            // Build a common header/footer with all normalized placeholders
            var commonHeader = HeaderFooterBuilder.BuildHeader(allNormalizedPlaceholders);
            var commonFooter = HeaderFooterBuilder.BuildFooter(allNormalizedPlaceholders);

            // Deterministically apply header/footer if classified as placeholder
            foreach (var form in forms)
            {
                if (form.HeaderType == "placeholder")
                {
                    // Overwrite header XML with generated common header
                    form.HeaderXml = commonHeader.OuterXml;
                }
                // else: keep original
                if (form.FooterType == "placeholder")
                {
                    form.FooterXml = commonFooter.OuterXml;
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