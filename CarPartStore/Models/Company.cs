namespace CarPartStore.Models
{
    public class Company
    {
        public int Id { get; set; }
        public string NameAr { get; set; }
        public string NameEn { get; set; }
        public List<CarModel> CarModels { get; set; } = new List<CarModel>();
    }
}
