using Cosmetics.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cosmetics.Controllers
{
    public class ProductController : Controller
    {
        private readonly DataContext _dataContext;
        public ProductController(DataContext context)
        {
            _dataContext = context;
        }

        public IActionResult Index()
        {
               return View();
        }
        public async Task <IActionResult> Details(int Id)
        {
            if (Id == null) 
                return RedirectToAction("Index");
            var productsById = _dataContext.Products.Where(p => p.Id == Id).FirstOrDefault();

            return View(productsById);
        }
        public async Task<IActionResult> Search(string searchTerm)
        {
            if (string.IsNullOrEmpty(searchTerm))
            {
                return RedirectToAction("Index");
            }

            var products = await _dataContext.Products
                .Where(p => p.Name.ToLower().Contains(searchTerm.ToLower())
                         || p.Description.ToLower().Contains(searchTerm.ToLower()))
                .ToListAsync();

            ViewBag.Keyword = searchTerm;
            return View(products);
        }
    }
}
