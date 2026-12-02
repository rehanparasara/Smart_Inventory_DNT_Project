// Smart Inventory & Billing System — small shared enhancements.
// Bootstrap and Chart.js come from the layout; most interactivity
// uses plain form posts (PRG pattern) so this file stays intentionally light.

document.addEventListener('DOMContentLoaded', function () {
    // Auto-dismiss success alerts after 4 seconds.
    document.querySelectorAll('.alert-success').forEach(function (alertEl) {
        setTimeout(function () {
            bootstrap.Alert.getOrCreateInstance(alertEl).close();
        }, 4000);
    });

    // Auto-select text in the SKU scanner box so a scan replaces the last code.
    var skuInput = document.querySelector('input[name="sku"]');
    if (skuInput) skuInput.addEventListener('focus', function () { skuInput.select(); });
});
