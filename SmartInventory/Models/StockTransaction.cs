using System.ComponentModel.DataAnnotations;

namespace SmartInventory.Models;

public class StockTransaction
{
    public int StockTxnId { get; set; }

    public int ProductId { get; set; }

    public string? ProductName { get; set; }
    public string? SKU { get; set; }

    /// <summary>"IN" (purchase), "OUT" (sale), "ADJUST" (manual correction).</summary>
    [StringLength(10)]
    public string TxnType { get; set; } = "IN";

    public int Quantity { get; set; }

    [StringLength(30)]
    [Display(Name = "Reference No")]
    public string? ReferenceNo { get; set; }

    [StringLength(200)]
    public string? Remarks { get; set; }

    public DateTime TxnDate { get; set; }

    public string? UserName { get; set; }
}
