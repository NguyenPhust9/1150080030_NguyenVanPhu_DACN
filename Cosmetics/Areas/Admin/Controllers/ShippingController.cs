using Cosmetics.Models;
using Cosmetics.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cosmetics.Areas.Admin.Controllers
{
    [ApiExplorerSettings(IgnoreApi = true)]

    [Area("Admin")]
    [Route("Admin/Shipping")]
    [Authorize(Roles = "Admin, Publisher, Author")]
    public class ShippingController : Controller
    {
        private readonly DataContext _dataContext;

        public ShippingController(DataContext context)
        {
            _dataContext = context;
        }

        [Route("Index")]
        public async Task<IActionResult> Index()
        {
            var shippingList = await _dataContext.Shippings.ToListAsync();
            ViewBag.Shippings = shippingList;
            return View();
        }

        [HttpPost]
        [Route("StoreShipping")]
        public async Task<IActionResult> StoreShipping(
            ShippingModel shippingModel,
            string phuong,
            string quan,
            string tinh,
            decimal price)
        {
            shippingModel.City = tinh;
            shippingModel.District = quan;
            shippingModel.Ward = phuong;
            shippingModel.Price = price;

            try
            {
                var existingShipping = await _dataContext.Shippings
                    .AnyAsync(x => x.City == tinh && x.District == quan && x.Ward == phuong);

                if (existingShipping)
                {
                    return Ok(new { duplicate = true, message = "Dữ liệu trùng lặp." });
                }

                _dataContext.Shippings.Add(shippingModel);
                await _dataContext.SaveChangesAsync();

                return Ok(new { success = true, message = "Thêm shipping thành công" });
            }
            catch (Exception)
            {
                return StatusCode(500, "An error occurred while adding shipping.");
            }
        }

        [Route("Delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var shipping = await _dataContext.Shippings.FindAsync(id);

            if (shipping == null)
            {
                TempData["error"] = "Không tìm thấy shipping cần xóa.";
                return RedirectToAction("Index");
            }

            _dataContext.Shippings.Remove(shipping);
            await _dataContext.SaveChangesAsync();

            TempData["success"] = "Đã xóa thành công";
            return RedirectToAction("Index");
        }
    }
}
