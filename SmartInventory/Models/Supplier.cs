using System.ComponentModel.DataAnnotations;

namespace SmartInventory.Models;

public class Supplier
{
    public int SupplierId { get; set; }

    [Required, StringLength(150)]
    [Display(Name = "Supplier Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Contact Person")]
    public string? ContactPerson { get; set; }

    [Phone, StringLength(15)]
    public string? Phone { get; set; }

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }

    [StringLength(255)]
    public string? Address { get; set; }

    [StringLength(15)]
    [Display(Name = "GSTIN")]
    public string? GSTIN { get; set; }
}
