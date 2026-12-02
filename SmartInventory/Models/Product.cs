using System.ComponentModel.DataAnnotations;

namespace SmartInventory.Models;

public class Product
{
    public int ProductId { get; set; }

    [Required, StringLength(30)]
    [Display(Name = "SKU Code")]
    public string SKU { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Product Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    public string? CategoryName { get; set; }

    [Display(Name = "Supplier")]
    public int? SupplierId { get; set; }

    public string? SupplierName { get; set; }

    [Range(0, 999999)]
    [Display(Name = "Cost Price")]
    public decimal CostPrice { get; set; }

    [Range(0, 999999)]
    [Display(Name = "Selling Price (excl. GST)")]
    public decimal SellingPrice { get; set; }

    [Range(0, 28)]
    [Display(Name = "GST %")]
    public decimal GSTPercentage { get; set; } = 18;

    [Display(Name = "Stock Qty")]
    public int StockQty { get; set; }

    [Range(0, 10000)]
    [Display(Name = "Reorder Level")]
    public int ReorderLevel { get; set; } = 10;

    [StringLength(20)]
    [Display(Name = "Unit")]
    public string Unit { get; set; } = "Pcs";

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedOn { get; set; }

    public bool IsLowStock => StockQty <= ReorderLevel;
}
