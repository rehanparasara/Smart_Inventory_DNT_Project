using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using SmartInventory.Common;
using SmartInventory.Filters;
using SmartInventory.Repositories;
using SmartInventory.ViewModels;

namespace SmartInventory.Controllers;

/// <summary>
/// The POS / billing screen. The cart lives in the user session and every
/// change round-trips through PRG (Post-Redirect-Get) so a refresh never
/// re-submits a sale. All money maths run server-side in CartCalculator.
/// </summary>
[SessionAuthorize]
public class BillingController : Controller
{
    private readonly ProductRepository _products;
    private readonly CustomerRepository _customers;
    private readonly InvoiceRepository _invoices;

    public BillingController(ProductRepository products, CustomerRepository customers,
        InvoiceRepository invoices)
    {
        _products = products;
        _customers = customers;
        _invoices = invoices;
    }

    // ----- Session cart helpers ------------------------------------------------
    private List<CartItem> Cart
    {
        get => HttpContext.Session.GetObjectFromJson<List<CartItem>>(SD.SessionCart) ?? new();
        set => HttpContext.Session.SetObjectAsJson(SD.SessionCart, value);
    }

    public IActionResult Index()
    {
        var model = new BillingViewModel
        {
            Items = Cart,
            PaymentMode = "Cash",
            CustomerOptions = _customers.Search(null)
                .Select(c => new SelectListItem { Value = c.CustomerId.ToString(), Text = c.Name })
                .ToList(),
            QuickProducts = _products.Search(null).Where(p => p.IsActive).OrderBy(p => p.Name).ToList(),
        };
        CartCalculator.Recalculate(model);   // fill totals + per-line amounts
        ViewBag.CustomersJson = System.Text.Json.JsonSerializer.Serialize(
            _customers.Search(null).Select(c => new { id = c.CustomerId, name = c.Name, points = c.LoyaltyPoints }));
        return View(model);
    }

    // ----- Cart operations (Post-Redirect-Get) ---------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddItem(int productId, int quantity = 1)
    {
        var product = _products.GetById(productId);
        if (product is null || !product.IsActive)
        {
            TempData["error"] = "Product not found.";
            return RedirectToAction(nameof(Index));
        }
        return AddToCart(product, Math.Max(1, quantity));
    }

    /// <summary>SKU quick-billing: type (or scan) a SKU and press Enter.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddBySku(string sku)
    {
        if (string.IsNullOrWhiteSpace(sku))
            return RedirectToAction(nameof(Index));

        var product = _products.GetBySku(sku);
        if (product is null)
        {
            TempData["error"] = $"No active product with SKU '{sku.Trim()}' was found.";
            return RedirectToAction(nameof(Index));
        }
        return AddToCart(product, 1);
    }

    private IActionResult AddToCart(Models.Product product, int quantity)
    {
        if (product.StockQty <= 0)
        {
            TempData["error"] = $"'{product.Name}' is out of stock.";
            return RedirectToAction(nameof(Index));
        }

        var cart = Cart;
        var existing = cart.FirstOrDefault(i => i.ProductId == product.ProductId);
        var newQty = (existing?.Quantity ?? 0) + quantity;

        if (newQty > product.StockQty)
        {
            TempData["error"] = $"Only {product.StockQty} '{product.Name}' left in stock.";
            return RedirectToAction(nameof(Index));
        }

        if (existing is null)
        {
            cart.Add(new CartItem
            {
                ProductId = product.ProductId,
                SKU = product.SKU,
                Name = product.Name,
                Unit = product.Unit,
                UnitPrice = product.SellingPrice,
                GSTPercentage = product.GSTPercentage,
                StockQty = product.StockQty,
                Quantity = newQty,
            });
        }
        else
        {
            existing.Quantity = newQty;
        }

        Cart = cart;
        TempData["success"] = $"'{product.Name}' added to the bill.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateQty(int productId, int delta)
    {
        var cart = Cart;
        var item = cart.FirstOrDefault(i => i.ProductId == productId);
        if (item is null) return RedirectToAction(nameof(Index));

        var newQty = item.Quantity + delta;
        if (newQty <= 0)
        {
            cart.Remove(item);
            TempData["success"] = $"'{item.Name}' removed from the bill.";
        }
        else if (newQty > item.StockQty)
        {
            TempData["error"] = $"Only {item.StockQty} '{item.Name}' available.";
        }
        else
        {
            item.Quantity = newQty;
        }

        Cart = cart;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveItem(int productId)
    {
        var cart = Cart;
        var item = cart.FirstOrDefault(i => i.ProductId == productId);
        if (item is not null)
        {
            cart.Remove(item);
            TempData["success"] = $"'{item.Name}' removed from the bill.";
        }
        Cart = cart;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ClearCart()
    {
        Cart = new List<CartItem>();
        TempData["success"] = "Bill cancelled.";
        return RedirectToAction(nameof(Index));
    }

    // ----- Checkout --------------------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Checkout(BillingViewModel form)
    {
        var cart = Cart;
        if (cart.Count == 0)
        {
            TempData["error"] = "The bill is empty.";
            return RedirectToAction(nameof(Index));
        }

        // ----- 1) Validate loyalty redemption -----
        var pointValue = SD.App("PointValueInRupees", 1);
        var redeemValue = 0m;

        if (form.PointsToRedeem > 0)
        {
            if (form.CustomerId is null)
            {
                TempData["error"] = "Select a registered customer to redeem loyalty points.";
                return RedirectToAction(nameof(Index));
            }
            var customer = _customers.GetById(form.CustomerId.Value);
            if (customer is null || form.PointsToRedeem > customer.LoyaltyPoints)
            {
                TempData["error"] = "Redeem request exceeds the customer's available points.";
                return RedirectToAction(nameof(Index));
            }
            redeemValue = form.PointsToRedeem * pointValue;
        }

        // ----- 2) Totals BEFORE redemption (cap check uses this total) -----
        var vm = new BillingViewModel
        {
            Items = cart,
            CustomerId = form.CustomerId,
            PaymentMode = form.PaymentMode,
            Notes = form.Notes,
            PointsToRedeem = form.PointsToRedeem,
            DiscountAmount = form.DiscountAmount,
        };
        CartCalculator.Recalculate(vm);
        var redeemCap = CartCalculator.MaxRedeemValue(vm);

        if (redeemValue > redeemCap)
        {
            TempData["error"] = $"You can redeem at most {redeemCap:N0} points on this bill (20% cap).";
            return RedirectToAction(nameof(Index));
        }

        // ----- 3) Final totals: bill discount + redeemed rupees -----
        vm.DiscountAmount = form.DiscountAmount + redeemValue;
        CartCalculator.Recalculate(vm);

        // ----- 4) Save atomically; the SP re-validates stock inside a transaction -----
        var userId = HttpContext.Session.GetInt32(SD.SessionUserId) ?? 0;
        try
        {
            var (invoiceId, invoiceNo) = _invoices.SaveInvoice(vm, userId);
            Cart = new List<CartItem>();
            TempData["success"] = $"Invoice {invoiceNo} saved. Stock updated automatically.";
            return RedirectToAction("Details", "Invoices", new { id = invoiceId });
        }
        catch (SqlException ex)
        {
            TempData["error"] = ex.Message;   // friendly message raised by the SP
            return RedirectToAction(nameof(Index));
        }
    }
}
