using Microsoft.AspNetCore.Mvc;

namespace Cosmetics.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ChatController : Controller
    {
        // Giao diện chat cho admin
        public IActionResult Index()
        {
            return View();
        }
    }
}
