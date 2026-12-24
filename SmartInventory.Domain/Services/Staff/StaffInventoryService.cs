using Microsoft.EntityFrameworkCore;
using SmartInventory.Database.AppDbContextModels;
using SmartInventory.Domain.DTOs;

namespace SmartInventory.Domain.Services.Staff;

public interface IStaffInventoryService
{
    Task<StaffDashboardDto> GetDashboardAsync(int businessId, int locationId);
    Task<List<BranchInventoryItemDto>> GetBranchInventoryAsync(int businessId, int locationId, string? search, int? categoryId, string? status);
    Task<List<TblCategory>> GetCategoriesAsync(int businessId);
    Task<CrossBranchProductDto?> LookupByCodeAsync(int businessId, int currentLocationId, string code);
    Task<List<CrossBranchProductDto>> GetCrossBranchComparisonAsync(int businessId, int currentLocationId, string? search, bool lowOnly);
    Task<List<TransactionLogItemDto>> GetBranchTransactionsAsync(int businessId, int locationId, DateTime? fromDate, DateTime? toDate, string? type, string? reason, string? search);
    Task<List<GlobalAlertItemDto>> GetBranchAlertsAsync(int businessId, int locationId);
    Task<StaffProfileDto?> GetProfileAsync(int userId);
}

public class StaffInventoryService : IStaffInventoryService
{
    private readonly AppDbContext _db;

    public StaffInventoryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<StaffDashboardDto> GetDashboardAsync(int businessId, int locationId)
    {
        var location = await _db.TblLocations.AsNoTracking()
            .Include(l => l.Business)
            .FirstOrDefaultAsync(l => l.Id == locationId && l.BusinessId == businessId);

        var items = await GetBranchInventoryAsync(businessId, locationId, null, null, null);
        var todayUtc = DateTime.UtcNow.Date;
        var sevenDaysAgo = todayUtc.AddDays(-6);

        var recentTx = await _db.TblStockTransactions.AsNoTracking()
            .Where(t => t.BusinessId == businessId && t.LocationId == locationId && t.CreatedAt >= sevenDaysAgo)
            .ToListAsync();

        var chart = new List<DailyChartPointDto>();
        for (int i = 0; i < 7; i++)
        {
            var day = sevenDaysAgo.AddDays(i);
            var dayTx = recentTx.Where(t => t.CreatedAt.Date == day);
            chart.Add(new DailyChartPointDto
            {
                DateLabel = day.ToString("dd MMM"),
                StockInQty = dayTx.Where(t => t.TransactionType == "IN").Sum(t => t.Quantity),
                StockOutQty = dayTx.Where(t => t.TransactionType == "OUT").Sum(t => t.Quantity)
            });
        }

        var activeAlerts = await _db.TblLowStockAlerts
            .CountAsync(a => a.BusinessId == businessId && a.LocationId == locationId && a.Status == "Active");

        return new StaffDashboardDto
        {
            BusinessName = location?.Business.Name ?? "Smart Inventory",
            BranchName = location?.Name ?? "Branch",
            Currency = location?.Business.Currency ?? "MMK",
            TotalProducts = items.Count,
            TotalStockValue = items.Sum(x => x.CurrentStock * x.CostPrice),
            LowStockCount = items.Count(x => x.CurrentStock > 0 && x.CurrentStock <= x.MinThreshold),
            OutOfStockCount = items.Count(x => x.CurrentStock == 0),
            TodayStockIn = recentTx.Where(t => t.CreatedAt.Date == todayUtc && t.TransactionType == "IN").Sum(t => t.Quantity),
            TodayStockOut = recentTx.Where(t => t.CreatedAt.Date == todayUtc && t.TransactionType == "OUT").Sum(t => t.Quantity),
            ActiveAlertCount = activeAlerts,
            LowStockItems = items.Where(x => x.CurrentStock <= x.MinThreshold).OrderBy(x => x.CurrentStock).ToList(),
            Last7DaysChart = chart
        };
    }

    public async Task<List<BranchInventoryItemDto>> GetBranchInventoryAsync(
        int businessId, int locationId, string? search, int? categoryId, string? status)
    {
        var query = _db.TblLocationStocks.AsNoTracking()
            .Include(s => s.Product).ThenInclude(p => p.Category)
            .Include(s => s.Product).ThenInclude(p => p.Unit)
            .Where(s => s.LocationId == locationId && s.Product.BusinessId == businessId && s.Product.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => s.Product.Name.Contains(term)
                                  || s.Product.Sku.Contains(term)
                                  || s.Product.BarcodeValue.Contains(term));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
            query = query.Where(s => s.Product.CategoryId == categoryId.Value);

        if (status == "Low")
            query = query.Where(s => s.CurrentStock > 0 && s.CurrentStock <= s.MinThreshold);
        else if (status == "Out")
            query = query.Where(s => s.CurrentStock == 0);
        else if (status == "InStock")
            query = query.Where(s => s.CurrentStock > s.MinThreshold);

        return await query
            .OrderBy(s => s.Product.Name)
            .Select(s => new BranchInventoryItemDto
            {
                ProductId = s.ProductId,
                Sku = s.Product.Sku,
                BarcodeValue = s.Product.BarcodeValue,
                ProductName = s.Product.Name,
                CategoryName = s.Product.Category.Name,
                UnitShortName = s.Product.Unit.ShortName,
                CostPrice = s.Product.CostPrice,
                SellingPrice = s.Product.SellingPrice,
                CurrentStock = s.CurrentStock,
                MinThreshold = s.MinThreshold,
                ExpiryDate = s.Product.ExpiryDate,
                Specifications = s.Product.Specifications
            })
            .ToListAsync();
    }

    public Task<List<TblCategory>> GetCategoriesAsync(int businessId) =>
        _db.TblCategories.AsNoTracking().Where(c => c.BusinessId == businessId).OrderBy(c => c.Name).ToListAsync();

    public async Task<CrossBranchProductDto?> LookupByCodeAsync(int businessId, int currentLocationId, string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var term = code.Trim();

        var product = await _db.TblProducts.AsNoTracking()
            .Include(p => p.Unit)
            .FirstOrDefaultAsync(p => p.BusinessId == businessId && p.IsActive
                                   && (p.BarcodeValue == term || p.Sku == term || p.Name.Contains(term)));

        if (product == null) return null;

        var locations = await _db.TblLocations.AsNoTracking()
            .Where(l => l.BusinessId == businessId && l.IsActive)
            .OrderBy(l => l.Name)
            .ToListAsync();

        var stocks = await _db.TblLocationStocks.AsNoTracking()
            .Where(s => s.ProductId == product.Id)
            .ToListAsync();

        var snapshots = locations.Select(loc =>
        {
            var st = stocks.FirstOrDefault(s => s.LocationId == loc.Id);
            return new BranchStockSnapshotDto
            {
                LocationId = loc.Id,
                LocationName = loc.Name,
                CurrentStock = st?.CurrentStock ?? 0,
                MinThreshold = st?.MinThreshold ?? 10,
                IsCurrentBranch = loc.Id == currentLocationId,
                IsAssigned = st != null
            };
        }).ToList();

        var own = snapshots.FirstOrDefault(s => s.IsCurrentBranch);
        return new CrossBranchProductDto
        {
            ProductId = product.Id,
            Sku = product.Sku,
            BarcodeValue = product.BarcodeValue,
            ProductName = product.Name,
            UnitShortName = product.Unit.ShortName,
            OwnBranchAssigned = own?.IsAssigned ?? false,
            OwnBranchStock = own?.CurrentStock ?? 0,
            OwnBranchThreshold = own?.MinThreshold ?? 10,
            BranchStocks = snapshots
        };
    }

    public async Task<List<CrossBranchProductDto>> GetCrossBranchComparisonAsync(
        int businessId, int currentLocationId, string? search, bool lowOnly)
    {
        var locations = await _db.TblLocations.AsNoTracking()
            .Where(l => l.BusinessId == businessId && l.IsActive)
            .OrderBy(l => l.Id == currentLocationId ? 0 : 1)
            .ThenBy(l => l.Name)
            .ToListAsync();

        var prodQuery = _db.TblProducts.AsNoTracking()
            .Include(p => p.Unit)
            .Where(p => p.BusinessId == businessId && p.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            prodQuery = prodQuery.Where(p => p.Name.Contains(term) || p.Sku.Contains(term) || p.BarcodeValue.Contains(term));
        }

        var products = await prodQuery.OrderBy(p => p.Name).ToListAsync();
        var prodIds = products.Select(p => p.Id).ToList();

        var stocks = await _db.TblLocationStocks.AsNoTracking()
            .Where(s => prodIds.Contains(s.ProductId))
            .ToListAsync();

        var result = new List<CrossBranchProductDto>();
        foreach (var p in products)
        {
            var snapshots = locations.Select(loc =>
            {
                var st = stocks.FirstOrDefault(s => s.LocationId == loc.Id && s.ProductId == p.Id);
                return new BranchStockSnapshotDto
                {
                    LocationId = loc.Id,
                    LocationName = loc.Name,
                    CurrentStock = st?.CurrentStock ?? 0,
                    MinThreshold = st?.MinThreshold ?? 10,
                    IsCurrentBranch = loc.Id == currentLocationId,
                    IsAssigned = st != null
                };
            }).ToList();

            var own = snapshots.FirstOrDefault(s => s.IsCurrentBranch);
            var ownStock = own?.CurrentStock ?? 0;
            var ownMin = own?.MinThreshold ?? 10;

            if (lowOnly && (!(own?.IsAssigned ?? false) || ownStock > ownMin)) continue;

            result.Add(new CrossBranchProductDto
            {
                ProductId = p.Id,
                Sku = p.Sku,
                BarcodeValue = p.BarcodeValue,
                ProductName = p.Name,
                UnitShortName = p.Unit.ShortName,
                OwnBranchAssigned = own?.IsAssigned ?? false,
                OwnBranchStock = ownStock,
                OwnBranchThreshold = ownMin,
                BranchStocks = snapshots
            });
        }

        return result;
    }

    public async Task<List<TransactionLogItemDto>> GetBranchTransactionsAsync(
        int businessId, int locationId, DateTime? fromDate, DateTime? toDate, string? type, string? reason, string? search)
    {
        var query = _db.TblStockTransactions.AsNoTracking()
            .Include(t => t.Location)
            .Include(t => t.Product)
            .Include(t => t.User)
            .Where(t => t.BusinessId == businessId && t.LocationId == locationId);

        if (fromDate.HasValue)
            query = query.Where(t => t.CreatedAt >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(t => t.CreatedAt < toDate.Value.Date.AddDays(1));

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(t => t.TransactionType == type);

        if (!string.IsNullOrWhiteSpace(reason))
            query = query.Where(t => t.Reason == reason);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t => t.Product.Name.Contains(term) || t.Product.Sku.Contains(term) || (t.Notes != null && t.Notes.Contains(term)));
        }

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Take(200)
            .Select(t => new TransactionLogItemDto
            {
                Id = t.Id,
                CreatedAt = t.CreatedAt,
                LocationName = t.Location.Name,
                ProductName = t.Product.Name,
                Sku = t.Product.Sku,
                UserName = t.User.FullName,
                TransactionType = t.TransactionType,
                Reason = t.Reason,
                Quantity = t.Quantity,
                StockBefore = t.StockBefore,
                StockAfter = t.StockAfter,
                Notes = t.Notes
            })
            .ToListAsync();
    }

    public async Task<List<GlobalAlertItemDto>> GetBranchAlertsAsync(int businessId, int locationId)
    {
        var alerts = await _db.TblLowStockAlerts.AsNoTracking()
            .Include(a => a.Location)
            .Include(a => a.Product)
            .Where(a => a.BusinessId == businessId && a.LocationId == locationId)
            .OrderByDescending(a => a.CreatedAt)
            .Take(50)
            .ToListAsync();

        var stocks = await _db.TblLocationStocks.AsNoTracking()
            .Where(s => s.LocationId == locationId)
            .ToDictionaryAsync(s => s.ProductId, s => s.CurrentStock);

        return alerts.Select(a => new GlobalAlertItemDto
        {
            AlertId = a.Id,
            LocationId = a.LocationId,
            LocationName = a.Location.Name,
            ProductId = a.ProductId,
            ProductName = a.Product.Name,
            Sku = a.Product.Sku,
            CurrentStock = stocks.TryGetValue(a.ProductId, out var cur) ? cur : a.StockAtAlert,
            StockAtAlert = a.StockAtAlert,
            ThresholdAtAlert = a.ThresholdAtAlert,
            Status = a.Status,
            TelegramSent = a.TelegramSent,
            EmailSent = a.EmailSent,
            CreatedAt = a.CreatedAt,
            ResolvedAt = a.ResolvedAt
        }).ToList();
    }

    public async Task<StaffProfileDto?> GetProfileAsync(int userId)
    {
        var user = await _db.TblUsers.AsNoTracking()
            .Include(u => u.Business)
            .Include(u => u.Location)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return null;

        return new StaffProfileDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            BusinessName = user.Business.Name,
            BranchName = user.Location?.Name ?? "All Branches"
        };
    }
}
