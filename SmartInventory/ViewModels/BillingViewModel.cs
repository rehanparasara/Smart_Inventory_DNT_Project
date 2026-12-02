using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SmartInventory.Models;

namespace SmartInventory.ViewModels;

/// <summary>
/// View model for the POS / Billing screen. The cart itself is stored in the
/// user session as List&lt;CartItem&gt;; this model adds the checkout fields.
/// </summary>
public class BillingViewModel
{
    public List<CartItem> Items { get; set; } = new();

    // ----- Checkout inputs ----------------------------------------------------
    [Display(Name = "Customer")]
    public int? CustomerId { get; set; }              // null => walk-in

    [Range(0, 999999)]
    [Display(Name = "Discount (Rs.)")]
    public decimal DiscountAmount { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Redeem Points")]
    public int PointsToRedeem { get; set; }

    [Required]
    [Display(Name = "Payment Mode")]
    public string PaymentMode { get; set; } = "Cash";

    [StringLength(255)]
    public string? Notes { get; set; }

    // ----- Computed totals (CartCalculator.Recalculate) ------------------------
    public decimal SubTotal { get; set; }
    public decimal DiscountApplied { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal CGSTAmount { get; set; }
    public decimal SGSTAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public int PointsEarned { get; set; }

    // ----- Lookups for the page -----------------------------------------------
    public List<SelectListItem> CustomerOptions { get; set; } = new();
    public List<Product> QuickProducts { get; set; } = new();
    public int? AvailablePoints { get; set; }
}

/// <summary>One line of the billing cart (kept in session).</summary>
public class CartItem
{
    public int ProductId { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "Pcs";

    [Range(1, 10000)]
    public int Quantity { get; set; } = 1;

    public decimal UnitPrice { get; set; }
    public decimal GSTPercentage { get; set; }
    public int StockQty { get; set; }

    // Recomputed by CartCalculator on every change
    public decimal LineSubTotal { get; set; }
    public decimal LineTaxable { get; set; }
    public decimal CGSTAmount { get; set; }
    public decimal SGSTAmount { get; set; }
    public decimal LineTotal { get; set; }
}
