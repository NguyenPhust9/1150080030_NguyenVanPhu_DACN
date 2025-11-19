using Cosmetics.Areas.Admin.Repository;
using Cosmetics.Models;
using Cosmetics.Repository;
using Cosmetics.Services.Momo;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Security.Claims;

namespace Cosmetics.Controllers
{
    [ApiExplorerSettings(IgnoreApi = true)]
    public class CheckoutController : Controller
    {
        private readonly DataContext _dataContext;
        private readonly IEmailSender _emailSender;
        private readonly IMomoService _momoService;

        public CheckoutController(IEmailSender emailSender,DataContext context,IMomoService momoService)
        {
            _dataContext = context;
            //_emailSender = emailSender;
            _momoService = momoService;

        }

        public async Task<IActionResult> Checkout(string OrderId)
        {
            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            if (userEmail == null)
            {
                return RedirectToAction("Login", "Account");
            }
            else
            {

                var ordercode = Guid.NewGuid().ToString();
                var orderItem = new OrderModel();
                orderItem.OrderCode = ordercode;
                var shippingPriceCookie = Request.Cookies["ShippingPrice"];
                decimal shippingPrice = 0;
                var coupon_code = Request.Cookies["CouponTitle"];

                if(shippingPriceCookie != null)
                {
                    var shippingPriceJson = shippingPriceCookie;
                    shippingPrice = JsonConvert.DeserializeObject<decimal>(shippingPriceJson);
                }
                else
                {
                    shippingPrice = 0;
                }
                    orderItem.ShippingCost = shippingPrice;
                orderItem.CouponCode = coupon_code;

                orderItem.UserName = userEmail;
                if(OrderId != null)
                {
                    orderItem.PaymentMethod = OrderId;
                }
                else
                {
                    orderItem.PaymentMethod = "COD";
                }
                orderItem.Status = 1;
                orderItem.CreatedDate = DateTime.UtcNow;
                
                //Nhận coupon code
                var CouponCode = Request.Cookies["CouponTitle"];
                _dataContext.Add(orderItem);
                _dataContext.SaveChanges();
                //tạo order detail
                List<CartItemModel> cartItems = HttpContext.Session.GetJson<List<CartItemModel>>("Cart") ?? new List<CartItemModel>();
                foreach (var cart in cartItems)
                {
                    var orderdetail = new OrderDetails();
                    orderdetail.UserName = userEmail;
                    orderdetail.OrderCode = ordercode;

                    orderdetail.ProductId = cart.ProductId;
                    orderdetail.Price = cart.Price;
                    orderdetail.Quantity = cart.Quantity;
                    //update product quantity
                    var product = await _dataContext.Products.Where(p => p.Id == cart.ProductId).FirstAsync();
                    product.Quantity -= cart.Quantity;
                    product.Sold += cart.Quantity;
                    _dataContext.Update(product);
                    _dataContext.Add(orderdetail);
                    _dataContext.SaveChanges();

                }
                HttpContext.Session.Remove("Cart");
                //Send mail order when success
                var receiver = userEmail;
                var subject = "Đặt hàng thành công";
                var message = "Đặt hàng thành công, trải nghiệm nhé.";

                //await _emailSender.SendEmailAsync(receiver, subject, message);

                TempData["success"] = "Đơn hàng đã được tạo,vui lòng chờ duyệt đơn hàng nhé.";
                return RedirectToAction("History", "Account");
            }
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> PaymentCallBack(MomoInfoModel model)
        {
            var response = _momoService.PaymentExecuteAsync(HttpContext.Request.Query);
            var requestQuery = HttpContext.Request.Query;
            if (requestQuery["resultCode"] != 0)
            {
                var newMomoInsert = new MomoInfoModel
                {
                    OrderId = requestQuery["orderId"],
                    FullName = User.FindFirstValue(ClaimTypes.Email),
                    Amount = decimal.Parse(requestQuery["Amount"]),
                    OrderInfo = requestQuery["orderInfo"],
                    DatePaid = DateTime.UtcNow,   // ← dùng UTC cho PostgreSQL
                };

                _dataContext.Add(newMomoInsert);
                await _dataContext.SaveChangesAsync();
                await Checkout(requestQuery["orderId"]);
            }
            else
            {
                TempData["success"] = "Giao dịch Momo không thành công";
                return RedirectToAction("Index", "Cart");
            }

            //var checkoutResult = await Checkout(requestQuery["orderId"]);
            return View(response);
        }
    }
}