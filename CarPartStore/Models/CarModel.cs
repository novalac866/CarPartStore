namespace CarPartStore.Models
{
    public class CarModel
    {
        public int Id { get; set; }
        public string NameAr { get; set; }
        public string NameEn { get; set; }
        public int CompanyId { get; set; }
        public Company Company { get; set; }
        public List<Product> Products { get; set; } = new List<Product>();
    }
}
