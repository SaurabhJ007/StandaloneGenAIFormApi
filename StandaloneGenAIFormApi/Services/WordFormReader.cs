using DocumentFormat.OpenXml.Packaging;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using DocumentFormat.OpenXml.Packaging;
using StandaloneGenAIFormApi.Models;
using System.IO;

namespace StandaloneGenAIFormApi.Services
{
    public class WordFormReader
    {
        public FormContent Read(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"Form not found: {path}");

            using var doc = WordprocessingDocument.Open(path, false);

            return new FormContent
            {
                FormPath = path,
                HeaderText = doc.MainDocumentPart!
                    .HeaderParts.FirstOrDefault()
                    ?.Header?.InnerText ?? "",

                FooterText = doc.MainDocumentPart!
                    .FooterParts.FirstOrDefault()
                    ?.Footer?.InnerText ?? "",

                BodyText = doc.MainDocumentPart!
                    .Document.Body.InnerText ?? ""
            };
        }
    }
}
