using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductCrudApp.Data;
using ProductCrudApp.Models;

namespace ProductCrudApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AccountController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: /Account
        public async Task<IActionResult> Index()
        {
            // Load or create default user (using first user, or create guest)
            var user = await _context.UserProfiles.FirstOrDefaultAsync();
            if (user == null)
            {
                user = new UserProfile
                {
                    Name = "Guest User",
                    Email = "guest@example.com",
                    Phone = null,
                    Address = null,
                    AvatarUrl = null
                };
                _context.UserProfiles.Add(user);
                await _context.SaveChangesAsync();
            }

            // Fetch recent orders (show latest 5)
            var orders = await _context.Orders
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .ToListAsync();

            var model = new AccountViewModel
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Phone = user.Phone,
                Address = user.Address,
                AvatarUrl = user.AvatarUrl,
                RecentOrders = orders
            };

            return View(model);
        }

        // POST: /Account/SaveProfile
        [HttpPost]
        public async Task<IActionResult> SaveProfile(AccountViewModel model, IFormFile? avatarFile)
        {
            var user = await _context.UserProfiles.FindAsync(model.Id);
            if (user == null)
            {
                return NotFound();
            }

            // Update basic fields
            user.Name = model.Name;
            user.Email = model.Email;
            user.Phone = model.Phone;
            user.Address = model.Address;

            // Handle avatar upload
            if (avatarFile != null && avatarFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "avatars");
                Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{user.Id}_{Guid.NewGuid()}{Path.GetExtension(avatarFile.FileName)}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await avatarFile.CopyToAsync(fileStream);
                }

                user.AvatarUrl = $"/images/avatars/{fileName}";
            }

            _context.UserProfiles.Update(user);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Profile updated successfully!";
            return RedirectToAction("Index");
        }
    }
}
