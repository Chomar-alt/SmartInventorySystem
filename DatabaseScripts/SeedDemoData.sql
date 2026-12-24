USE SmartInventoryDB;
GO

-- ============================================================================
-- Demo Seed Data (2 Businesses: Demo Mini-Mart + City Pharmacy)
-- Login Credentials (Password for all demo accounts: 123456)
--   Mini-Mart Admin   : admin@minimart.com
--   Mini-Mart Staff A : staffa@minimart.com (Branch A)
--   Mini-Mart Staff B : staffb@minimart.com (Branch B)
--   Pharmacy Admin    : admin@pharmacy.com
-- ============================================================================

IF NOT EXISTS (SELECT 1 FROM TblBusinesses WHERE Name = N'Demo Mini-Mart')
BEGIN
    INSERT INTO TblBusinesses (Name, BusinessType, Currency, EnableExpiryTracking, TelegramChatId, AlertEmailAddress)
    VALUES (N'Demo Mini-Mart', N'Retail / Supermarket', N'MMK', 1, NULL, N'admin@minimart.com');
    DECLARE @Biz1 INT = SCOPE_IDENTITY();

    INSERT INTO TblLocations (BusinessId, Name) VALUES (@Biz1, N'Branch A (Downtown)');
    DECLARE @LocA INT = SCOPE_IDENTITY();
    INSERT INTO TblLocations (BusinessId, Name) VALUES (@Biz1, N'Branch B (Hledan)');
    DECLARE @LocB INT = SCOPE_IDENTITY();
    INSERT INTO TblLocations (BusinessId, Name) VALUES (@Biz1, N'Main Warehouse');
    DECLARE @LocW INT = SCOPE_IDENTITY();

    INSERT INTO TblUsers (BusinessId, LocationId, FullName, Email, PasswordHash, Role) VALUES
        (@Biz1, NULL,  N'Min Thu (Admin)',   N'admin@minimart.com',  N'123456', N'Admin'),
        (@Biz1, @LocA, N'Su Su (Branch A)',  N'staffa@minimart.com', N'123456', N'Staff'),
        (@Biz1, @LocB, N'Kyaw Zin (Branch B)', N'staffb@minimart.com', N'123456', N'Staff');

    INSERT INTO TblCategories (BusinessId, Name) VALUES (@Biz1, N'Drinks');
    DECLARE @Cat1 INT = SCOPE_IDENTITY();
    INSERT INTO TblCategories (BusinessId, Name) VALUES (@Biz1, N'Snacks');
    DECLARE @Cat2 INT = SCOPE_IDENTITY();
    INSERT INTO TblCategories (BusinessId, Name) VALUES (@Biz1, N'Household');
    DECLARE @Cat3 INT = SCOPE_IDENTITY();

    INSERT INTO TblUnits (BusinessId, Name, ShortName) VALUES (@Biz1, N'Piece', N'pcs');
    DECLARE @U1 INT = SCOPE_IDENTITY();
    INSERT INTO TblUnits (BusinessId, Name, ShortName) VALUES (@Biz1, N'Box', N'box');
    DECLARE @U2 INT = SCOPE_IDENTITY();

    INSERT INTO TblSuppliers (BusinessId, Name, Phone, Email)
    VALUES (@Biz1, N'Yangon Beverage Distribution', N'09-791234567', N'orders@ygnbev.com');
    DECLARE @Sup1 INT = SCOPE_IDENTITY();

    INSERT INTO TblProducts (BusinessId, CategoryId, UnitId, SupplierId, Sku, BarcodeValue, Name, CostPrice, SellingPrice, ExpiryDate, Specifications) VALUES
        (@Biz1, @Cat1, @U1, @Sup1, N'DRK-001', N'8851959132012', N'Coca-Cola 330ml Can',  1000, 1500, DATEADD(DAY, 120, GETUTCDATE()), N'330ml Original'),
        (@Biz1, @Cat1, @U1, @Sup1, N'DRK-002', N'8858998581018', N'Pepsi 330ml Can',      950,  1400, DATEADD(DAY, 18,  GETUTCDATE()), N'330ml Can'),
        (@Biz1, @Cat2, @U1, @Sup1, N'SNK-001', N'8850718801015', N'Lays Classic Potato',  1500, 2200, DATEADD(DAY, 60,  GETUTCDATE()), N'50g Original'),
        (@Biz1, @Cat3, @U2, @Sup1, N'HHD-001', N'8850006321011', N'Tissue Facial Box',    2200, 3000, NULL,                            N'200 Sheets');

    DECLARE @P1 INT = (SELECT Id FROM TblProducts WHERE Sku = N'DRK-001' AND BusinessId = @Biz1);
    DECLARE @P2 INT = (SELECT Id FROM TblProducts WHERE Sku = N'DRK-002' AND BusinessId = @Biz1);
    DECLARE @P3 INT = (SELECT Id FROM TblProducts WHERE Sku = N'SNK-001' AND BusinessId = @Biz1);
    DECLARE @P4 INT = (SELECT Id FROM TblProducts WHERE Sku = N'HHD-001' AND BusinessId = @Biz1);

    INSERT INTO TblLocationStocks (LocationId, ProductId, CurrentStock, MinThreshold) VALUES
        (@LocA, @P1, 12, 10),
        (@LocA, @P2, 5,  10),
        (@LocA, @P3, 30, 10),
        (@LocA, @P4, 0,  5),
        (@LocB, @P1, 85, 10),
        (@LocB, @P2, 42, 10),
        (@LocB, @P3, 18, 10),
        (@LocB, @P4, 24, 5),
        (@LocW, @P1, 250, 30),
        (@LocW, @P2, 180, 30),
        (@LocW, @P3, 120, 20),
        (@LocW, @P4, 90,  15);

    INSERT INTO TblLowStockAlerts (BusinessId, LocationId, ProductId, StockAtAlert, ThresholdAtAlert, Status) VALUES
        (@Biz1, @LocA, @P2, 5, 10, N'Active'),
        (@Biz1, @LocA, @P4, 0, 5,  N'Active');
END
GO
