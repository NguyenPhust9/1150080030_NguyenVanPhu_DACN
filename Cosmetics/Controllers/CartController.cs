using Cosmetics.Models;
using Cosmetics.Models.ViewModels;
using Cosmetics.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace Cosmetics.Controllers
{
    [ApiExplorerSettings(IgnoreApi = true)]
    public class CartController : Controller
    {
        private readonly DataContext _dataContext;

        public CartController(DataContext context)
        {
            _dataContext = context;
        }

        public IActionResult Index(ShippingModel shippingModel)
        {
            var cartItems = HttpContext.Session.GetJson<List<CartItemModel>>("Cart") ?? new List<CartItemModel>();

            // Lấy giá shipping từ cookie
            var shippingPriceCookie = Request.Cookies["ShippingPrice"];
            decimal shippingPrice = 0;

            if (shippingPriceCookie != null)
            {
                try
                {
                    shippingPrice = JsonConvert.DeserializeObject<decimal>(shippingPriceCookie);
                }
                catch
                {
                    shippingPrice = 0;
                }
            }

            // Lấy coupon code từ cookie
            var couponCode = Request.Cookies["CouponTitle"];

            var cartVM = new CartItemViewModel
            {
                CartItems = cartItems,
                GrandTotal = cartItems.Sum(x => x.Quantity * x.Price),
            };

            return View(cartVM);
        }

        [HttpPost]
        public async Task<IActionResult> Add(int id)
        {
            try
            {
                var product = await _dataContext.Products.FindAsync(id);
                if (product == null)
                    return Json(new { success = false, message = "❌ Sản phẩm không tồn tại." });

                // Lấy giỏ hàng từ session
                var cart = HttpContext.Session.GetJson<List<CartItemModel>>("Cart") ?? new List<CartItemModel>();

                // Tìm sản phẩm có sẵn trong giỏ
                var existingItem = cart.FirstOrDefault(c => c.ProductId == id);

                if (existingItem == null)
                    cart.Add(new CartItemModel(product));
                else
                    existingItem.Quantity++;

                // Lưu lại giỏ hàng vào session
                HttpContext.Session.SetJson("Cart", cart);

                // ✅ Tính tổng số lượng và lưu lại vào session để hiển thị ở header
                int totalQuantity = cart.Sum(c => c.Quantity);
                HttpContext.Session.SetInt32("CartCount", totalQuantity);

                return Json(new
                {
                    success = true,
                    message = "✅ Thêm sản phẩm vào giỏ hàng thành công!",
                    cartCount = totalQuantity  // ✅ gửi kèm về client để update ngay
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("🔥 Lỗi trong Add(): " + ex.Message);
                return StatusCode(500, new { success = false, message = "🔥 Lỗi máy chủ: " + ex.Message });
            }
        }


        public IActionResult Decrease(int id)
        {
            var cart = HttpContext.Session.GetJson<List<CartItemModel>>("Cart");
            if (cart == null)
            {
                TempData["error"] = "Giỏ hàng trống.";
                return RedirectToAction("Index");
            }

            var cartItem = cart.FirstOrDefault(c => c.ProductId == id);
            if (cartItem == null)
            {
                TempData["error"] = "Không tìm thấy sản phẩm trong giỏ hàng.";
                return RedirectToAction("Index");
            }

            if (cartItem.Quantity > 1)
            {
                cartItem.Quantity--;
            }
            else
            {
                cart.RemoveAll(p => p.ProductId == id);
            }

            if (cart.Count == 0)
                HttpContext.Session.Remove("Cart");
            else
                HttpContext.Session.SetJson("Cart", cart);

            TempData["success"] = "Decrease product quantity successfully!";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Increase(int id)
        {
            var product = await _dataContext.Products.FirstOrDefaultAsync(p => p.Id == id);
            var cart = HttpContext.Session.GetJson<List<CartItemModel>>("Cart");

            if (product == null || cart == null)
            {
                TempData["error"] = "Sản phẩm không tồn tại hoặc giỏ hàng trống.";
                return RedirectToAction("Index");
            }

            var cartItem = cart.FirstOrDefault(c => c.ProductId == id);
            if (cartItem == null)
            {
                TempData["error"] = "Không tìm thấy sản phẩm trong giỏ hàng.";
                return RedirectToAction("Index");
            }

            if (cartItem.Quantity < product.Quantity)
            {
                cartItem.Quantity++;
                TempData["success"] = "Increase product quantity successfully!";
            }
            else
            {
                cartItem.Quantity = product.Quantity;
                TempData["success"] = "Reached maximum available product quantity!";
            }

            HttpContext.Session.SetJson("Cart", cart);
            return RedirectToAction("Index");
        }


        public IActionResult Remove(int id)
        {
            var cart = HttpContext.Session.GetJson<List<CartItemModel>>("Cart");
            if (cart == null)
            {
                TempData["error"] = "Giỏ hàng trống.";
                return RedirectToAction("Index");
            }

            cart.RemoveAll(p => p.ProductId == id);

            if (cart.Count == 0)
                HttpContext.Session.Remove("Cart");
            else
                HttpContext.Session.SetJson("Cart", cart);

            TempData["success"] = "Remove product from cart successfully!";
            return RedirectToAction("Index");
        }

        public IActionResult Clear()
        {
            HttpContext.Session.Remove("Cart");
            TempData["success"] = "Cleared all products from cart successfully!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [Route("Cart/GetShipping")]
        public async Task<IActionResult> GetShipping(ShippingModel shippingModel, string quan, string tinh, string phuong)
        {
            var existingShipping = await _dataContext.Shippings
                .FirstOrDefaultAsync(x => x.City == tinh && x.District == quan && x.Ward == phuong);

            decimal shippingPrice = existingShipping?.Price ?? 50000; // mặc định 50k nếu không tìm thấy
            var shippingPriceJson = JsonConvert.SerializeObject(shippingPrice);

            try
            {
                var cookieOptions = new CookieOptions
                {
                    HttpOnly = true,
                    Expires = DateTimeOffset.UtcNow.AddMinutes(30),
                    Secure = Request.IsHttps
                };

                Response.Cookies.Append("ShippingPrice", shippingPriceJson, cookieOptions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding shipping price cookie: {ex.Message}");
            }

            return Json(new { shippingPrice });
        }

        [HttpPost]
        [Route("Cart/RemoveShippingCookie")]
        public IActionResult RemoveShippingCookie()
        {
            Response.Cookies.Delete("ShippingPrice");
            return Json(new { success = true });
        }
    }
}
