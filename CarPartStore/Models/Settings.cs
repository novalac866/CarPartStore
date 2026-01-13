
namespace CarPartStore.Models
{
    public class Settings
    {
        public int Id { get; set; }
        public string AdminUsername { get; set; }
        public string PasswordHash { get; set; }
        public string WhatsAppNumber { get; set; }
        public string StoreEmail { get; set; }
        public string StoreAddress { get; set; }
    }
}
