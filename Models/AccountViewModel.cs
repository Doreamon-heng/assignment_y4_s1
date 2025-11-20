using System.Collections.Generic;

namespace ProductCrudApp.Models
{
    public class AccountViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = "Guest User";
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? AvatarUrl { get; set; }
        public List<Order> RecentOrders { get; set; } = new List<Order>();
    }
}
