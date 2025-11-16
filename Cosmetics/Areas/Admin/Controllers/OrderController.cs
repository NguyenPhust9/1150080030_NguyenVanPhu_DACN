using Cosmetics.Models;
using Cosmetics.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;

namespace Cosmetics.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Route("Admin/Order")]
    [Authorize(Roles = "Publisher,Author,Admin")]
    public class OrderController : Controller
    {
        private readonly DataContext _dataContext;
        public OrderController(DataContext context)
        {
            _dataContext = context;
        }
        [HttpGet]
        [Route("Index")]
        public async Task<IActionResult> Index()
        {
            return View(await _dataContext.Orders.OrderByDescending(p => p.Id).ToListAsync());
        }
        [HttpGet]
        [Route("ViewOrder")]
        public async Task<IActionResult> ViewOrder(string ordercode)
        {
            var DetailsOrder = await _dataContext.OrdersDetails.Include(od => od.Product)
                .Where(od => od.OrderCode == ordercode).ToListAsync();

            var Order = _dataContext.Orders.Where(o => o.OrderCode == ordercode).First();
            ViewBag.ShippingCost = Order.ShippingCost;
            ViewBag.Status = Order.Status;

            return View(DetailsOrder);
        }

        [HttpPost]
        [Route("UpdateOrder")]
        public async Task<IActionResult> UpdateOrder(string ordercode, int status)
        {
            if (string.IsNullOrEmpty(ordercode))
                return Json(new { success = false, message = "Không tìm thấy mã đơn hàng" });

            var order = await _dataContext.Orders.FirstOrDefaultAsync(o => o.OrderCode == ordercode);
            if (order == null)
                return Json(new { success = false, message = "Đơn hàng không tồn tại" });

            order.Status = status;
            await _dataContext.SaveChangesAsync();  // lưu trạng thái đơn hàng trước

            // ==============================================
            // 🔥 CHỈ CẬP NHẬT THỐNG KÊ KHI ĐƠN ĐÃ XỬ LÝ (status = 2)
            // ==============================================
            if (status == 2)
            {
                // lấy chi tiết đơn
                var details = await _dataContext.OrdersDetails
                    .Include(d => d.Product)
                    .Where(d => d.OrderCode == ordercode)
                    .ToListAsync();

                var date = order.CreatedDate.Date;

                var stat = await _dataContext.Statisticials
                    .FirstOrDefaultAsync(s => s.DateCreated.Date == date);

                if (stat != null)
                {
                    // cập nhật bản ghi thống kê
                    stat.Quantity += details.Sum(x => x.Quantity);
                    stat.Sold += details.Sum(x => x.Quantity);
                    stat.Revenue += details.Sum(x => x.Quantity * x.Product.Price);
                    stat.Profit += details.Sum(x => x.Quantity * (x.Product.Price - x.Product.CapitalPrice));

                    _dataContext.Statisticials.Update(stat);
                }
                else
                {
                    // tạo mới thống kê
                    var newStat = new StatisticialModel
                    {
                        DateCreated = date,
                        Quantity = details.Sum(x => x.Quantity),
                        Sold = details.Sum(x => x.Quantity),
                        Revenue = details.Sum(x => x.Quantity * x.Product.Price),
                        Profit = details.Sum(x => x.Quantity * (x.Product.Price - x.Product.CapitalPrice))
                    };

                    await _dataContext.Statisticials.AddAsync(newStat);
                }

                await _dataContext.SaveChangesAsync();   // lưu thống kê
            }

            return Json(new { success = true, message = "Cập nhật thành công" });
        }

        [HttpGet]
                    [Route("Delete")]
                    public async Task<IActionResult> Delete(string ordercode)
                    {
                        var order = await _dataContext.Orders.FirstOrDefaultAsync(o => o.OrderCode == ordercode);

                        if (order == null)
                        {
                            return NotFound();
                        }
                        try
                        {

                            //delete order
                            _dataContext.Orders.Remove(order);


                            await _dataContext.SaveChangesAsync();

                            return RedirectToAction("Index");
                        }
                        catch (Exception)
                        {

                            return StatusCode(500, "An error occurred while deleting the order.");
                        }
                    }

    }
}