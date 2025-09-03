using Microsoft.AspNetCore.Mvc;
using PdfReaderDemo.Services;


namespace PdfReaderDemo.Controllers
{
    public class PdfController : Controller
    {
        private readonly PdfService _pdfService;

        public PdfController(PdfService pdfService)
        {
            _pdfService = pdfService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Download(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return BadRequest();

            // Path to Temp folder
            string filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Temp", fileName);

            if (!System.IO.File.Exists(filePath))
                return NotFound();

            // Stream the file with download header
            byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(fileBytes, "application/pdf", fileName);
        }

        [HttpPost]
        public async Task<IActionResult> Upload(IFormFile pdfFile)
        {
            if (pdfFile == null || pdfFile.Length == 0)
            {
                ViewBag.Message = "Please upload a valid PDF file.";
                return View("Index");
            }

            var filePath = Path.Combine(Path.GetTempPath(), pdfFile.FileName);
            using (var stream = System.IO.File.Create(filePath))
            {
                await pdfFile.CopyToAsync(stream);
            }

            var records = _pdfService.ExtractSoaData(filePath);

            // Split PDFs and save in wwwroot/Temp
            var splitFiles = _pdfService.SplitPdfByAccountCode(filePath, records);
            ViewBag.SplitFiles = splitFiles;

            return View("SplitResult");
        }

    }
}
