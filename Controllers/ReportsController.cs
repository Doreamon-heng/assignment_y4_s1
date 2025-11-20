using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductCrudApp.Data;

namespace ProductCrudApp.Controllers
{
    public class ReportsController(AppDbContext db) : Controller
    {
        private readonly AppDbContext _db = db;

        // GET: /Reports/Daily?date=2025-10-12
        public async Task<IActionResult> Daily(DateTime? date)
        {
            var target = (date ?? DateTime.UtcNow).Date;
            var next = target.AddDays(1);

            var orders = await _db.Orders
                .Where(o => o.CreatedAt >= target && o.CreatedAt < next)
                .Include(o => o.Items).ThenInclude(i => i.Product)
                .OrderByDescending(o => o.Id)
                .ToListAsync();

            var totalRevenue = orders.Sum(o => o.GrandTotal);
            var totalOrders  = orders.Count;
            var totalQty     = orders.SelectMany(o => o.Items).Sum(i => i.Quantity);

            ViewBag.Date = target.ToString("yyyy-MM-dd");
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.TotalQty = totalQty;
            ViewBag.ActiveMenu = "reports";


            return View(orders);
        }
    }
}
