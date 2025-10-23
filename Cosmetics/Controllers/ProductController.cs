using Cosmetics.Models;
using Cosmetics.Models.ViewModels;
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
        public async Task<IActionResult> Details(int Id)
        {
            if (Id == 0) return RedirectToAction("Index");

            var productsById = await _dataContext.Products
                .Include(p => p.Ratings)
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .FirstOrDefaultAsync(p => p.Id == Id);

            if (productsById == null)
                return NotFound();

            var relatedProducts = await _dataContext.Products
                .Where(p => p.CategoryId == productsById.CategoryId && p.Id != productsById.Id)
                .Take(4)
                .ToListAsync();

            ViewBag.RelatedProducts = relatedProducts;

            var viewModel = new ProductDetailsViewModel
            {
                ProductDetails = productsById,
                Rating = new RatingModel { ProductId = productsById.Id } 
            };

            return View(viewModel);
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
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CommentProduct([Bind(Prefix = "Rating")] RatingModel rating)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value.Errors.Count > 0)
                    .Select(x => new { Field = x.Key, Error = x.Value.Errors.First().ErrorMessage })
                    .ToList();

                TempData["error"] = string.Join("; ", errors.Select(e => $"{e.Field}: {e.Error}"));
                return RedirectToAction("Detail", new { id = rating.ProductId });
            }

            try
            {
                _dataContext.Ratings.Add(rating);
                await _dataContext.SaveChangesAsync();
                TempData["success"] = "Thêm đánh giá thành công!";
            }
            catch (Exception ex)
            {
                TempData["error"] = $"Lỗi khi lưu đánh giá: {ex.Message}";
            }

            return RedirectToAction("Detail", new { id = rating.ProductId });
        }

    }
}
