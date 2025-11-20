using System.Text.Json;
using Microsoft.AspNetCore.Http;
using ProductCrudApp.Models;

namespace ProductCrudApp.Services
{
    public interface ICartService
    {
        List<CartItem> Get();
        void Add(CartItem item, int qty);
        void SetQty(int productId, int qty);
        void Remove(int productId);
        void Clear();
        decimal Total();
        int Count();
    }

    public class CartService(IHttpContextAccessor accessor) : ICartService
    {
        private const string Key = "CART_V1";
        private readonly ISession _session = accessor.HttpContext!.Session;

        public List<CartItem> Get()
        {
            var json = _session.GetString(Key);
            return string.IsNullOrEmpty(json) ? new() : (JsonSerializer.Deserialize<List<CartItem>>(json) ?? new());
        }

        private void Save(List<CartItem> items) => _session.SetString(Key, JsonSerializer.Serialize(items));

        public void Add(CartItem item, int qty)
        {
            var items = Get();
            var existing = items.FirstOrDefault(x => x.ProductId == item.ProductId);
            if (existing == null) items.Add(new CartItem { ProductId = item.ProductId, Name = item.Name, Price = item.Price, Quantity = qty });
            else existing.Quantity += qty;
            Save(items);
        }

        public void SetQty(int productId, int qty)
        {
            var items = Get();
            var row = items.FirstOrDefault(x => x.ProductId == productId);
            if (row != null)
            {
                if (qty <= 0) items.Remove(row); else row.Quantity = qty;
                Save(items);
            }
        }

        public void Remove(int productId)
        {
            var items = Get();
            items.RemoveAll(x => x.ProductId == productId);
            Save(items);
        }

        public void Clear() => Save(new List<CartItem>());

        public decimal Total() => Get().Sum(x => x.Price * x.Quantity);
        public int Count() => Get().Sum(x => x.Quantity);

        
    }
}
