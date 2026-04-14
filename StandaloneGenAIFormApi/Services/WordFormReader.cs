using DocumentFormat.OpenXml.Packaging;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using DocumentFormat.OpenXml.Packaging;
using StandaloneGenAIFormApi.Models;
using System.IO;

namespace StandaloneGenAIFormApi.Services
{
    public class WordFormReader
    {
        public FormContent Read(string path, string? category = null)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"Form not found: {path}");

            using var doc = WordprocessingDocument.Open(path, false);
            var mainPart = doc.MainDocumentPart!;

            var headerPart = mainPart.HeaderParts.FirstOrDefault();
            var footerPart = mainPart.FooterParts.FirstOrDefault();
            var body = mainPart.Document.Body;

            return new FormContent
            {
                Category = category,
                FormPath = path,
                HeaderText = headerPart?.Header?.InnerText ?? "",
                FooterText = footerPart?.Footer?.InnerText ?? "",
                BodyText = body?.InnerText ?? "",
                HeaderXml = headerPart?.Header?.OuterXml,
                FooterXml = footerPart?.Footer?.OuterXml,
                BodyXml = body?.OuterXml
            };
        }
    }
}
