using System.ComponentModel.DataAnnotations;

namespace SmartInventory.Models;

public class Category
{
    public int CategoryId { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Description { get; set; }

    [Display(Name = "Products")]
    public int ProductCount { get; set; }
}
