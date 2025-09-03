using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;


namespace PdfReaderDemo.Services
{
    public class PdfService
    {
        public class SoaRecord
        {
            public string Date { get; set; } = "";
            public string AccountCode { get; set; } = "";
            public int PageNumber { get; set; }
        }

        public List<SoaRecord> ExtractSoaData(string filePath)
        {
            var records = new List<SoaRecord>();

            using var pdfReader = new PdfReader(filePath);
            using var pdfDoc = new PdfDocument(pdfReader);

            for (int i = 1; i <= pdfDoc.GetNumberOfPages(); i++)
            {
                string pageText = PdfTextExtractor.GetTextFromPage(pdfDoc.GetPage(i));

                var dateMatch = Regex.Match(
                    pageText,
                    @"Statement of Account as at\s+([0-9]{2}\s+\w+,\s+[0-9]{4})",
                    RegexOptions.IgnoreCase);

                var codeMatch = Regex.Match(
                    pageText,
                    @"Account Code\s*:\s*([A-Za-z0-9\-]+)",
                    RegexOptions.IgnoreCase);

                if (dateMatch.Success && codeMatch.Success)
                {
                    records.Add(new SoaRecord
                    {
                        Date = dateMatch.Groups[1].Value,
                        AccountCode = codeMatch.Groups[1].Value,
                        PageNumber = i
                    });
                }
            }

            return records;
        }

        // ✅ Split original PDF into per-account PDFs
        public List<string> SplitPdfByAccountCode(string originalPdfPath, List<SoaRecord> records)
        {
            var outputFiles = new List<string>();

            // Group by AccountCode
            var grouped = records.GroupBy(r => r.AccountCode);

            // Ensure Temp folder exists in wwwroot
            string wwwRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Temp");
            Directory.CreateDirectory(wwwRoot);

            foreach (var group in grouped)
            {
                string accountCode = group.Key;

                // Get all pages for this account code
                var pages = group.Select(r => r.PageNumber).Distinct().OrderBy(p => p).ToList();

                // Use the **first date** for the file name (you can choose logic if multiple dates exist)
                string dateStr = group.First().Date.Replace(" ", "-"); // Replace spaces with hyphens
                string safeDate = Regex.Replace(dateStr, @"[^\w\-]", ""); // Remove any special chars

                string outputFileName = $"SOA_{safeDate}_{accountCode}.pdf";
                string outputPath = Path.Combine(wwwRoot, outputFileName);

                outputFiles.Add(outputFileName); // Return file name for view links

                using var pdfReader = new PdfReader(originalPdfPath);
                using var pdfWriter = new PdfWriter(outputPath);
                using var pdfDoc = new PdfDocument(pdfReader);
                using var newPdf = new PdfDocument(pdfWriter);

                foreach (int pageNum in pages)
                {
                    pdfDoc.CopyPagesTo(pageNum, pageNum, newPdf);
                }

                newPdf.Close();
            }

            return outputFiles;
        }


    }
}
