using System.ComponentModel.DataAnnotations;

namespace SmartInventory.Models;

public class Customer
{
    public int CustomerId { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Phone, Required, StringLength(15)]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }

    [StringLength(255)]
    public string? Address { get; set; }

    [Display(Name = "Loyalty Points")]
    public int LoyaltyPoints { get; set; }

    public DateTime CreatedOn { get; set; }
}
