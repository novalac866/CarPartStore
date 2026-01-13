using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace CarPartsStore.ViewModels
{
    public class ProductViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم المنتج مطلوب")]
        public string NameAr { get; set; }

        [Required(ErrorMessage = "Product name is required")]
        public string NameEn { get; set; }

        [Required(ErrorMessage = "رقم القطعة مطلوب")]
        public string PartNumber { get; set; }

        public string DescriptionAr { get; set; }
        public string DescriptionEn { get; set; }

        [Required(ErrorMessage = "التصنيف مطلوب")]
        [Display(Name = "الفئة")]
        public int CategoryId { get; set; }

        public string CategoryNameAr { get; set; }
        public string CategoryNameEn { get; set; }

        // أضف هذه الخصائص
        [Display(Name = "موديل السيارة")]
        public int? CarModelId { get; set; }

        [Display(Name = "الشركة المصنعة")]
        public int? CompanyId { get; set; }

        // خاصية ملف الصورة
        public IFormFile ImageFile { get; set; }

        public string ImageUrl { get; set; }
        public DateTime CreatedDate { get; set; }

        // خصائص للعرض فقط
        public string CarModelNameAr { get; set; }
        public string CarModelNameEn { get; set; }
        public string CompanyNameAr { get; set; }
        public string CompanyNameEn { get; set; }

        // قوائم للاختيار
        public List<SelectListItem> Categories { get; set; }
        public List<SelectListItem> Companies { get; set; }
        public List<SelectListItem> CarModels { get; set; }
    }
}