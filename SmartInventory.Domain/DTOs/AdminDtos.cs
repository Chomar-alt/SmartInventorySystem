namespace SmartInventory.Domain.DTOs;

public class AdminDashboardDto
{
    public string BusinessName { get; set; } = string.Empty;
    public string Currency { get; set; } = "MMK";
    public bool EnableExpiryTracking { get; set; }
    public int TotalActiveSkus { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int ActiveAlertCount { get; set; }
    public List<DailyChartPointDto> Last7DaysChart { get; set; } = new();
    public List<BranchHealthDto> BranchSummaries { get; set; } = new();
    public List<ExpiringProductDto> ExpiringSoonItems { get; set; } = new();
}

public class BranchHealthDto
{
    public int LocationId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int StaffCount { get; set; }
    public int TotalUnits { get; set; }
    public decimal StockValue { get; set; }
    public int LowStockItems { get; set; }
    public int OutOfStockItems { get; set; }
}

public class ExpiringProductDto
{
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public int DaysLeft { get; set; }
    public int TotalStockAcrossBranches { get; set; }
}

public class WorkspaceSettingsDto
{
    public int BusinessId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BusinessType { get; set; } = string.Empty;
    public string Currency { get; set; } = "MMK";
    public bool EnableExpiryTracking { get; set; }
    public string? TelegramChatId { get; set; }
    public string? AlertEmailAddress { get; set; }
}

public class UserFormDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Password { get; set; }
    public string Role { get; set; } = "Staff";
    public int? LocationId { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ProductFormDto
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public int UnitId { get; set; }
    public int? SupplierId { get; set; }
    public string? Sku { get; set; }
    public string? BarcodeValue { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Specifications { get; set; }
    public bool IsActive { get; set; } = true;
    public List<BranchThresholdInputDto> BranchThresholds { get; set; } = new();
}

public class BranchThresholdInputDto
{
    public int LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public bool IsAssigned { get; set; } = true;
    public int InitialStock { get; set; }
    public int MinThreshold { get; set; } = 10;
}

public class ProductListItemDto
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string BarcodeValue { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string UnitShortName { get; set; } = string.Empty;
    public string? SupplierName { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Specifications { get; set; }
    public bool IsActive { get; set; }
    public int TotalStock { get; set; }
}

public class GlobalAlertItemDto
{
    public int AlertId { get; set; }
    public int LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int StockAtAlert { get; set; }
    public int ThresholdAtAlert { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool TelegramSent { get; set; }
    public bool EmailSent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public List<BranchStockSnapshotDto> OtherBranches { get; set; } = new();
}

public class StockoutForecastDto
{
    public string LocationName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int MinThreshold { get; set; }
    public double AvgDailyUsage30Days { get; set; }
    public int? EstimatedDaysLeft { get; set; }
    public int SuggestedReorderQty { get; set; }
}
