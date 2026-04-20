using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using StandaloneGenAIFormApi.Services;
using StandaloneGenAIFormApi.Models;

namespace StandaloneGenAIFormApi.Controllers
{
    [ApiController]
    [Route("api/forms")]
    public class FormLoaderController : ControllerBase
    {
        private readonly ExcelFormReader _excelReader;
        private readonly WordFormReader _wordReader;
        private readonly LlmSemanticService _llmService;

        // ✅ CORRECT: constructor injection
        public FormLoaderController(
            ExcelFormReader excelReader,
            WordFormReader wordReader,
            LlmSemanticService llmService)
        {
            _excelReader = excelReader;
            _wordReader = wordReader;
            _llmService = llmService;
        }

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
                    form.HeaderText,
                    form.FooterText,
                    form.BodyText);

                form.HeaderType = llmResult.headerType;
                form.FooterType = llmResult.footerType;
                form.AlterBody = llmResult.bodyRequiresModification;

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
                if (form.HeaderType?.Equals("placeholder", StringComparison.OrdinalIgnoreCase) == true)
                {
                    form.HeaderXml = commonHeader.OuterXml;
                }

                if (form.FooterType?.Equals("placeholder", StringComparison.OrdinalIgnoreCase) == true)
                {
                    form.FooterXml = commonFooter.OuterXml;
                }
            }

            var result = new
            {
                Placeholders = allNormalizedPlaceholders.ToList(),
                CommonHeaderXml = commonHeader.OuterXml,
                CommonFooterXml = commonFooter.OuterXml,
                Forms = forms.Select(f => new
                {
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