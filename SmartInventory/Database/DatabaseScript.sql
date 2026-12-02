/* ============================================================================
   SMART INVENTORY & BILLING SYSTEM
   Database installation script — Microsoft SQL Server 2016 or later
   ----------------------------------------------------------------------------
   Creates:  SmartInventoryDB (8 tables + indexes)
             34 stored procedures
             2 login users, 8 categories, 4 suppliers,
             20 sample products, 4 customers
   Usage:    sqlcmd -S localhost -E -i DatabaseScript.sql
             or run in SSMS (open file -> Execute).
   Default logins (created by this script):
             admin    / Admin@123      (Admin role)
             cashier1 / Cashier@123    (Cashier role)
   ============================================================================ */

IF DB_ID('SmartInventoryDB') IS NULL
BEGIN
    CREATE DATABASE SmartInventoryDB;
END
GO

USE SmartInventoryDB;
GO

/* ==========================================================================
   1. TABLES
   ========================================================================== */

IF OBJECT_ID('dbo.Users', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        UserId       INT IDENTITY(1,1) PRIMARY KEY,
        Username     NVARCHAR(50)  NOT NULL UNIQUE,
        PasswordHash NVARCHAR(128) NOT NULL,           -- PBKDF2-SHA256, 100k iterations
        Salt         NVARCHAR(64)  NOT NULL,
        FullName     NVARCHAR(100) NOT NULL,
        Email        NVARCHAR(100) NULL,
        Role         NVARCHAR(20)  NOT NULL
                     CONSTRAINT CK_Users_Role CHECK (Role IN ('Admin', 'Cashier')),
        IsActive     BIT           NOT NULL DEFAULT 1,
        CreatedOn    DATETIME      NOT NULL DEFAULT GETDATE()
    );
END
GO

IF OBJECT_ID('dbo.Categories', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
    (
        CategoryId  INT IDENTITY(1,1) PRIMARY KEY,
        Name        NVARCHAR(100) NOT NULL,
        Description NVARCHAR(255) NULL
    );
END
GO

IF OBJECT_ID('dbo.Suppliers', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Suppliers
    (
        SupplierId    INT IDENTITY(1,1) PRIMARY KEY,
        Name          NVARCHAR(150) NOT NULL,
        ContactPerson NVARCHAR(100) NULL,
        Phone         NVARCHAR(15)  NULL,
        Email         NVARCHAR(100) NULL,
        Address       NVARCHAR(255) NULL,
        GSTIN         NVARCHAR(15)  NULL
    );
END
GO

IF OBJECT_ID('dbo.Products', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
    (
        ProductId    INT IDENTITY(1,1) PRIMARY KEY,
        SKU          NVARCHAR(30)  NOT NULL UNIQUE,
        Name         NVARCHAR(150) NOT NULL,
        CategoryId   INT           NOT NULL
                     CONSTRAINT FK_Products_Category REFERENCES dbo.Categories (CategoryId),
        SupplierId   INT           NULL
                     CONSTRAINT FK_Products_Supplier REFERENCES dbo.Suppliers (SupplierId),
        CostPrice    DECIMAL(12,2) NOT NULL DEFAULT 0,
        SellingPrice DECIMAL(12,2) NOT NULL DEFAULT 0,    -- GST EXCLUSIVE
        GSTPercentage DECIMAL(5,2) NOT NULL DEFAULT 18,
        StockQty     INT           NOT NULL DEFAULT 0,
        ReorderLevel INT           NOT NULL DEFAULT 10,
        Unit         NVARCHAR(20)  NOT NULL DEFAULT 'Pcs',
        IsActive     BIT           NOT NULL DEFAULT 1,
        CreatedOn    DATETIME      NOT NULL DEFAULT GETDATE()
    );

    CREATE INDEX IX_Products_Category ON dbo.Products (CategoryId);
    CREATE INDEX IX_Products_Stock ON dbo.Products (StockQty, ReorderLevel);
END
GO

IF OBJECT_ID('dbo.Customers', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Customers
    (
        CustomerId    INT IDENTITY(1,1) PRIMARY KEY,
        Name          NVARCHAR(100) NOT NULL,
        Phone         NVARCHAR(15)  NOT NULL,
        Email         NVARCHAR(100) NULL,
        Address       NVARCHAR(255) NULL,
        LoyaltyPoints INT           NOT NULL DEFAULT 0,
        CreatedOn     DATETIME      NOT NULL DEFAULT GETDATE()
    );
END
GO

IF OBJECT_ID('dbo.Invoices', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Invoices
    (
        InvoiceId             INT IDENTITY(1,1) PRIMARY KEY,
        InvoiceNo             NVARCHAR(20)  NOT NULL UNIQUE,   -- INV-yyyyMM-0001
        CustomerId            INT           NULL               -- NULL => walk-in
                              CONSTRAINT FK_Invoices_Customer REFERENCES dbo.Customers (CustomerId),
        UserId                INT           NOT NULL
                              CONSTRAINT FK_Invoices_User REFERENCES dbo.Users (UserId),
        InvoiceDate           DATETIME      NOT NULL DEFAULT GETDATE(),
        SubTotal              DECIMAL(12,2) NOT NULL DEFAULT 0,
        DiscountAmount        DECIMAL(12,2) NOT NULL DEFAULT 0,
        TaxableAmount         DECIMAL(12,2) NOT NULL DEFAULT 0,
        CGSTAmount            DECIMAL(12,2) NOT NULL DEFAULT 0,
        SGSTAmount            DECIMAL(12,2) NOT NULL DEFAULT 0,
        GrandTotal            DECIMAL(12,2) NOT NULL DEFAULT 0,
        PaymentMode           NVARCHAR(20)  NOT NULL DEFAULT 'Cash',
        LoyaltyPointsEarned   INT           NOT NULL DEFAULT 0,
        LoyaltyPointsRedeemed INT           NOT NULL DEFAULT 0,
        Notes                 NVARCHAR(255) NULL
    );

    CREATE INDEX IX_Invoices_Date ON dbo.Invoices (InvoiceDate);
    CREATE INDEX IX_Invoices_Customer ON dbo.Invoices (CustomerId);
END
GO

IF OBJECT_ID('dbo.InvoiceItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.InvoiceItems
    (
        InvoiceItemId INT IDENTITY(1,1) PRIMARY KEY,
        InvoiceId     INT           NOT NULL
                      CONSTRAINT FK_InvoiceItems_Invoice REFERENCES dbo.Invoices (InvoiceId)
                      ON DELETE CASCADE,                    -- header/detail: cascade
        ProductId     INT           NOT NULL
                      CONSTRAINT FK_InvoiceItems_Product REFERENCES dbo.Products (ProductId),
        ProductName   NVARCHAR(150) NOT NULL,               -- snapshot at sale time
        SKU           NVARCHAR(30)  NOT NULL,
        Quantity      INT           NOT NULL,
        UnitPrice     DECIMAL(12,2) NOT NULL,
        GSTPercentage DECIMAL(5,2)  NOT NULL,
        LineSubTotal  DECIMAL(12,2) NOT NULL,
        LineTaxable   DECIMAL(12,2) NOT NULL,
        CGSTAmount    DECIMAL(12,2) NOT NULL,
        SGSTAmount    DECIMAL(12,2) NOT NULL,
        LineTotal     DECIMAL(12,2) NOT NULL
    );

    CREATE INDEX IX_InvoiceItems_Invoice ON dbo.InvoiceItems (InvoiceId);
    CREATE INDEX IX_InvoiceItems_Product ON dbo.InvoiceItems (ProductId);
END
GO

IF OBJECT_ID('dbo.StockTransactions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.StockTransactions
    (
        StockTxnId  INT IDENTITY(1,1) PRIMARY KEY,
        ProductId   INT           NOT NULL
                    CONSTRAINT FK_StockTxn_Product REFERENCES dbo.Products (ProductId),
        TxnType     NVARCHAR(10)  NOT NULL
                    CONSTRAINT CK_StockTxn_Type CHECK (TxnType IN ('IN', 'OUT', 'ADJUST')),
        Quantity    INT           NOT NULL,
        ReferenceNo NVARCHAR(30)  NULL,
        Remarks     NVARCHAR(200) NULL,
        TxnDate     DATETIME      NOT NULL DEFAULT GETDATE(),
        UserId      INT           NOT NULL
                    CONSTRAINT FK_StockTxn_User REFERENCES dbo.Users (UserId)
    );

    CREATE INDEX IX_StockTxn_Product ON dbo.StockTransactions (ProductId);
    CREATE INDEX IX_StockTxn_Date ON dbo.StockTransactions (TxnDate);
END
GO

/* ==========================================================================
   2. SEED DATA
   ========================================================================== */

/* Users — passwords hashed with PBKDF2-SHA256 (100,000 iterations, 32-byte key)
   using the fixed demo salt below. admin/Admin@123 and cashier1/Cashier@123. */
INSERT INTO dbo.Users (Username, PasswordHash, Salt, FullName, Email, Role, IsActive)
VALUES
('admin',
 'c04a422bf27be6a6834eb8eda159931b130515f02b82b7cbbccf935b83c713bd',
 'a1b2c3d4e5f60718293a4b5c6d7e8f90',
 'Store Administrator', 'admin@smartbazaar.in', 'Admin', 1),
('cashier1',
 '859f25096e5989e2c538bb966ab0d234c406b91beff0a48e2119de4d1c495c57',
 'a1b2c3d4e5f60718293a4b5c6d7e8f90',
 'Priya Mehta', 'cashier1@smartbazaar.in', 'Cashier', 1);
GO

INSERT INTO dbo.Categories (Name, Description) VALUES
('Beverages',              'Soft drinks, water, coffee and tea'),
('Snacks & Biscuits',      'Biscuits, namkeen, noodles and packaged snacks'),
('Dairy & Bakery',         'Milk products, butter and fresh bakery'),
('Grocery & Staples',      'Rice, atta, salt, oil and pulses'),
('Personal Care',          'Oral care, hair care, skin care'),
('Household Care',         'Cleaning and home maintenance'),
('Stationery',             'Notebooks, pens and office supplies'),
('Electronics Accessories','Earphones, cables, batteries and boards');
GO

INSERT INTO dbo.Suppliers (Name, ContactPerson, Phone, Email, Address, GSTIN) VALUES
('Gujarat Wholesale Traders', 'Ramesh Patel',  '9825011111', 'sales@gwt.in',   'Ring Road, Surat',       '24AAACG1234A1Z1'),
('Mega Distributors Pvt Ltd', 'Kiran Shah',    '9824022222', 'orders@mega.in', 'GIDC Phase II, Vatva, Ahmedabad', '24AAACM5678B1Z2'),
('Shri Balaji Agencies',      'Manoj Agarwal', '9825033333', 'info@sba.in',    'Aji GIDC, Rajkot',       '24AAACS9012C1Z3'),
('Navkar Enterprises',        'Dhruv Soni',    '9825044444', 'sales@navkar.in','Station Road, Vadodara', '24AAACN3456D1Z4');
GO

INSERT INTO dbo.Products (SKU, Name, CategoryId, SupplierId, CostPrice, SellingPrice, GSTPercentage, StockQty, ReorderLevel, Unit, IsActive)
VALUES
('PGB-001', 'Parle-G Gold Biscuit 800g',        2, 1,   60.00,  72.00, 18, 60, 15, 'Pcs',   1),
('MAG-002', 'Maggi Masala Noodles 560g',          2, 1,   55.00,  66.00, 18, 20, 20, 'Pack',  1),
('CB-003',  'Colgate MaxFresh Toothpaste 150g',   5, 2,   80.00,  99.00, 18, 45, 10, 'Pcs',   1),
('DTV-004', 'Dove Hairfall Shampoo 340ml',        5, 2,  320.00, 399.00, 18, 25,  8, 'Pcs',   1),
('AMU-005', 'Amul Butter Pasteurised 500g',       3, 3,  255.00, 295.00, 12, 30,  8, 'Pcs',   1),
('AMM-006', 'Amul Taaza Milk 1L',                 3, 3,   52.00,  58.00,  0, 10, 12, 'Litre', 1),
('BRD-007', 'Britannia Brown Bread 400g',         3, 3,   38.00,  45.00,  5, 22, 10, 'Pcs',   1),
('TAT-008', 'Tata Salt Iodised 1kg',              4, 1,   24.00,  28.00,  5, 90, 25, 'Kg',    1),
('IND-009', 'India Gate Basmati Rice Classic 5kg',4, 1,  480.00, 590.00,  5, 35, 10, 'Pack',  1),
('FRT-010', 'Fortune Sunflower Refined Oil 1L',   4, 1,  130.00, 155.00,  5, 50, 15, 'Litre', 1),
('LIM-011', 'Limca Cold Drink 750ml',             1, 4,   32.00,  40.00, 28, 70, 20, 'Pcs',   1),
('NES-012', 'Nescafe Classic Coffee 100g',        1, 4,  250.00, 299.00, 18, 20,  6, 'Pcs',   1),
('BSL-013', 'Bisleri Mineral Water 2L',           1, 4,   25.00,  30.00, 18,100, 30, 'Litre', 1),
('HAP-014', 'Harpic Toilet Cleaner 1L',           6, 2,  150.00, 187.00, 18, 28,  8, 'Litre', 1),
('VFH-015', 'Vim Dishwash Lemon Bar 300g',        6, 2,   30.00,  36.00, 18, 60, 15, 'Pcs',   1),
('CLA-016', 'Classmate Notebook 200 Pages',       7, 3,   55.00,  70.00, 12, 80, 20, 'Pcs',   1),
('CEL-017', 'Cello Gel Pen Pack of 10',           7, 3,   90.00, 110.00, 12, 40, 10, 'Pack',  1),
('BTE-018', 'boAt Bassheads Earphones Type-C',    8, 4,  350.00, 449.00, 18, 15,  5, 'Pcs',   1),
('EXT-019', 'Anchor Extension Board 4-Socket',    8, 4,  420.00, 549.00, 18,  3,  4, 'Pcs',   1),
('AAA-020', 'Eveready AAA Battery Pack of 4',     8, 4,   70.00,  90.00, 18, 30, 10, 'Pack',  1);
GO

INSERT INTO dbo.Customers (Name, Phone, Email, Address, LoyaltyPoints) VALUES
('Amit Shah',   '9876512345', 'amit.shah@example.com',   'B-14, Satellite, Ahmedabad', 120),
('Priya Desai', '9812345678', 'priya.desai@example.com', '7 Green Park, Surat',         60),
('Rohan Patel', '9898989898', 'rohan.patel@example.com', '22 Nehru Nagar, Rajkot',      30),
('Sneha Joshi', '9765432100', 'sneha.joshi@example.com', '5 Alkapuri, Vadodara',         0);
GO

/* ==========================================================================
   3. STORED PROCEDURES — Users
   ========================================================================== */

CREATE OR ALTER PROCEDURE dbo.usp_User_GetByUsername
    @Username NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, Username, PasswordHash, Salt, FullName, Email, Role, IsActive, CreatedOn
    FROM dbo.Users
    WHERE Username = @Username;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_GetAll
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, Username, FullName, Email, Role, IsActive, CreatedOn
    FROM dbo.Users
    ORDER BY Role, FullName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_Create
    @Username     NVARCHAR(50),
    @PasswordHash NVARCHAR(128),
    @Salt         NVARCHAR(64),
    @FullName     NVARCHAR(100),
    @Email        NVARCHAR(100) = NULL,
    @Role         NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.Users WHERE Username = @Username)
    BEGIN
        ;THROW 50030, 'This username is already taken.', 1;
    END

    INSERT INTO dbo.Users (Username, PasswordHash, Salt, FullName, Email, Role, IsActive)
    VALUES (@Username, @PasswordHash, @Salt, @FullName, @Email, @Role, 1);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_ToggleActive
    @UserId   INT,
    @IsActive BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users SET IsActive = @IsActive WHERE UserId = @UserId;
END
GO

/* ==========================================================================
   4. STORED PROCEDURES — Categories & Suppliers
   ========================================================================== */

CREATE OR ALTER PROCEDURE dbo.usp_Category_GetAll
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.CategoryId, c.Name, c.Description,
           COUNT(p.ProductId) AS ProductCount
    FROM dbo.Categories c
    LEFT JOIN dbo.Products p ON p.CategoryId = c.CategoryId AND p.IsActive = 1
    GROUP BY c.CategoryId, c.Name, c.Description
    ORDER BY c.Name;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Category_GetById
    @CategoryId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CategoryId, Name, Description
    FROM dbo.Categories WHERE CategoryId = @CategoryId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Category_Save
    @CategoryId  INT OUTPUT,
    @Name        NVARCHAR(100),
    @Description NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @CategoryId = 0
    BEGIN
        INSERT INTO dbo.Categories (Name, Description) VALUES (@Name, @Description);
        SET @CategoryId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.Categories
        SET Name = @Name, Description = @Description
        WHERE CategoryId = @CategoryId;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Category_Delete
    @CategoryId INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.Categories WHERE CategoryId = @CategoryId;
    /* Referenced by products => FK raises the error, caught in the application. */
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Supplier_GetAll
AS
BEGIN
    SET NOCOUNT ON;
    SELECT SupplierId, Name, ContactPerson, Phone, Email, Address, GSTIN
    FROM dbo.Suppliers ORDER BY Name;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Supplier_GetById
    @SupplierId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT SupplierId, Name, ContactPerson, Phone, Email, Address, GSTIN
    FROM dbo.Suppliers WHERE SupplierId = @SupplierId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Supplier_Save
    @SupplierId    INT OUTPUT,
    @Name          NVARCHAR(150),
    @ContactPerson NVARCHAR(100) = NULL,
    @Phone         NVARCHAR(15)  = NULL,
    @Email         NVARCHAR(100) = NULL,
    @Address       NVARCHAR(255) = NULL,
    @GSTIN         NVARCHAR(15)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @SupplierId = 0
    BEGIN
        INSERT INTO dbo.Suppliers (Name, ContactPerson, Phone, Email, Address, GSTIN)
        VALUES (@Name, @ContactPerson, @Phone, @Email, @Address, @GSTIN);
        SET @SupplierId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.Suppliers
        SET Name = @Name, ContactPerson = @ContactPerson, Phone = @Phone,
            Email = @Email, Address = @Address, GSTIN = @GSTIN
        WHERE SupplierId = @SupplierId;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Supplier_Delete
    @SupplierId INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.Suppliers WHERE SupplierId = @SupplierId;
END
GO

/* ==========================================================================
   5. STORED PROCEDURES — Products
   ========================================================================== */

CREATE OR ALTER PROCEDURE dbo.usp_Product_Search
    @Search     NVARCHAR(150) = NULL,
    @CategoryId INT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.ProductId, p.SKU, p.Name, p.CategoryId, c.Name AS CategoryName,
           p.SupplierId, s.Name AS SupplierName, p.CostPrice, p.SellingPrice,
           p.GSTPercentage, p.StockQty, p.ReorderLevel, p.Unit, p.IsActive, p.CreatedOn
    FROM dbo.Products p
    JOIN dbo.Categories c   ON c.CategoryId = p.CategoryId
    LEFT JOIN dbo.Suppliers s ON s.SupplierId = p.SupplierId
    WHERE (@Search IS NULL OR p.Name LIKE '%' + @Search + '%' OR p.SKU LIKE '%' + @Search + '%')
      AND (@CategoryId = 0 OR p.CategoryId = @CategoryId)
    ORDER BY p.Name;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Product_GetById
    @ProductId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.ProductId, p.SKU, p.Name, p.CategoryId, c.Name AS CategoryName,
           p.SupplierId, s.Name AS SupplierName, p.CostPrice, p.SellingPrice,
           p.GSTPercentage, p.StockQty, p.ReorderLevel, p.Unit, p.IsActive, p.CreatedOn
    FROM dbo.Products p
    JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
    LEFT JOIN dbo.Suppliers s ON s.SupplierId = p.SupplierId
    WHERE p.ProductId = @ProductId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Product_GetBySku
    @SKU NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ProductId, SKU, Name, Unit, SellingPrice, GSTPercentage, StockQty
    FROM dbo.Products
    WHERE SKU = @SKU AND IsActive = 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Product_LowStock
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.ProductId, p.SKU, p.Name, p.CategoryId, c.Name AS CategoryName,
           p.SupplierId, s.Name AS SupplierName, p.CostPrice, p.SellingPrice,
           p.GSTPercentage, p.StockQty, p.ReorderLevel, p.Unit, p.IsActive, p.CreatedOn
    FROM dbo.Products p
    JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
    LEFT JOIN dbo.Suppliers s ON s.SupplierId = p.SupplierId
    WHERE p.IsActive = 1 AND p.StockQty <= p.ReorderLevel
    ORDER BY (p.StockQty - p.ReorderLevel);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Product_Save
    @ProductId    INT OUTPUT,
    @SKU          NVARCHAR(30),
    @Name         NVARCHAR(150),
    @CategoryId   INT,
    @SupplierId   INT = NULL,
    @CostPrice    DECIMAL(12,2),
    @SellingPrice DECIMAL(12,2),
    @GSTPercentage DECIMAL(5,2),
    @ReorderLevel INT,
    @Unit         NVARCHAR(20),
    @IsActive     BIT,
    @OpeningStock INT = 0,
    @UserId       INT = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @CategoryId NOT IN (SELECT CategoryId FROM dbo.Categories)
    BEGIN
        ;THROW 50040, 'Selected category does not exist.', 1;
    END

    IF @ProductId = 0
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Products WHERE SKU = @SKU)
        BEGIN
            ;THROW 50041, 'A product with this SKU already exists.', 1;
        END

        INSERT INTO dbo.Products (SKU, Name, CategoryId, SupplierId, CostPrice, SellingPrice,
                                  GSTPercentage, StockQty, ReorderLevel, Unit, IsActive)
        VALUES (@SKU, @Name, @CategoryId, @SupplierId, @CostPrice, @SellingPrice,
                @GSTPercentage, 0, @ReorderLevel, @Unit, @IsActive);

        SET @ProductId = SCOPE_IDENTITY();

        IF @OpeningStock > 0
        BEGIN
            UPDATE dbo.Products SET StockQty = @OpeningStock WHERE ProductId = @ProductId;

            INSERT INTO dbo.StockTransactions (ProductId, TxnType, Quantity, ReferenceNo, Remarks, TxnDate, UserId)
            VALUES (@ProductId, 'IN', @OpeningStock, 'OPENING', 'Opening stock', GETDATE(),
                    CASE WHEN @UserId = 0 THEN 1 ELSE @UserId END);
        END
    END
    ELSE
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Products WHERE SKU = @SKU AND ProductId <> @ProductId)
        BEGIN
            ;THROW 50041, 'Another product already uses this SKU.', 1;
        END

        /* Master data only: stock changes must go through usp_Stock_Add
           or billing so the StockTransactions audit trail stays complete. */
        UPDATE dbo.Products
        SET SKU = @SKU, Name = @Name, CategoryId = @CategoryId, SupplierId = @SupplierId,
            CostPrice = @CostPrice, SellingPrice = @SellingPrice, GSTPercentage = @GSTPercentage,
            ReorderLevel = @ReorderLevel, Unit = @Unit, IsActive = @IsActive
        WHERE ProductId = @ProductId;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Product_SoftDelete
    @ProductId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Products SET IsActive = 0 WHERE ProductId = @ProductId;
END
GO

/* ==========================================================================
   6. STORED PROCEDURES — Customers
   ========================================================================== */

CREATE OR ALTER PROCEDURE dbo.usp_Customer_Search
    @Search NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CustomerId, Name, Phone, Email, Address, LoyaltyPoints, CreatedOn
    FROM dbo.Customers
    WHERE (@Search IS NULL OR Name LIKE '%' + @Search + '%' OR Phone LIKE '%' + @Search + '%')
    ORDER BY Name;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Customer_GetById
    @CustomerId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CustomerId, Name, Phone, Email, Address, LoyaltyPoints, CreatedOn
    FROM dbo.Customers WHERE CustomerId = @CustomerId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Customer_Save
    @CustomerId INT OUTPUT,
    @Name       NVARCHAR(100),
    @Phone      NVARCHAR(15),
    @Email      NVARCHAR(100) = NULL,
    @Address    NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @CustomerId = 0
    BEGIN
        INSERT INTO dbo.Customers (Name, Phone, Email, Address)
        VALUES (@Name, @Phone, @Email, @Address);
        SET @CustomerId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.Customers
        SET Name = @Name, Phone = @Phone, Email = @Email, Address = @Address
        WHERE CustomerId = @CustomerId;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Customer_Delete
    @CustomerId INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.Customers WHERE CustomerId = @CustomerId;
    /* Customers with invoices are protected by the FK — app shows a message. */
END
GO

/* ==========================================================================
   7. STORED PROCEDURES — Invoices & Billing
   ========================================================================== */

CREATE OR ALTER PROCEDURE dbo.usp_Invoice_Save
    @CustomerId      INT           = NULL,
    @UserId          INT,
    @SubTotal        DECIMAL(12,2),
    @DiscountAmount  DECIMAL(12,2),
    @TaxableAmount   DECIMAL(12,2),
    @CGSTAmount      DECIMAL(12,2),
    @SGSTAmount      DECIMAL(12,2),
    @GrandTotal      DECIMAL(12,2),
    @PaymentMode     NVARCHAR(20),
    @PointsEarned    INT           = 0,
    @PointsRedeemed  INT           = 0,
    @Notes           NVARCHAR(255) = NULL,
    @ItemsXml        XML,
    @InvoiceId       INT OUTPUT,
    @InvoiceNo       NVARCHAR(20) OUTPUT
AS
/* ============================================================
   Saves one complete sale inside a SINGLE SQL TRANSACTION:
     1. Generate sequential invoice number (INV-yyyyMM-nnnn)
     2. Insert invoice header
     3. Validate every item (product exists, enough stock)
     4. Insert invoice items
     5. Reduce product stock
     6. Write OUT rows into the stock ledger
     7. Update customer loyalty points
   Any failure => ROLLBACK => nothing is half-saved.
   ============================================================ */
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;
    BEGIN TRY
        /* ---- Parse the XML once into a table variable ---- */
        DECLARE @Parsed TABLE
        (
            ProductId    INT,
            Qty          INT,
            UnitPrice    DECIMAL(12,2),
            GST          DECIMAL(5,2),
            LineSubTotal DECIMAL(12,2),
            LineTaxable  DECIMAL(12,2),
            CGST         DECIMAL(12,2),
            SGST         DECIMAL(12,2),
            LineTotal    DECIMAL(12,2)
        );

        INSERT INTO @Parsed (ProductId, Qty, UnitPrice, GST, LineSubTotal, LineTaxable, CGST, SGST, LineTotal)
        SELECT T.Item.value('@ProductId','int')            AS ProductId,
               T.Item.value('@Qty','int')                  AS Qty,
               T.Item.value('@UnitPrice','decimal(12,2)')  AS UnitPrice,
               T.Item.value('@GST','decimal(5,2)')         AS GST,
               T.Item.value('@SubTotal','decimal(12,2)')   AS LineSubTotal,
               T.Item.value('@Taxable','decimal(12,2)')    AS LineTaxable,
               T.Item.value('@CGST','decimal(12,2)')       AS CGST,
               T.Item.value('@SGST','decimal(12,2)')       AS SGST,
               T.Item.value('@LineTotal','decimal(12,2)')  AS LineTotal
        FROM @ItemsXml.nodes('/Items/Item') AS T(Item);

        /* ---- Validate ---- */
        IF NOT EXISTS (SELECT 1 FROM @Parsed)
        BEGIN
            ;THROW 50050, 'The bill has no items.', 1;
        END

        IF EXISTS (SELECT 1 FROM @Parsed p
                   LEFT JOIN dbo.Products pr ON pr.ProductId = p.ProductId
                   WHERE pr.ProductId IS NULL)
        BEGIN
            ;THROW 50051, 'One or more products in the bill do not exist.', 1;
        END

        IF EXISTS (SELECT 1 FROM @Parsed p
                   JOIN dbo.Products pr ON pr.ProductId = p.ProductId
                   WHERE pr.StockQty < p.Qty)
        BEGIN
            ;THROW 50052, 'Insufficient stock for one or more products. The bill was not saved.', 1;
        END

        /* ---- 1) Sequential invoice number ---- */
        DECLARE @Prefix NVARCHAR(12) = 'INV-' + FORMAT(GETDATE(), 'yyyyMM') + '-';
        DECLARE @Next INT =
            (SELECT COUNT(*) + 1
             FROM dbo.Invoices WITH (UPDLOCK, HOLDLOCK)
             WHERE InvoiceNo LIKE @Prefix + '%');
        SET @InvoiceNo = @Prefix + RIGHT('0000' + CAST(@Next AS NVARCHAR(4)), 4);

        /* ---- 2) Header ---- */
        INSERT INTO dbo.Invoices (InvoiceNo, CustomerId, UserId, InvoiceDate, SubTotal,
                                  DiscountAmount, TaxableAmount, CGSTAmount, SGSTAmount,
                                  GrandTotal, PaymentMode, LoyaltyPointsEarned,
                                  LoyaltyPointsRedeemed, Notes)
        VALUES (@InvoiceNo, @CustomerId, @UserId, GETDATE(), @SubTotal, @DiscountAmount,
                @TaxableAmount, @CGSTAmount, @SGSTAmount, @GrandTotal, @PaymentMode,
                @PointsEarned, @PointsRedeemed, @Notes);

        SET @InvoiceId = SCOPE_IDENTITY();

        /* ---- 3) Items (with name/SKU snapshot) ---- */
        INSERT INTO dbo.InvoiceItems (InvoiceId, ProductId, ProductName, SKU, Quantity,
                                      UnitPrice, GSTPercentage, LineSubTotal, LineTaxable,
                                      CGSTAmount, SGSTAmount, LineTotal)
        SELECT @InvoiceId, p.ProductId, pr.Name, pr.SKU, p.Qty, p.UnitPrice, p.GST,
               p.LineSubTotal, p.LineTaxable, p.CGST, p.SGST, p.LineTotal
        FROM @Parsed p
        JOIN dbo.Products pr ON pr.ProductId = p.ProductId;

        /* ---- 4) Reduce stock ---- */
        UPDATE pr
        SET pr.StockQty = pr.StockQty - p.Qty
        FROM dbo.Products pr
        JOIN @Parsed p ON p.ProductId = pr.ProductId;

        /* ---- 5) Stock ledger ---- */
        INSERT INTO dbo.StockTransactions (ProductId, TxnType, Quantity, ReferenceNo, Remarks, TxnDate, UserId)
        SELECT pr.ProductId, 'OUT', p.Qty, @InvoiceNo, 'Sale', GETDATE(), @UserId
        FROM @Parsed p
        JOIN dbo.Products pr ON pr.ProductId = p.ProductId;

        /* ---- 6) Loyalty ---- */
        IF @CustomerId IS NOT NULL
        BEGIN
            UPDATE dbo.Customers
            SET LoyaltyPoints = LoyaltyPoints + @PointsEarned - @PointsRedeemed
            WHERE CustomerId = @CustomerId;
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;   /* re-raise to the application */
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Invoice_GetById
    @InvoiceId INT
AS
BEGIN
    SET NOCOUNT ON;

    /* Result set 1: header */
    SELECT i.InvoiceId, i.InvoiceNo, i.CustomerId, c.Name AS CustomerName,
           c.Phone AS CustomerPhone, i.UserId, u.FullName AS BilledByName,
           i.InvoiceDate, i.SubTotal, i.DiscountAmount, i.TaxableAmount,
           i.CGSTAmount, i.SGSTAmount, i.GrandTotal, i.PaymentMode,
           i.LoyaltyPointsEarned, i.LoyaltyPointsRedeemed, i.Notes
    FROM dbo.Invoices i
    LEFT JOIN dbo.Customers c ON c.CustomerId = i.CustomerId
    JOIN dbo.Users u ON u.UserId = i.UserId
    WHERE i.InvoiceId = @InvoiceId;

    /* Result set 2: items */
    SELECT InvoiceItemId, InvoiceId, ProductId, ProductName, SKU, Quantity,
           UnitPrice, GSTPercentage, LineSubTotal, LineTaxable,
           CGSTAmount, SGSTAmount, LineTotal
    FROM dbo.InvoiceItems
    WHERE InvoiceId = @InvoiceId
    ORDER BY InvoiceItemId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Invoice_List
    @FromDate  DATE,
    @ToDate    DATE,
    @InvoiceNo NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT i.InvoiceId, i.InvoiceNo, i.InvoiceDate, c.Name AS CustomerName,
           u.FullName AS BilledByName, i.GrandTotal, i.PaymentMode
    FROM dbo.Invoices i
    JOIN dbo.Users u ON u.UserId = i.UserId
    LEFT JOIN dbo.Customers c ON c.CustomerId = i.CustomerId
    WHERE i.InvoiceDate >= @FromDate
      AND i.InvoiceDate < DATEADD(DAY, 1, @ToDate)
      AND (@InvoiceNo IS NULL OR i.InvoiceNo LIKE '%' + @InvoiceNo + '%')
    ORDER BY i.InvoiceDate DESC;
END
GO

/* ==========================================================================
   8. STORED PROCEDURES — Stock
   ========================================================================== */

CREATE OR ALTER PROCEDURE dbo.usp_Stock_Add
    @ProductId  INT,
    @Quantity   INT,
    @TxnType    NVARCHAR(10),
    @ReferenceNo NVARCHAR(30) = NULL,
    @Remarks    NVARCHAR(200) = NULL,
    @UserId     INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE ProductId = @ProductId)
    BEGIN
        ;THROW 50060, 'Selected product does not exist.', 1;
    END

    IF @Quantity <= 0
    BEGIN
        ;THROW 50061, 'Quantity must be at least 1.', 1;
    END

    UPDATE dbo.Products
    SET StockQty = StockQty + @Quantity
    WHERE ProductId = @ProductId;

    INSERT INTO dbo.StockTransactions (ProductId, TxnType, Quantity, ReferenceNo, Remarks, TxnDate, UserId)
    VALUES (@ProductId, @TxnType, @Quantity, @ReferenceNo, @Remarks, GETDATE(), @UserId);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Stock_Transactions
    @ProductId INT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.StockTxnId, t.ProductId, p.Name AS ProductName, p.SKU,
           t.TxnType, t.Quantity, t.ReferenceNo, t.Remarks, t.TxnDate,
           u.FullName AS UserName
    FROM dbo.StockTransactions t
    JOIN dbo.Products p ON p.ProductId = t.ProductId
    JOIN dbo.Users u ON u.UserId = t.UserId
    WHERE (@ProductId = 0 OR t.ProductId = @ProductId)
    ORDER BY t.TxnDate DESC, t.StockTxnId DESC;
END
GO

/* ==========================================================================
   9. STORED PROCEDURES — Reports & Dashboard
   ========================================================================== */

CREATE OR ALTER PROCEDURE dbo.usp_Report_DailySales
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(InvoiceDate AS date) AS SaleDate,
           COUNT(*)                  AS Invoices,
           SUM(GrandTotal)           AS Sales
    FROM dbo.Invoices
    WHERE InvoiceDate >= @FromDate AND InvoiceDate < DATEADD(DAY, 1, @ToDate)
    GROUP BY CAST(InvoiceDate AS date)
    ORDER BY SaleDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Report_TopProducts
    @FromDate DATE,
    @ToDate   DATE,
    @TopN     INT = 5
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@TopN) ii.ProductName,
           SUM(ii.Quantity)  AS QtySold,
           SUM(ii.LineTotal) AS SalesAmount
    FROM dbo.InvoiceItems ii
    JOIN dbo.Invoices i ON i.InvoiceId = ii.InvoiceId
    WHERE i.InvoiceDate >= @FromDate AND i.InvoiceDate < DATEADD(DAY, 1, @ToDate)
    GROUP BY ii.ProductName
    ORDER BY SalesAmount DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Report_CategorySales
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.Name AS CategoryName,
           SUM(ii.LineTotal) AS SalesAmount
    FROM dbo.InvoiceItems ii
    JOIN dbo.Invoices i ON i.InvoiceId = ii.InvoiceId
    JOIN dbo.Products p ON p.ProductId = ii.ProductId
    JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
    WHERE i.InvoiceDate >= @FromDate AND i.InvoiceDate < DATEADD(DAY, 1, @ToDate)
    GROUP BY c.Name
    ORDER BY SalesAmount DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Report_PaymentModes
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT PaymentMode,
           COUNT(*)         AS Invoices,
           SUM(GrandTotal)  AS Amount
    FROM dbo.Invoices
    WHERE InvoiceDate >= @FromDate AND InvoiceDate < DATEADD(DAY, 1, @ToDate)
    GROUP BY PaymentMode
    ORDER BY Amount DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_Summary
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT ISNULL(SUM(GrandTotal), 0) FROM dbo.Invoices
          WHERE CAST(InvoiceDate AS date) = CAST(GETDATE() AS date))               AS TodaySales,
        (SELECT COUNT(*) FROM dbo.Invoices
          WHERE CAST(InvoiceDate AS date) = CAST(GETDATE() AS date))               AS TodayInvoices,
        (SELECT ISNULL(SUM(GrandTotal), 0) FROM dbo.Invoices
          WHERE YEAR(InvoiceDate) = YEAR(GETDATE())
            AND MONTH(InvoiceDate) = MONTH(GETDATE()))                             AS MonthSales,
        (SELECT COUNT(*) FROM dbo.Invoices
          WHERE YEAR(InvoiceDate) = YEAR(GETDATE())
            AND MONTH(InvoiceDate) = MONTH(GETDATE()))                             AS MonthInvoices,
        (SELECT COUNT(*) FROM dbo.Products WHERE IsActive = 1)                     AS TotalProducts,
        (SELECT COUNT(*) FROM dbo.Customers)                                       AS TotalCustomers,
        (SELECT COUNT(*) FROM dbo.Products
          WHERE IsActive = 1 AND StockQty <= ReorderLevel)                         AS LowStockCount,
        (SELECT ISNULL(SUM(StockQty * CostPrice), 0) FROM dbo.Products
          WHERE IsActive = 1)                                                      AS TotalStockValue;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_Last7Days
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(InvoiceDate AS date) AS SaleDate,
           SUM(GrandTotal)           AS Sales,
           COUNT(*)                  AS Invoices
    FROM dbo.Invoices
    WHERE InvoiceDate >= DATEADD(DAY, -6, CAST(GETDATE() AS date))
      AND InvoiceDate < DATEADD(DAY, 1, CAST(GETDATE() AS date))
    GROUP BY CAST(InvoiceDate AS date)
    ORDER BY SaleDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_RecentInvoices
    @TopN INT = 8
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@TopN) i.InvoiceId, i.InvoiceNo, i.InvoiceDate,
           c.Name AS CustomerName, u.FullName AS BilledByName,
           i.GrandTotal, i.PaymentMode
    FROM dbo.Invoices i
    JOIN dbo.Users u ON u.UserId = i.UserId
    LEFT JOIN dbo.Customers c ON c.CustomerId = i.CustomerId
    ORDER BY i.InvoiceDate DESC;
END
GO

PRINT '=== SmartInventoryDB installed successfully. Default logins: admin/Admin@123, cashier1/Cashier@123 ===';
GO
