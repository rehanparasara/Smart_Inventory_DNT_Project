using System.ComponentModel.DataAnnotations;

namespace SmartInventory.Models;

public class Invoice
{
    public int InvoiceId { get; set; }

    [StringLength(20)]
    public string InvoiceNo { get; set; } = string.Empty;

    [Display(Name = "Customer")]
    public int? CustomerId { get; set; }          // null => walk-in customer

    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }

    public int UserId { get; set; }               // cashier who billed

    [Display(Name = "Billed By")]
    public string? BilledByName { get; set; }

    public DateTime InvoiceDate { get; set; }

    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CGSTAmount { get; set; }
    public decimal SGSTAmount { get; set; }
    public decimal GrandTotal { get; set; }

    [StringLength(20)]
    [Display(Name = "Payment Mode")]
    public string PaymentMode { get; set; } = "Cash";

    [Display(Name = "Points Earned")]
    public int LoyaltyPointsEarned { get; set; }
    [Display(Name = "Points Redeemed")]
    public int LoyaltyPointsRedeemed { get; set; }

    [StringLength(255)]
    public string? Notes { get; set; }

    public List<InvoiceItem> Items { get; set; } = new();
}
