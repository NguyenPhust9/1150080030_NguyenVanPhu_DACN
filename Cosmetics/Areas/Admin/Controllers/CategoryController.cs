using Cosmetics.Models;
using Cosmetics.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cosmetics.Areas.Admin.Controllers
{
    [Area("Admin")]

    [Route("Admin/Category")]
    [Authorize(Roles = "Publisher ,Author")]

    public class CategoryController : Controller
    {
        private readonly DataContext _dataContext;

        public CategoryController(DataContext context)
        {
            _dataContext = context;
        }

        // ================== DANH SÁCH DANH MỤC ==================
        [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index()
        {
            var categories = await _dataContext.Categories.ToListAsync();
            return View(categories);
        }

        // ================== FORM TẠO DANH MỤC ==================
        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryModel category)
        {
            if (ModelState.IsValid)
            {
                category.Slug = category.Name.Trim().Replace(" ", "-").ToLower();

                bool slugExist = await _dataContext.Categories
                    .AnyAsync(c => c.Slug == category.Slug);

                if (slugExist)
                {
                    ModelState.AddModelError("Name", "Danh mục đã tồn tại trong database");
                    return View(category);
                }

                _dataContext.Categories.Add(category);
                await _dataContext.SaveChangesAsync();

                TempData["success"] = "Thêm danh mục thành công";
                return RedirectToAction(nameof(Index));
            }

            TempData["error"] = "Model có lỗi, vui lòng kiểm tra lại";
            return View(category);
        }

        // ================== FORM EDIT DANH MỤC ==================
        [HttpGet("Edit/{Id}")]
        public async Task<IActionResult> Edit(int Id)
        {
            var category = await _dataContext.Categories.FindAsync(Id);
            if (category == null)
            {
                TempData["error"] = "Danh mục không tồn tại";
                return RedirectToAction("Index");
            }
            return View(category);
        }

        [HttpPost("Edit/{Id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int Id, CategoryModel category)
        {
            if (Id != category.Id)
                return BadRequest("Id không hợp lệ");

            if (ModelState.IsValid)
            {
                category.Slug = category.Name.Trim().Replace(" ", "-").ToLower();

                // Kiểm tra slug trùng với danh mục khác
                bool slugExist = await _dataContext.Categories
                    .AnyAsync(c => c.Slug == category.Slug && c.Id != category.Id);

                if (slugExist)
                {
                    ModelState.AddModelError("Name", "Slug đã tồn tại cho danh mục khác");
                    return View(category);
                }

                _dataContext.Update(category);
                await _dataContext.SaveChangesAsync();

                TempData["success"] = "Cập nhật danh mục thành công";
                return RedirectToAction("Index");
            }

            TempData["error"] = "Model có một vài lỗi, vui lòng kiểm tra lại";
            return View(category);
        }

        // ================== XÓA DANH MỤC ==================
        [HttpGet("Delete/{Id}")]
        public async Task<IActionResult> Delete(int Id)
        {
            var category = await _dataContext.Categories.FindAsync(Id);
            if (category == null)
            {
                TempData["error"] = "Danh mục không tồn tại";
                return RedirectToAction("Index");
            }

            _dataContext.Categories.Remove(category);
            await _dataContext.SaveChangesAsync();

            TempData["success"] = "Danh mục đã được xóa thành công";
            return RedirectToAction("Index");
        }
    }
}
