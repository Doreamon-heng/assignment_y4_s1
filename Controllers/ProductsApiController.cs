using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductCrudApp.Data;
using ProductCrudApp.Models;
using ProductCrudApp.Services;

[Route("api/[controller]")]
[ApiController]
public class ProductsApiController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICartService _cart;

    public ProductsApiController(AppDbContext context, ICartService cart)
    {
        _context = context;
        _cart = cart;
    }

    // GET: api/products
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? q)
    {
        var query = _context.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(p => p.Name.Contains(q) || (p.Category != null && p.Category.Contains(q)));

        var products = await query.OrderByDescending(p => p.Id).ToListAsync();
        return Ok(products);
    }

    // GET: api/products/5
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null) return NotFound();
        return Ok(product);
    }

    // POST: api/products/addtocart
    [HttpPost("addtocart")]
    public async Task<IActionResult> AddToCart([FromBody] CartRequest request)
    {
        var product = await _context.Products.FindAsync(request.ProductId);
        if (product == null) return NotFound();
        if (request.Quantity <= 0) request.Quantity = 1;

        _cart.Add(new CartItem
        {
            ProductId = product.Id, 
            Name = product.Name,
            Price = product.Price
        }, request.Quantity);

        return Ok(new { message = "Added to cart" });
    }

    public class CartRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
    }
}
