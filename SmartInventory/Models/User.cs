using System.ComponentModel.DataAnnotations;

namespace SmartInventory.Models;

public class User
{
    public int UserId { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }

    [Required]
    public string Role { get; set; } = SD.RoleCashier;   // "Admin" or "Cashier"

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedOn { get; set; }

    // Only loaded from the database, never bound from a form.
    public string? PasswordHash { get; set; }
    public string? Salt { get; set; }
}

public class LoginViewModel
{
    [Required, StringLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    /// <summary>Populated by the controller when login fails (query-string protected).</summary>
    public string? ReturnUrl { get; set; }
}

public class CreateUserViewModel
{
    [Required, StringLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }

    [Required]
    public string Role { get; set; } = SD.RoleCashier;

    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password))]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
