using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductCrudApp.Data;
using ProductCrudApp.Models;
using ProductCrudApp.Services;  // សំខាន់

namespace ProductCrudApp.Controllers
{
    public class ProductsController(AppDbContext context) : Controller
    {
        private readonly AppDbContext _context = context;

        // GET: /Products
        public async Task<IActionResult> Index(string? q, string? category)
        {
            var query = _context.Products.AsQueryable();
            
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(p => p.Name.Contains(q) || (p.Category != null && p.Category.Contains(q)));
            
            if (!string.IsNullOrWhiteSpace(category))
                query = query.Where(p => p.Category == category);

            var items = await query
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            // Get all unique categories for filter display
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

        // GET: /Products/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        // GET: /Products/Create
        public IActionResult Create() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, IFormFile? productImageFile)
        {
            if (!ModelState.IsValid) return View(product);

            // Handle image upload (optional)
            if (productImageFile != null && productImageFile.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(productImageFile.FileName)}";
                var savePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "ProductImages", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                using (var stream = System.IO.File.Create(savePath))
                {
                    await productImageFile.CopyToAsync(stream);
                }
                product.ProductImage = $"/ProductImages/{fileName}";
            }

            _context.Add(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }


        // GET: /Products/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost, ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(int id, Product product, IFormFile? productImageFile)
{
    if (id != product.Id) return BadRequest();
    if (!ModelState.IsValid) return View(product);

    var dbProduct = await _context.Products.FindAsync(id);
    if (dbProduct == null) return NotFound();

    // update simple fields
    dbProduct.Name = product.Name;
    dbProduct.Category = product.Category;
    dbProduct.Price = product.Price;
    dbProduct.Stock = product.Stock;

    // new image?
    if (productImageFile != null && productImageFile.Length > 0)
    {
        // (optional) delete old file
        if (!string.IsNullOrEmpty(dbProduct.ProductImage))
        {
            var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", dbProduct.ProductImage.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
        }

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(productImageFile.FileName)}";
        var savePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "ProductImages", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
        using (var stream = System.IO.File.Create(savePath))
        {
            await productImageFile.CopyToAsync(stream);
        }
        dbProduct.ProductImage = $"/ProductImages/{fileName}";
    }

    await _context.SaveChangesAsync();
    return RedirectToAction(nameof(Index));
}


        // GET: /Products/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        // POST: /Products/Delete/5
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /Products/AddToCart/5?qty=1
        [HttpPost]
        public async Task<IActionResult> AddToCart([FromServices] ICartService cart, int id, int qty = 1)
        {
            var p = await _context.Products.FindAsync(id);
            if (p == null) return NotFound();
            if (qty <= 0) qty = 1;

            cart.Add(new ProductCrudApp.Models.CartItem {
                ProductId = p.Id, Name = p.Name, Price = p.Price
            }, qty);

            return RedirectToAction("Index", "Cart");
        }


    }
}
        