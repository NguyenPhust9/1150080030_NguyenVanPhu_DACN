using Microsoft.AspNetCore.Mvc;

namespace Cosmetics.Controllers
{
    public class ChatPageController : Controller
    {
        [HttpGet("/chat")]
        public IActionResult Index()
        {
            return View("Views/Chat/Index.cshtml");
        }
    }
}
