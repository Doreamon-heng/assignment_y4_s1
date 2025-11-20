using Microsoft.AspNetCore.Mvc;
using ProductCrudApp.Data;
using ProductCrudApp.Services;

namespace ProductCrudApp.Controllers
{
    public class CartController(AppDbContext db, ICartService cart) : Controller
    {
        private readonly AppDbContext _db = db;
        private readonly ICartService _cart = cart;

        public IActionResult Index()
        {
            var rows = _cart.Get();
            ViewBag.Total = _cart.Total();
            return View(rows);
        }

        [HttpPost]
        public IActionResult SetQty(int productId, int qty)
        {
            _cart.SetQty(productId, qty);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Remove(int productId)
        {
            _cart.Remove(productId);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Clear()
        {
            _cart.Clear();
            return RedirectToAction(nameof(Index));
        }
    }
}
