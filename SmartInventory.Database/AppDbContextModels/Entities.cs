namespace SmartInventory.Database.AppDbContextModels;

public partial class TblBusiness
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string BusinessType { get; set; } = null!;
    public string Currency { get; set; } = "MMK";
    public bool EnableExpiryTracking { get; set; }
    public string? TelegramChatId { get; set; }
    public string? AlertEmailAddress { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual ICollection<TblCategory> TblCategories { get; set; } = new List<TblCategory>();
    public virtual ICollection<TblLocation> TblLocations { get; set; } = new List<TblLocation>();
    public virtual ICollection<TblLowStockAlert> TblLowStockAlerts { get; set; } = new List<TblLowStockAlert>();
    public virtual ICollection<TblProduct> TblProducts { get; set; } = new List<TblProduct>();
    public virtual ICollection<TblStockTransaction> TblStockTransactions { get; set; } = new List<TblStockTransaction>();
    public virtual ICollection<TblSupplier> TblSuppliers { get; set; } = new List<TblSupplier>();
    public virtual ICollection<TblUnit> TblUnits { get; set; } = new List<TblUnit>();
    public virtual ICollection<TblUser> TblUsers { get; set; } = new List<TblUser>();
}

public partial class TblLocation
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string Name { get; set; } = null!;
    public string? TelegramChatId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public virtual TblBusiness Business { get; set; } = null!;
    public virtual ICollection<TblLocationStock> TblLocationStocks { get; set; } = new List<TblLocationStock>();
    public virtual ICollection<TblLowStockAlert> TblLowStockAlerts { get; set; } = new List<TblLowStockAlert>();
    public virtual ICollection<TblStockTransaction> TblStockTransactions { get; set; } = new List<TblStockTransaction>();
    public virtual ICollection<TblUser> TblUsers { get; set; } = new List<TblUser>();
}

public partial class TblUser
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public int? LocationId { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Role { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public virtual TblBusiness Business { get; set; } = null!;
    public virtual TblLocation? Location { get; set; }
    public virtual ICollection<TblStockTransaction> TblStockTransactions { get; set; } = new List<TblStockTransaction>();
}

public partial class TblCategory
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string Name { get; set; } = null!;

    public virtual TblBusiness Business { get; set; } = null!;
    public virtual ICollection<TblProduct> TblProducts { get; set; } = new List<TblProduct>();
}

public partial class TblUnit
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string Name { get; set; } = null!;
    public string ShortName { get; set; } = null!;

    public virtual TblBusiness Business { get; set; } = null!;
    public virtual ICollection<TblProduct> TblProducts { get; set; } = new List<TblProduct>();
}

public partial class TblSupplier
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public string Name { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }

    public virtual TblBusiness Business { get; set; } = null!;
    public virtual ICollection<TblProduct> TblProducts { get; set; } = new List<TblProduct>();
}

public partial class TblProduct
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public int CategoryId { get; set; }
    public int UnitId { get; set; }
    public int? SupplierId { get; set; }
    public string Sku { get; set; } = null!;
    public string BarcodeValue { get; set; } = null!;
    public string Name { get; set; } = null!;
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Specifications { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public virtual TblBusiness Business { get; set; } = null!;
    public virtual TblCategory Category { get; set; } = null!;
    public virtual TblSupplier? Supplier { get; set; }
    public virtual TblUnit Unit { get; set; } = null!;
    public virtual ICollection<TblLocationStock> TblLocationStocks { get; set; } = new List<TblLocationStock>();
    public virtual ICollection<TblLowStockAlert> TblLowStockAlerts { get; set; } = new List<TblLowStockAlert>();
    public virtual ICollection<TblStockTransaction> TblStockTransactions { get; set; } = new List<TblStockTransaction>();
}

public partial class TblLocationStock
{
    public int Id { get; set; }
    public int LocationId { get; set; }
    public int ProductId { get; set; }
    public int CurrentStock { get; set; }
    public int MinThreshold { get; set; } = 10;
    public DateTime UpdatedAt { get; set; }

    public virtual TblLocation Location { get; set; } = null!;
    public virtual TblProduct Product { get; set; } = null!;
}

public partial class TblStockTransaction
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public int LocationId { get; set; }
    public int ProductId { get; set; }
    public int UserId { get; set; }
    public string TransactionType { get; set; } = null!;
    public string Reason { get; set; } = null!;
    public int Quantity { get; set; }
    public int StockBefore { get; set; }
    public int StockAfter { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual TblBusiness Business { get; set; } = null!;
    public virtual TblLocation Location { get; set; } = null!;
    public virtual TblProduct Product { get; set; } = null!;
    public virtual TblUser User { get; set; } = null!;
}

public partial class TblLowStockAlert
{
    public int Id { get; set; }
    public int BusinessId { get; set; }
    public int LocationId { get; set; }
    public int ProductId { get; set; }
    public int StockAtAlert { get; set; }
    public int ThresholdAtAlert { get; set; }
    public string Status { get; set; } = "Active";
    public bool TelegramSent { get; set; }
    public bool EmailSent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public virtual TblBusiness Business { get; set; } = null!;
    public virtual TblLocation Location { get; set; } = null!;
    public virtual TblProduct Product { get; set; } = null!;
}
