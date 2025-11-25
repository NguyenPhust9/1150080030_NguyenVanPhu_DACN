using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Cosmetics.Models;
using System;

namespace Cosmetics.Controllers
{
    [Route("[controller]")]
    public class PredictController : Controller
    {
        private readonly string FastApiUrl = "http://localhost:5000/predict";

        // GET: /Predict
        [HttpGet]
        public IActionResult Index()
        {
            return View(); // Views/Predict/Index.cshtml
        }

        // POST: /Predict
        [HttpPost]
        public async Task<IActionResult> PostPredict(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            using var client = new HttpClient();

            // Tạo form multipart
            var form = new MultipartFormDataContent();
            var fileContent = new StreamContent(file.OpenReadStream());
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);
            form.Add(fileContent, "file", file.FileName);

            // Gửi tới FastAPI
            var response = await client.PostAsync(FastApiUrl, form);
            var result = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return BadRequest("Error from prediction API: " + result);
            }

            // Parse JSON và map "class" -> ClassName
            using var doc = JsonDocument.Parse(result);
            var root = doc.RootElement;

            var prediction = new PredictionResult
            {
                ClassName = root.GetProperty("class").GetString(),
                Confidence = root.GetProperty("confidence").GetSingle()
            };

            // Trả về View hiển thị kết quả
            return View("Result", prediction);
        }
    }
}
