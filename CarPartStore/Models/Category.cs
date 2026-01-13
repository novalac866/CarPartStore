using CarPartStore.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CarPartsStore.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم الفئة مطلوب")]
        [Display(Name = "اسم الفئة بالعربي")]
        public string NameAr { get; set; }

        [Required(ErrorMessage = "Category name is required")]
        [Display(Name = "Category Name (English)")]
        public string NameEn { get; set; }

        [Display(Name = "الوصف")]
        public string? Description { get; set; }

        [Display(Name = "الفئة الرئيسية")]
        public int? ParentId { get; set; }  // ⬅️ هذا مهم: يجب أن يكون nullable

        // Navigation properties
        public virtual ICollection<Product> Products { get; set; }

        [ForeignKey("ParentId")]
        public virtual Category Parent { get; set; }

        public virtual ICollection<Category> Children { get; set; }
    }
}