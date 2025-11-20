using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductCrudApp.Data;
using ProductCrudApp.Models;

namespace ProductCrudApp.Controllers
{
    public class AdminDashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AdminDashboardController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: /AdminDashboard
        public async Task<IActionResult> Index()
        {
            var totalProducts = await _context.Products.CountAsync();
            var totalOrders = await _context.Orders.CountAsync();
            var totalRevenue = await _context.Orders.SumAsync(o => o.GrandTotal);
            var lowStockProducts = await _context.Products.Where(p => p.Stock < 5).CountAsync();

            ViewBag.TotalProducts = totalProducts;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.LowStockProducts = lowStockProducts;

            // Recent orders
            var recentOrders = await _context.Orders
                .Include(o => o.Items).ThenInclude(i => i.Product)
                .OrderByDescending(o => o.Id)
                .Take(5)
                .ToListAsync();

            ViewBag.RecentOrders = recentOrders;
            return View();
        }

        // GET: /AdminDashboard/Products
        public async Task<IActionResult> Products(string? q, string? category)
        {
            var query = _context.Products.AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(p => p.Name.Contains(q) || (p.Category != null && p.Category.Contains(q)));

            if (!string.IsNullOrWhiteSpace(category))
                query = query.Where(p => p.Category == category);

            var items = await query
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            var categories = await _context.Products
                .Where(p => p.Category != null)
                .Select(p => p.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            ViewBag.Q = q;
            ViewBag.SelectedCategory = category;
            ViewBag.Categories = categories;
            return View(items);
        }

        // GET: /AdminDashboard/CreateProduct
        public IActionResult CreateProduct()
        {
            return View();
        }

        // POST: /AdminDashboard/CreateProduct
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(Product product, IFormFile? productImageFile)
        {
            if (!ModelState.IsValid)
                return View(product);

            // Handle image upload
            if (productImageFile != null && productImageFile.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(productImageFile.FileName)}";
                var savePath = Path.Combine(_webHostEnvironment.WebRootPath, "ProductImages", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                using (var stream = System.IO.File.Create(savePath))
                {
                    await productImageFile.CopyToAsync(stream);
                }
                product.ProductImage = $"/ProductImages/{fileName}";
            }

            _context.Add(product);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Product created successfully!";
            return RedirectToAction(nameof(Products));
        }

        // GET: /AdminDashboard/EditProduct/5
        public async Task<IActionResult> EditProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();
            return View(product);
        }

        // POST: /AdminDashboard/EditProduct/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(int id, Product product, IFormFile? productImageFile)
        {
            if (id != product.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(product);

            var dbProduct = await _context.Products.FindAsync(id);
            if (dbProduct == null)
                return NotFound();

            // Update fields
            dbProduct.Name = product.Name;
            dbProduct.Category = product.Category;
            dbProduct.Price = product.Price;
            dbProduct.Stock = product.Stock;

            // Handle new image if uploaded
            if (productImageFile != null && productImageFile.Length > 0)
            {
                // Delete old image if exists
                if (!string.IsNullOrEmpty(dbProduct.ProductImage))
                {
                    var oldPath = Path.Combine(_webHostEnvironment.WebRootPath, dbProduct.ProductImage.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(productImageFile.FileName)}";
                var savePath = Path.Combine(_webHostEnvironment.WebRootPath, "ProductImages", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                using (var stream = System.IO.File.Create(savePath))
                {
                    await productImageFile.CopyToAsync(stream);
                }
                dbProduct.ProductImage = $"/ProductImages/{fileName}";
            }

            _context.Update(dbProduct);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Product updated successfully!";
            return RedirectToAction(nameof(Products));
        }

        // GET: /AdminDashboard/DeleteProduct/5
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();
            return View(product);
        }

        // POST: /AdminDashboard/DeleteProduct/5
        [HttpPost, ActionName("DeleteProduct"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProductConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            // Delete product image if exists
            if (!string.IsNullOrEmpty(product.ProductImage))
            {
                var imagePath = Path.Combine(_webHostEnvironment.WebRootPath, product.ProductImage.TrimStart('/'));
                if (System.IO.File.Exists(imagePath))
                    System.IO.File.Delete(imagePath);
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Product deleted successfully!";
            return RedirectToAction(nameof(Products));
        }

        // GET: /AdminDashboard/Reports
        public async Task<IActionResult> Reports(DateTime? fromDate, DateTime? toDate)
        {
            var from = fromDate?.Date ?? DateTime.UtcNow.AddDays(-30).Date;
            var to = toDate?.Date.AddDays(1) ?? DateTime.UtcNow.AddDays(1).Date;

            var orders = await _context.Orders
                .Where(o => o.CreatedAt >= from && o.CreatedAt < to)
                .Include(o => o.Items).ThenInclude(i => i.Product)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            var totalRevenue = orders.Sum(o => o.GrandTotal);
            var totalOrders = orders.Count;
            var totalQty = orders.SelectMany(o => o.Items).Sum(i => i.Quantity);
            var avgOrderValue = totalOrders > 0 ? totalRevenue / totalOrders : 0;

            // Daily breakdown
            var dailyData = orders
                .GroupBy(o => o.CreatedAt.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Revenue = g.Sum(o => o.GrandTotal),
                    Orders = g.Count(),
                    Items = g.SelectMany(o => o.Items).Sum(i => i.Quantity)
                })
                .OrderBy(x => x.Date)
                .ToList();

            ViewBag.FromDate = from.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.TotalQty = totalQty;
            ViewBag.AvgOrderValue = avgOrderValue;
            ViewBag.DailyData = dailyData;
            ViewBag.AdminEmail = User?.Identity?.IsAuthenticated == true
     ? User.Identity.Name  // this is usually the logged-in user's email or username
     : "Admin";            // fallback if not logged in
                           // or get from logged-in user

            return View(orders);
        }

        // GET: /AdminDashboard/AdminUsers
        public async Task<IActionResult> AdminUsers()
        {
            var users = await _context.UserProfiles
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View(users);
        }

        // GET: /AdminDashboard/RegisterAdmin
        public IActionResult RegisterAdmin()
        {
            return View();
        }

        // POST: /AdminDashboard/RegisterAdmin
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterAdmin(UserProfile userProfile, IFormFile? avatarFile)
        {
            if (!ModelState.IsValid)
                return View(userProfile);

            // Check if email already exists
            if (await _context.UserProfiles.AnyAsync(u => u.Email == userProfile.Email))
            {
                ModelState.AddModelError("Email", "This email is already registered.");
                return View(userProfile);
            }

            // Handle avatar upload
            if (avatarFile != null && avatarFile.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(avatarFile.FileName)}";
                var savePath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "avatars", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                using (var stream = System.IO.File.Create(savePath))
                {
                    await avatarFile.CopyToAsync(stream);
                }
                userProfile.AvatarUrl = $"/images/avatars/{fileName}";
            }

            userProfile.CreatedAt = DateTime.UtcNow;
            _context.Add(userProfile);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Admin user registered successfully!";
            return RedirectToAction(nameof(AdminUsers));
        }

        // GET: /AdminDashboard/EditAdminUser/5
        public async Task<IActionResult> EditAdminUser(int id)
        {
            var user = await _context.UserProfiles.FindAsync(id);
            if (user == null)
                return NotFound();
            return View(user);
        }

        // POST: /AdminDashboard/EditAdminUser/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAdminUser(int id, UserProfile userProfile, IFormFile? avatarFile)
        {
            if (id != userProfile.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(userProfile);

            var dbUser = await _context.UserProfiles.FindAsync(id);
            if (dbUser == null)
                return NotFound();

            // Check if email changed and is unique
            if (dbUser.Email != userProfile.Email)
            {
                if (await _context.UserProfiles.AnyAsync(u => u.Email == userProfile.Email))
                {
                    ModelState.AddModelError("Email", "This email is already registered.");
                    return View(userProfile);
                }
            }

            dbUser.Name = userProfile.Name;
            dbUser.Email = userProfile.Email;
            dbUser.Phone = userProfile.Phone;
            dbUser.Address = userProfile.Address;

            // Handle avatar update
            if (avatarFile != null && avatarFile.Length > 0)
            {
                if (!string.IsNullOrEmpty(dbUser.AvatarUrl))
                {
                    var oldPath = Path.Combine(_webHostEnvironment.WebRootPath, dbUser.AvatarUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(avatarFile.FileName)}";
                var savePath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "avatars", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                using (var stream = System.IO.File.Create(savePath))
                {
                    await avatarFile.CopyToAsync(stream);
                }
                dbUser.AvatarUrl = $"/images/avatars/{fileName}";
            }

            _context.Update(dbUser);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Admin user updated successfully!";
            return RedirectToAction(nameof(AdminUsers));
        }

        // GET: /AdminDashboard/DeleteAdminUser/5
        public async Task<IActionResult> DeleteAdminUser(int id)
        {
            var user = await _context.UserProfiles.FindAsync(id);
            if (user == null)
                return NotFound();
            return View(user);
        }

        // POST: /AdminDashboard/DeleteAdminUser/5
        [HttpPost, ActionName("DeleteAdminUser"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAdminUserConfirmed(int id)
        {
            var user = await _context.UserProfiles.FindAsync(id);
            if (user == null)
                return NotFound();

            // Delete avatar if exists
            if (!string.IsNullOrEmpty(user.AvatarUrl))
            {
                var imagePath = Path.Combine(_webHostEnvironment.WebRootPath, user.AvatarUrl.TrimStart('/'));
                if (System.IO.File.Exists(imagePath))
                    System.IO.File.Delete(imagePath);
            }

            _context.UserProfiles.Remove(user);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Admin user deleted successfully!";
            return RedirectToAction(nameof(AdminUsers));
        }
    }
}
