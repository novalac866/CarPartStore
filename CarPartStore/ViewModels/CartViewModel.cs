using CarPartsStore.Models;

namespace CarPartsStore.ViewModels
{
    public class CartViewModel
    {
        public List<CartItem> Items { get; set; }
        public int TotalItems => Items?.Sum(i => i.Quantity) ?? 0;
        public string PhoneNumber { get; set; }
    }
}