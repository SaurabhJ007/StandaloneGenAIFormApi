//using DocumentFormat.OpenXml.Packaging;
//using DocumentFormat.OpenXml.Spreadsheet;
//using ExcelDataReader;
//using System.Data;
//using System.Text;


//namespace StandaloneGenAIFormApi.Services
//{
//    public class ExcelFormReader
//    {
//        public List<string> ReadFormPaths(Stream excelStream)
//        {
//            var paths = new List<string>();

//            using var doc = SpreadsheetDocument.Open(excelStream, false);

//            var workbookPart = doc.WorkbookPart!;
//            var sheet = workbookPart.Workbook.Sheets!
//                .OfType<Sheet>()
//                .First(s => s.Name == "FormsList");

//            var worksheetPart =
//                (WorksheetPart)workbookPart.GetPartById(sheet.Id!);

//            var rows = worksheetPart.Worksheet
//                .Elements<Row>()
//                .Skip(1); // skip headers

//            foreach (var row in rows)
//            {
//                var cells = row.Elements<Cell>().ToList();
//                if (cells.Count < 8) continue;

//                string rawPath = cells[7].InnerText; // Form Path column
//                if (!string.IsNullOrWhiteSpace(rawPath))
//                {
//                    paths.Add(rawPath.Replace("\\\\", "\\"));
//                }
//            }

//            return paths;
//        }
//    }
//}

using ExcelDataReader;
using System.Data;
using System.Text;

namespace StandaloneGenAIFormApi.Services
{
    public class ExcelFormReader
    {
        public List<(string? Category, string FormPath)> ReadCategoryAndFormPaths(Stream excelStream)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            using var reader = ExcelReaderFactory.CreateReader(excelStream);
            var dataSet = reader.AsDataSet();

            var table = dataSet.Tables["FormsList"];
            if (table == null)
                throw new Exception("Sheet 'FormsList' not found");

            int headerRowIndex = -1;
            int categoryColIndex = -1;
            int formPathColIndex = -1;

            // Locate header row and column indices
            for (int r = 0; r < table.Rows.Count; r++)
            {
                for (int c = 0; c < table.Columns.Count; c++)
                {
                    var cell = table.Rows[r][c]?.ToString()?.Trim();
                    if (cell != null)
                    {
                        if (categoryColIndex == -1 && cell.Equals("Category", StringComparison.OrdinalIgnoreCase))
                        {
                            categoryColIndex = c;
                        }
                        if (formPathColIndex == -1 && cell.Equals("Form Path", StringComparison.OrdinalIgnoreCase))
                        {
                            formPathColIndex = c;
                        }
                    }
                }
                if (categoryColIndex != -1 && formPathColIndex != -1)
                {
                    headerRowIndex = r;
                    break;
                }
            }

            if (formPathColIndex == -1)
                throw new Exception("'Form Path' header not found in Excel");

            // Read data rows below header
            var result = new List<(string? Category, string FormPath)>();
            for (int r = headerRowIndex + 1; r < table.Rows.Count; r++)
            {
                var formPath = table.Rows[r][formPathColIndex]?.ToString()?.Trim();
                if (string.IsNullOrWhiteSpace(formPath))
                    continue;

                string? category = null;
                if (categoryColIndex != -1)
                {
                    category = table.Rows[r][categoryColIndex]?.ToString()?.Trim();
                }

                result.Add((category, formPath));
            }
            return result;
        }
    }
}