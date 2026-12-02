using SmartInventory.Models;
using SmartInventory.ViewModels;

namespace SmartInventory.Common;

/// <summary>
/// Central GST + loyalty calculation engine for the billing screen.
/// Selling prices are GST-EXCLUSIVE. The bill-level discount is distributed
/// proportionally across all lines before tax is calculated, so that the
/// totals always satisfy:  GrandTotal = TaxableAmount + CGST + SGST.
/// </summary>
public static class CartCalculator
{
    /// <summary>Recompute every derived amount of the cart after qty/discount changes.</summary>
    public static void Recalculate(BillingViewModel cart)
    {
        decimal subTotal = 0m;
        foreach (var item in cart.Items)
        {
            item.LineSubTotal = decimal.Round(item.UnitPrice * item.Quantity, 2);
            subTotal += item.LineSubTotal;
        }

        cart.SubTotal = decimal.Round(subTotal, 2);

        // Cap the discount at the subtotal. DiscountApplied = final discount used
        // (entered discount + redeemed loyalty value, set by the controller).
        var discount = Math.Clamp(cart.DiscountAmount, 0m, cart.SubTotal);
        cart.DiscountApplied = decimal.Round(discount, 2);
        var discountRatio = cart.SubTotal > 0 ? cart.DiscountApplied / cart.SubTotal : 0m;

        decimal taxable = 0m, cgst = 0m, sgst = 0m;
        foreach (var item in cart.Items)
        {
            item.LineTaxable = decimal.Round(item.LineSubTotal * (1 - discountRatio), 2);
            item.CGSTAmount = decimal.Round(item.LineTaxable * item.GSTPercentage / 200m, 2);
            item.SGSTAmount = item.CGSTAmount; // intra-state sale: CGST == SGST
            item.LineTotal = decimal.Round(item.LineTaxable + item.CGSTAmount + item.SGSTAmount, 2);

            taxable += item.LineTaxable;
            cgst += item.CGSTAmount;
            sgst += item.SGSTAmount;
        }

        cart.TaxableAmount = decimal.Round(taxable, 2);
        cart.CGSTAmount = decimal.Round(cgst, 2);
        cart.SGSTAmount = decimal.Round(sgst, 2);
        cart.GrandTotal = decimal.Round(cart.TaxableAmount + cart.CGSTAmount + cart.SGSTAmount, 2);

        // Loyalty: points earned on the final amount (1 point per Rs.100 by default).
        var perHundred = SD.App("PointsPerHundredRupees", 1);
        cart.PointsEarned = (int)(cart.GrandTotal / 100m) * perHundred;
    }

    /// <summary>Maximum rupees that may be settled with loyalty points for this bill.</summary>
    public static decimal MaxRedeemValue(BillingViewModel cart)
    {
        var maxPercent = SD.App("MaxRedeemPercent", 20);
        return decimal.Round(cart.GrandTotal * maxPercent / 100m, 2);
    }
}
