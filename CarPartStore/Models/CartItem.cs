namespace CarPartsStore.Models
{
    public class CartItem
    {
        public int ProductId { get; set; }
        public string PartNumber { get; set; }
        public string NameAr { get; set; }
        public string NameEn { get; set; }
        public int Quantity { get; set; }
        public DateTime AddedDate { get; set; }
    }
}