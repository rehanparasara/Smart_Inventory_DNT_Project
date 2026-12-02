using System.ComponentModel.DataAnnotations;

namespace SmartInventory.Models;

public class InvoiceItem
{
    public int InvoiceItemId { get; set; }
    public int InvoiceId { get; set; }
    public int ProductId { get; set; }

    /// <summary>Snapshot of the product name at billing time.</summary>
    [StringLength(150)]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(30)]
    public string SKU { get; set; } = string.Empty;

    [Range(1, 10000)]
    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
    public decimal GSTPercentage { get; set; }
    public decimal LineSubTotal { get; set; }
    public decimal LineTaxable { get; set; }
    public decimal CGSTAmount { get; set; }
    public decimal SGSTAmount { get; set; }
    public decimal LineTotal { get; set; }
}
