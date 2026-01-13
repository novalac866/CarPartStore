using CarPartsStore.Models;
using System.ComponentModel.DataAnnotations;

namespace CarPartStore.Models
{
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم المنتج مطلوب")]
        [Display(Name = "اسم المنتج بالعربي")]
        public string NameAr { get; set; }

        [Required(ErrorMessage = "Product name is required")]
        [Display(Name = "Product Name (English)")]
        public string NameEn { get; set; }

        [Required]
        [Display(Name = "رقم القطعة")]
        public string PartNumber { get; set; }

        [Display(Name = "الوصف بالعربي")]
        public string DescriptionAr { get; set; }

        [Display(Name = "Description (English)")]
        public string DescriptionEn { get; set; }

        [Required]
        [Display(Name = "الفئة")]
        public int CategoryId { get; set; }

        [Display(Name = "الصورة")]
        public string? ImageUrl { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime? UpdatedDate { get; set; }

        // التعديل هنا: أضف CarModelId
        public Category? Category { get; set; }

        // أضف هذه الخواص الجديدة
        public int? CarModelId { get; set; }
        public CarModel? CarModel { get; set; }
    }
}
