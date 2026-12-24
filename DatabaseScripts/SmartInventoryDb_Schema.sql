USE SmartInventoryDB;
GO

-- 1. TblBusinesses
CREATE TABLE TblBusinesses (
    Id                    INT             IDENTITY(1,1) NOT NULL,
    Name                  NVARCHAR(150)   NOT NULL,
    BusinessType          NVARCHAR(100)   NOT NULL,
    Currency              NVARCHAR(10)    NOT NULL DEFAULT N'MMK',
    EnableExpiryTracking  BIT             NOT NULL DEFAULT 0,
    TelegramChatId        NVARCHAR(100)   NULL,
    AlertEmailAddress     NVARCHAR(150)   NULL,
    CreatedAt             DATETIME2(7)    NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT PK_TblBusinesses PRIMARY KEY (Id)
);
GO

-- 2. TblLocations
CREATE TABLE TblLocations (
    Id            INT             IDENTITY(1,1) NOT NULL,
    BusinessId    INT             NOT NULL,
    Name          NVARCHAR(150)   NOT NULL,
    TelegramChatId NVARCHAR(100)  NULL,
    IsActive      BIT             NOT NULL DEFAULT 1,
    CreatedAt     DATETIME2(7)    NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT PK_TblLocations PRIMARY KEY (Id),
    CONSTRAINT FK_TblLocations_TblBusinesses FOREIGN KEY (BusinessId)
        REFERENCES TblBusinesses (Id) ON DELETE NO ACTION
);
GO

-- 3. TblUsers
CREATE TABLE TblUsers (
    Id            INT             IDENTITY(1,1) NOT NULL,
    BusinessId    INT             NOT NULL,
    LocationId    INT             NULL,
    FullName      NVARCHAR(150)   NOT NULL,
    Email         NVARCHAR(150)   NOT NULL,
    PasswordHash  NVARCHAR(500)   NOT NULL,
    Role          NVARCHAR(20)    NOT NULL,
    IsActive      BIT             NOT NULL DEFAULT 1,
    CreatedAt     DATETIME2(7)    NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT PK_TblUsers PRIMARY KEY (Id),
    CONSTRAINT UQ_TblUsers_Email UNIQUE (Email),
    CONSTRAINT CK_TblUsers_Role CHECK (Role IN (N'Admin', N'Staff')),
    CONSTRAINT FK_TblUsers_TblBusinesses FOREIGN KEY (BusinessId)
        REFERENCES TblBusinesses (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblUsers_TblLocations FOREIGN KEY (LocationId)
        REFERENCES TblLocations (Id) ON DELETE NO ACTION
);
GO

-- 4. TblCategories
CREATE TABLE TblCategories (
    Id            INT             IDENTITY(1,1) NOT NULL,
    BusinessId    INT             NOT NULL,
    Name          NVARCHAR(100)   NOT NULL,

    CONSTRAINT PK_TblCategories PRIMARY KEY (Id),
    CONSTRAINT FK_TblCategories_TblBusinesses FOREIGN KEY (BusinessId)
        REFERENCES TblBusinesses (Id) ON DELETE NO ACTION
);
GO

-- 5. TblUnits
CREATE TABLE TblUnits (
    Id            INT             IDENTITY(1,1) NOT NULL,
    BusinessId    INT             NOT NULL,
    Name          NVARCHAR(50)    NOT NULL,
    ShortName     NVARCHAR(20)    NOT NULL,

    CONSTRAINT PK_TblUnits PRIMARY KEY (Id),
    CONSTRAINT FK_TblUnits_TblBusinesses FOREIGN KEY (BusinessId)
        REFERENCES TblBusinesses (Id) ON DELETE NO ACTION
);
GO

-- 6. TblSuppliers
CREATE TABLE TblSuppliers (
    Id            INT             IDENTITY(1,1) NOT NULL,
    BusinessId    INT             NOT NULL,
    Name          NVARCHAR(150)   NOT NULL,
    Phone         NVARCHAR(50)    NULL,
    Email         NVARCHAR(150)   NULL,

    CONSTRAINT PK_TblSuppliers PRIMARY KEY (Id),
    CONSTRAINT FK_TblSuppliers_TblBusinesses FOREIGN KEY (BusinessId)
        REFERENCES TblBusinesses (Id) ON DELETE NO ACTION
);
GO

-- 7. TblProducts
CREATE TABLE TblProducts (
    Id                INT             IDENTITY(1,1) NOT NULL,
    BusinessId        INT             NOT NULL,
    CategoryId        INT             NOT NULL,
    UnitId            INT             NOT NULL,
    SupplierId        INT             NULL,
    Sku               NVARCHAR(100)   NOT NULL,
    BarcodeValue      NVARCHAR(150)   NOT NULL,
    Name              NVARCHAR(200)   NOT NULL,
    CostPrice         DECIMAL(18,2)   NOT NULL DEFAULT 0,
    SellingPrice      DECIMAL(18,2)   NOT NULL DEFAULT 0,
    ExpiryDate        DATETIME2(7)    NULL,
    Specifications    NVARCHAR(300)   NULL,
    IsActive          BIT             NOT NULL DEFAULT 1,
    CreatedAt         DATETIME2(7)    NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT PK_TblProducts PRIMARY KEY (Id),
    CONSTRAINT UQ_TblProducts_Business_Sku UNIQUE (BusinessId, Sku),
    CONSTRAINT FK_TblProducts_TblBusinesses FOREIGN KEY (BusinessId)
        REFERENCES TblBusinesses (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblProducts_TblCategories FOREIGN KEY (CategoryId)
        REFERENCES TblCategories (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblProducts_TblUnits FOREIGN KEY (UnitId)
        REFERENCES TblUnits (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblProducts_TblSuppliers FOREIGN KEY (SupplierId)
        REFERENCES TblSuppliers (Id) ON DELETE NO ACTION
);
GO

-- 8. TblLocationStocks
CREATE TABLE TblLocationStocks (
    Id            INT             IDENTITY(1,1) NOT NULL,
    LocationId    INT             NOT NULL,
    ProductId     INT             NOT NULL,
    CurrentStock  INT             NOT NULL DEFAULT 0,
    MinThreshold  INT             NOT NULL DEFAULT 10,
    UpdatedAt     DATETIME2(7)    NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT PK_TblLocationStocks PRIMARY KEY (Id),
    CONSTRAINT UQ_TblLocationStocks_Location_Product UNIQUE (LocationId, ProductId),
    CONSTRAINT CK_TblLocationStocks_CurrentStock CHECK (CurrentStock >= 0),
    CONSTRAINT CK_TblLocationStocks_MinThreshold CHECK (MinThreshold >= 0),
    CONSTRAINT FK_TblLocationStocks_TblLocations FOREIGN KEY (LocationId)
        REFERENCES TblLocations (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblLocationStocks_TblProducts FOREIGN KEY (ProductId)
        REFERENCES TblProducts (Id) ON DELETE NO ACTION
);
GO

-- 9. TblStockTransactions
CREATE TABLE TblStockTransactions (
    Id                INT             IDENTITY(1,1) NOT NULL,
    BusinessId        INT             NOT NULL,
    LocationId        INT             NOT NULL,
    ProductId         INT             NOT NULL,
    UserId            INT             NOT NULL,
    TransactionType   NVARCHAR(10)    NOT NULL,
    Reason            NVARCHAR(30)    NOT NULL,
    Quantity          INT             NOT NULL,
    StockBefore       INT             NOT NULL,
    StockAfter        INT             NOT NULL,
    Notes             NVARCHAR(300)   NULL,
    CreatedAt         DATETIME2(7)    NOT NULL DEFAULT GETUTCDATE(),

    CONSTRAINT PK_TblStockTransactions PRIMARY KEY (Id),
    CONSTRAINT CK_TblStockTransactions_Type CHECK (TransactionType IN (N'IN', N'OUT')),
    CONSTRAINT CK_TblStockTransactions_Qty CHECK (Quantity > 0),
    CONSTRAINT FK_TblStockTransactions_TblBusinesses FOREIGN KEY (BusinessId)
        REFERENCES TblBusinesses (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblStockTransactions_TblLocations FOREIGN KEY (LocationId)
        REFERENCES TblLocations (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblStockTransactions_TblProducts FOREIGN KEY (ProductId)
        REFERENCES TblProducts (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblStockTransactions_TblUsers FOREIGN KEY (UserId)
        REFERENCES TblUsers (Id) ON DELETE NO ACTION
);
GO

-- 10. TblLowStockAlerts
CREATE TABLE TblLowStockAlerts (
    Id                INT             IDENTITY(1,1) NOT NULL,
    BusinessId        INT             NOT NULL,
    LocationId        INT             NOT NULL,
    ProductId         INT             NOT NULL,
    StockAtAlert      INT             NOT NULL,
    ThresholdAtAlert  INT             NOT NULL,
    Status            NVARCHAR(20)    NOT NULL DEFAULT N'Active',
    TelegramSent      BIT             NOT NULL DEFAULT 0,
    EmailSent         BIT             NOT NULL DEFAULT 0,
    CreatedAt         DATETIME2(7)    NOT NULL DEFAULT GETUTCDATE(),
    ResolvedAt        DATETIME2(7)    NULL,

    CONSTRAINT PK_TblLowStockAlerts PRIMARY KEY (Id),
    CONSTRAINT CK_TblLowStockAlerts_Status CHECK (Status IN (N'Active', N'Acknowledged', N'Resolved')),
    CONSTRAINT FK_TblLowStockAlerts_TblBusinesses FOREIGN KEY (BusinessId)
        REFERENCES TblBusinesses (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblLowStockAlerts_TblLocations FOREIGN KEY (LocationId)
        REFERENCES TblLocations (Id) ON DELETE NO ACTION,
    CONSTRAINT FK_TblLowStockAlerts_TblProducts FOREIGN KEY (ProductId)
        REFERENCES TblProducts (Id) ON DELETE NO ACTION
);
GO

-- Indexes
CREATE NONCLUSTERED INDEX IX_TblStockTransactions_Business_CreatedAt
    ON TblStockTransactions (BusinessId ASC, CreatedAt DESC);
GO

CREATE NONCLUSTERED INDEX IX_TblLowStockAlerts_Business_Status
    ON TblLowStockAlerts (BusinessId ASC, Status ASC);
GO
