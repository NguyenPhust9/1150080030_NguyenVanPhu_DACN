using System.ComponentModel.DataAnnotations;

using System.ComponentModel.DataAnnotations;
namespace Cosmetics.Models
{
    public class CategoryModel
    {
        [Key]
        public int Id { get; set; }
        [Required(ErrorMessage = "Yêu cầu nhập Tên danh mục")]
        public string Name { get; set; } 
        [Required(ErrorMessage = "Yêu cầu nhập mô tả danh mục")]
        public string Description { get; set; }

        public string? Slug { get; set;}

        public int Status {get; set; }
    }
}
