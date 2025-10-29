using Microsoft.AspNetCore.Mvc;

namespace Cosmetics.Controllers
{
    public class ChatPageController : Controller
    {
        // Khi truy cập /chat → render view
        [HttpGet("/chat")]
        public IActionResult Index()
        {
            return View("Views/Chat/Index.cshtml");
        }
    }
}
