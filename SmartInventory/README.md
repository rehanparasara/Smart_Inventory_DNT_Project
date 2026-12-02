# 🛒 Smart Inventory & Billing System

A complete retail inventory and GST billing web application built with **ASP.NET Core 8 MVC** and **ADO.NET** (SQL Server), developed as a B.Tech Semester 5 mini project for the course *NET Technologies (01CE1523)*.

> Role-based access · Cart-style POS billing · CGST/SGST tax split · Loyalty points · Low-stock alerts · Sales reports with charts · CSV export · Printable GST invoice

---

## 📌 Problem Statement

Small retail shops commonly manage stock in paper registers or scattered Excel sheets and prepare bills by hand. This leads to:

- **Stock mismatch** — purchases and sales are recorded in different places, so the shop never knows the true on-hand quantity until it is too late.
- **Slow, error-prone billing** — manual tax (GST) calculation on each item is slow and frequently wrong.
- **No reorder signals** — fast-moving items run out of stock while slow items pile up.
- **No business insight** — owners have no quick view of daily sales, best sellers or category performance.

The **Smart Inventory & Billing System** replaces this manual process with one web application where every sale automatically updates stock, generates an audit trail, computes GST correctly, awards loyalty points and produces a printable tax invoice.

---

## 🎯 Objectives

1. Digitise product, category, supplier and customer master data with full CRUD operations.
2. Provide a fast **cart-style billing screen** with SKU quick-add (barcode-scanner friendly) and automatic **CGST/SGST** computation.
3. Keep **stock and billing always in sync** — every sale and purchase updates inventory inside a single SQL transaction.
4. Raise **low-stock alerts** based on per-product reorder levels and maintain a complete stock-movement audit trail.
5. Reward registered customers with **loyalty points** (earn on purchase, redeem against bills).
6. Give the owner a **dashboard and reports** — sales trends, top products, category split, payment-mode split — exportable to CSV.
7. Enforce **role-based security** (Admin vs Cashier) with hashed passwords (PBKDF2-SHA256) and session-based authorisation.

---

## 🧰 Technology Stack

| Layer | Technology |
|---|---|
| Language | C# (.NET 8) |
| Web framework | ASP.NET Core 8 MVC (Razor views) |
| Data access | **ADO.NET** — `SqlConnection`, `SqlCommand`, `SqlParameter`, `SqlDataAdapter`, `DataTable`/`DataSet`, `SqlDataReader` |
| Database | Microsoft SQL Server (2016 or later) + 34 stored procedures |
| UI | Bootstrap 5.3, Bootstrap Icons, Chart.js 4 |
| Version control | Git + GitHub |
| IDE | Visual Studio 2022 / VS Code |

---

## ⚙️ Installation / Execution Steps

### Prerequisites
- [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server 2016+ (Developer/Express/Full — or LocalDB) and **SQL Server Management Studio (SSMS)**

### Steps

1. **Clone the repository**
   ```bash
   git clone https://github.com/<your-team-repo>/smart-inventory-billing.git
   cd smart-inventory-billing
   ```

2. **Create the database**
   Open `Database/DatabaseScript.sql` in SSMS and **Execute** (F5).
   It creates `SmartInventoryDB` with all tables, stored procedures and sample data.

3. **Configure the connection string**
   Edit `appsettings.json`:
   ```json
   "DefaultConnection": "Server=localhost;Database=SmartInventoryDB;User Id=sa;Password=YourPassword;TrustServerCertificate=True"
   ```
   (For Windows Authentication keep `Trusted_Connection=True` instead of `User Id`/`Password`.)

4. **Run the application**
   ```bash
   dotnet run
   ```
   or press **F5** in Visual Studio. The app opens at `http://localhost:5080`.

5. **Sign in with the default accounts**

   | Username | Password | Role |
   |---|---|---|
   | `admin` | `Admin@123` | Admin — full control |
   | `cashier1` | `Cashier@123` | Cashier — billing, invoices, customers |

> 💡 Try it in 60 seconds: sign in as `admin` → **Billing** → type SKU `PGB-001` → press Enter → add 2 units → set customer `Amit Shah` → **Complete Sale** → print the invoice. Check the dashboard — today's sales, stock and charts have all updated automatically.

---

## ✨ Feature Checklist

- **Authentication & roles** — session login, PBKDF2 password hashing, Admin/Cashier authorisation, user management.
- **Master data CRUD** — Products (SKU, GST rate, reorder level), Categories, Suppliers, Customers.
- **POS billing** — cart in session, SKU quick-add, per-line GST, bill discount, payment mode, notes.
- **GST engine** — GST-exclusive pricing, CGST/SGST split, proportional discount distribution.
- **Atomic checkout** — one stored procedure (`usp_Invoice_Save`) does header + items + stock deduction + audit ledger + loyalty inside a single `TRY…CATCH` transaction; insufficient stock rolls back the whole sale.
- **Stock module** — purchase entry (`IN`), full movement history with references and users.
- **Low-stock alerts** — dashboard banner + filtered product view.
- **Loyalty points** — earn 1 pt / ₹100 (configurable), redeem up to 20 % of a bill, 1 pt = ₹1.
- **Reports (Admin)** — daily sales, top products, category doughnut, payment split + **CSV export**.
- **Printable GST invoice** — print-optimised A4 sheet with shop profile (name, address, GSTIN) from `appsettings.json`.

---

## 📂 Project Structure

```
SmartInventory/
├── Controllers/          # Account, Home, Billing, Invoices, Products, ... (11 controllers)
├── DataAccess/           # Db.cs — ADO.NET helper (connection, SP execution)
├── Repositories/         # 9 typed repositories calling stored procedures
├── Models/               # Entities (Product, Invoice, ...) 
├── ViewModels/           # BillingViewModel, DashboardViewModel, ReportViewModel
├── Common/               # CartCalculator (GST engine), SecurityHelper, session extensions
├── Filters/              # SessionAuthorizeAttribute (global role-based access)
├── Views/                # Razor views (Bootstrap 5 UI)
├── Database/             # DatabaseScript.sql — full DB installation
├── docs/screenshots/     # App screenshots
└── wwwroot/              # css/site.css, js/site.js
```

---

## 👥 Team Members

| # | Name | Roll No | Role in Project | GitHub |
|---|---|---|---|---|
| 1 | [Team Member 1 — Name] | [22CEXXX] | ASP.NET Core MVC, ADO.NET data layer, billing engine | [@member1](https://github.com/member1) |
| 2 | [Team Member 2 — Name] | [22CEXXX] | SQL Server schema, stored procedures, reports module | [@member2](https://github.com/member2) |
| 3 | [Team Member 3 — Name] | [22CEXXX] | Razor UI, Bootstrap styling, testing & documentation | [@member3](https://github.com/member3) |

> Team members: replace the placeholders with your real details before submission.

---

## 📸 Screenshots

| | |
|---|---|
| **Login** — role-based sign-in | ![Login](docs/screenshots/01-login.png) |
| **Dashboard** — KPIs, sales trend, top products, low-stock alerts | ![Dashboard](docs/screenshots/02-dashboard.png) |
| **Billing (POS)** — SKU quick-add, cart, GST totals, loyalty redemption | ![Billing](docs/screenshots/03-billing.png) |
| **Printable GST Invoice** — CGST/SGST split, ready to print | ![Invoice](docs/screenshots/04-invoice.png) |

*(Replace with your own screenshots after running the app — same file names.)*

---

## 🔀 Git Workflow Used by the Team

| Branch | Purpose |
|---|---|
| `main` | Stable, always-runnable version (merged via pull requests) |
| `feature/data-layer` | `Db.cs` + repositories + stored procedures |
| `feature/billing` | POS cart, GST engine, checkout SP |
| `feature/ui` | Razor views, CSS theme, charts |

**Commit message convention:** `feat: add usp_Invoice_Save stock validation` · `fix: cap loyalty redemption at 20%` · `docs: add report screenshots`

---

## 📄 License

Academic mini-project — free to use and adapt for learning purposes.
