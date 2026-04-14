using System.Collections.Generic;
using System.Linq;
using DocumentFormat.OpenXml.Wordprocessing;
using DocumentFormat.OpenXml;

namespace StandaloneGenAIFormApi.Services
{
    public static class HeaderFooterBuilder
    {
        // Build a header/footer with all normalized placeholders
        public static Header BuildHeader(IEnumerable<string> placeholders)
        {
            var header = new Header();
            var para = new Paragraph();
            foreach (var ph in placeholders.Distinct())
            {
                para.Append(new Run(new Text($"{{{{{ph}}}}} ")));
            }
            header.Append(para);
            return header;
        }

        public static Footer BuildFooter(IEnumerable<string> placeholders)
        {
            var footer = new Footer();
            var para = new Paragraph();
            foreach (var ph in placeholders.Distinct())
            {
                para.Append(new Run(new Text($"{{{{{ph}}}}} ")));
            }
            footer.Append(para);
            return footer;
        }
    }
}
