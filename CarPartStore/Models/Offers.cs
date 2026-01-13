using System.ComponentModel.DataAnnotations;

namespace CarPartStore.Models
{
    public class Offers
    {
        [Key]
        public int Id { get; set; }              // رقم العرض
        public int ProductId { get; set; }       // معرّف المنتج
        public DateTime AddedAt { get; set; }    // وقت الإضافة
        public DateTime ExpireAt { get; set; }   // انتهاء العرض
        public decimal DiscountPercent { get; set; } // نسبة الخصم

        // علاقة مع جدول المنتجات
        public virtual Product Product { get; set; }
    }
}
