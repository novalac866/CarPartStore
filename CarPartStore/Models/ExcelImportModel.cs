using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CarPartsStore.Models
{
    public class ExcelImportModel
    {
        [Required(ErrorMessage = "الرجاء اختيار ملف")]
        [Display(Name = "ملف Excel")]
        public IFormFile ExcelFile { get; set; }

        [Display(Name = "تجاهل الصف الأول")]
        public bool SkipFirstRow { get; set; } = true;
    }
}