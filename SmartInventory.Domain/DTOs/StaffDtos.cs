namespace SmartInventory.Domain.DTOs;

public class StockOperationRequest
{
    public int LocationId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class StockOperationResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int StockBefore { get; set; }
    public int StockAfter { get; set; }
    public bool LowStockTriggered { get; set; }
    public bool AlertResolved { get; set; }
    public bool TelegramSent { get; set; }
    public bool EmailSent { get; set; }
    public int? TransactionId { get; set; }
}

public class StaffDashboardDto
{
    public string BusinessName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string Currency { get; set; } = "MMK";
    public int TotalProducts { get; set; }
    public decimal TotalStockValue { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int TodayStockIn { get; set; }
    public int TodayStockOut { get; set; }
    public int ActiveAlertCount { get; set; }
    public List<BranchInventoryItemDto> LowStockItems { get; set; } = new();
    public List<DailyChartPointDto> Last7DaysChart { get; set; } = new();
}

public class DailyChartPointDto
{
    public string DateLabel { get; set; } = string.Empty;
    public int StockInQty { get; set; }
    public int StockOutQty { get; set; }
}

public class BranchInventoryItemDto
{
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string BarcodeValue { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string UnitShortName { get; set; } = string.Empty;
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public int CurrentStock { get; set; }
    public int MinThreshold { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Specifications { get; set; }
    public string Status => CurrentStock == 0 ? "Out of Stock"
                          : CurrentStock <= MinThreshold ? "Low Stock"
                          : "In Stock";
}

public class BranchStockSnapshotDto
{
    public int LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int MinThreshold { get; set; }
    public bool IsCurrentBranch { get; set; }
    public bool IsAssigned { get; set; } = true;
    public string Status => !IsAssigned ? "Not Assigned"
                          : CurrentStock == 0 ? "Out of Stock"
                          : CurrentStock <= MinThreshold ? "Low Stock"
                          : "In Stock";
}

public class CrossBranchProductDto
{
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string BarcodeValue { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string UnitShortName { get; set; } = string.Empty;
    public bool OwnBranchAssigned { get; set; } = true;
    public int OwnBranchStock { get; set; }
    public int OwnBranchThreshold { get; set; }
    public List<BranchStockSnapshotDto> BranchStocks { get; set; } = new();
}

public class TransactionLogItemDto
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int StockBefore { get; set; }
    public int StockAfter { get; set; }
    public string? Notes { get; set; }
}

public class StaffProfileDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string BusinessName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
}
