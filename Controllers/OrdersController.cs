using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductCrudApp.Services;
using ProductCrudApp.Data;
using ProductCrudApp.Models;


namespace ProductCrudApp.Controllers
{
    public class OrdersController(AppDbContext db, ICartService cart) : Controller
    {
        private readonly AppDbContext _db = db;
        private readonly ICartService _cart = cart;

        // GET: /Orders/Checkout
        public IActionResult Checkout()
        {
            var items = _cart.Get();
            if (items.Count == 0) return RedirectToAction("Index", "Cart");
            ViewBag.Total = _cart.Total();
            return View(new Order());
        }

        // POST: /Orders/PlaceOrder
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(Order form)
        {
            var items = _cart.Get();
            if (items.Count == 0)
            {
                ModelState.AddModelError("", "Cart is empty.");
                return View("Checkout", form);
            }
            if (!ModelState.IsValid)
            {
                ViewBag.Total = _cart.Total();
                return View("Checkout", form);
            }

            // Validate stock
            var productIds = items.Select(i => i.ProductId).ToList();
            var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();

            foreach (var row in items)
            {
                var prod = products.First(p => p.Id == row.ProductId);
                if (row.Quantity > prod.Stock)
                {
                    ModelState.AddModelError("", $"Not enough stock for '{prod.Name}'. In stock: {prod.Stock}");
                    ViewBag.Total = _cart.Total();
                    return View("Checkout", form);
                }
            }

            var order = new Order
            {
                CustomerName = form.CustomerName,
                Phone = form.Phone,
                Address = form.Address,
                CreatedAt = DateTime.UtcNow,
                GrandTotal = items.Sum(x => x.Price * x.Quantity),
                Items = items.Select(x => new OrderItem
                {
                    ProductId = x.ProductId,
                    Quantity = x.Quantity,
                    UnitPrice = x.Price
                }).ToList()
            };

            // Reduce stock
            foreach (var row in items)
            {
                var prod = products.First(p => p.Id == row.ProductId);
                prod.Stock -= row.Quantity;
                _db.Products.Update(prod);
            }

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            _cart.Clear();
            return RedirectToAction(nameof(Success), new { id = order.Id });
        }

        // GET: /Orders/Success/123
        public async Task<IActionResult> Success(int id)
        {
            var order = await _db.Orders
                .Include(o => o.Items).ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            return View(order);
        }
    }
}
