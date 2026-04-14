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

        [HttpPost("load-excel")]
        public async Task<IActionResult> LoadExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Excel file missing");

            using var stream = file.OpenReadStream();

            var categoryAndFormPaths = _excelReader.ReadCategoryAndFormPaths(stream);

            var forms = new List<FormContent>();

            foreach (var (category, formPath) in categoryAndFormPaths)
            {
                Console.WriteLine($"Attempting to load Word file: {formPath} (Category: {category})");
                forms.Add(_wordReader.Read(formPath));
            }

            return Ok(forms);
        }
    }
}