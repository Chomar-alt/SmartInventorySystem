using Microsoft.EntityFrameworkCore;
using SmartInventory.Database.AppDbContextModels;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Helpers;
using SmartInventory.Domain.Services.Common;

namespace SmartInventory.Domain.Services.Admin;

public interface IAdminService
{
    // 1. Settings
    Task<WorkspaceSettingsDto?> GetSettingsAsync(int businessId);
    Task<(bool Success, string Message)> UpdateSettingsAsync(WorkspaceSettingsDto dto);

    // 2. Executive Dashboard
    Task<AdminDashboardDto> GetExecutiveDashboardAsync(int businessId);

    // 3. Locations
    Task<List<BranchHealthDto>> GetBranchesAsync(int businessId);
    Task<(bool Success, string Message)> SaveBranchAsync(int businessId, int id, string name, bool isActive, bool copyExistingProducts = false);
    Task<(bool Success, string Message)> ToggleBranchActiveAsync(int businessId, int locationId);

    // 4. Staff Users
    Task<List<TblUser>> GetUsersAsync(int businessId);
    Task<List<TblLocation>> GetActiveLocationsAsync(int businessId);
    Task<(bool Success, string Message)> SaveUserAsync(int businessId, UserFormDto dto);
    Task<(bool Success, string Message)> ResetUserPasswordAsync(int businessId, int userId, string newPassword);
    Task<(bool Success, string Message)> ToggleUserActiveAsync(int businessId, int userId, int currentAdminId);

    // 5. Master Data
    Task<List<TblCategory>> GetCategoriesAsync(int businessId);
    Task<(bool Success, string Message)> SaveCategoryAsync(int businessId, int id, string name);
    Task<(bool Success, string Message)> DeleteCategoryAsync(int businessId, int id);
    Task<List<TblUnit>> GetUnitsAsync(int businessId);
    Task<(bool Success, string Message)> SaveUnitAsync(int businessId, int id, string name, string shortName);
    Task<(bool Success, string Message)> DeleteUnitAsync(int businessId, int id);
    Task<List<TblSupplier>> GetSuppliersAsync(int businessId);
    Task<(bool Success, string Message)> SaveSupplierAsync(int businessId, int id, string name, string? phone, string? email);
    Task<(bool Success, string Message)> DeleteSupplierAsync(int businessId, int id);

    // 6. Products & Barcode
    Task<List<ProductListItemDto>> GetProductsAsync(int businessId, string? search, int? categoryId);
    Task<ProductFormDto> GetProductFormAsync(int businessId, int? productId);
    Task<(bool Success, string Message)> SaveProductAsync(int businessId, ProductFormDto dto);
    Task<(bool Success, string Message)> ToggleProductActiveAsync(int businessId, int productId);

    // 7. Global Alerts
    Task<List<GlobalAlertItemDto>> GetGlobalAlertsAsync(int businessId, string? status, int? locationId);
    Task<(bool Success, string Message)> UpdateAlertStatusAsync(int businessId, int alertId, string newStatus);
    Task<(bool Success, string Message)> RetryAlertNotificationsAsync(int businessId, int alertId);

    // 8. Audit Log & Forecast
    Task<List<TransactionLogItemDto>> GetGlobalTransactionsAsync(int businessId, int? locationId, DateTime? fromDate, DateTime? toDate, string? type, string? search);
    Task<List<StockoutForecastDto>> GetStockoutForecastAsync(int businessId, int? locationId);
}

public class AdminService : IAdminService
{
    private readonly AppDbContext _db;
    private readonly ITelegramAlertService _telegram;
    private readonly IEmailAlertService _email;

    public AdminService(AppDbContext db, ITelegramAlertService telegram, IEmailAlertService email)
    {
        _db = db;
        _telegram = telegram;
        _email = email;
    }

    public async Task<WorkspaceSettingsDto?> GetSettingsAsync(int businessId)
    {
        var b = await _db.TblBusinesses.FirstOrDefaultAsync(x => x.Id == businessId);
        if (b == null) return null;
        return new WorkspaceSettingsDto
        {
            BusinessId = b.Id,
            Name = b.Name,
            BusinessType = b.BusinessType,
            Currency = b.Currency,
            EnableExpiryTracking = b.EnableExpiryTracking,
            TelegramChatId = b.TelegramChatId,
            AlertEmailAddress = b.AlertEmailAddress
        };
    }

    public async Task<(bool Success, string Message)> UpdateSettingsAsync(WorkspaceSettingsDto dto)
    {
        var b = await _db.TblBusinesses.FirstOrDefaultAsync(x => x.Id == dto.BusinessId);
        if (b == null) return (false, "Business not found.");

        b.Name = dto.Name.Trim();
        b.BusinessType = dto.BusinessType.Trim();
        b.Currency = string.IsNullOrWhiteSpace(dto.Currency) ? "MMK" : dto.Currency.Trim().ToUpperInvariant();
        b.EnableExpiryTracking = dto.EnableExpiryTracking;
        b.TelegramChatId = string.IsNullOrWhiteSpace(dto.TelegramChatId) ? null : dto.TelegramChatId.Trim();
        b.AlertEmailAddress = string.IsNullOrWhiteSpace(dto.AlertEmailAddress) ? null : dto.AlertEmailAddress.Trim();
        await _db.SaveChangesAsync();
        return (true, "Workspace settings saved.");
    }

    public async Task<AdminDashboardDto> GetExecutiveDashboardAsync(int businessId)
    {
        var biz = await _db.TblBusinesses.FirstOrDefaultAsync(b => b.Id == businessId);
        var branches = await GetBranchesAsync(businessId);
        var activeSkus = await _db.TblProducts.CountAsync(p => p.BusinessId == businessId && p.IsActive);

        var allStocks = await _db.TblLocationStocks
            .Include(s => s.Product)
            .Include(s => s.Location)
            .Where(s => s.Product.BusinessId == businessId && s.Product.IsActive && s.Location.IsActive)
            .ToListAsync();

        var activeAlerts = await _db.TblLowStockAlerts
            .CountAsync(a => a.BusinessId == businessId && a.Status == "Active");

        var todayUtc = DateTime.UtcNow.Date;
        var sevenDaysAgo = todayUtc.AddDays(-6);
        var recentTx = await _db.TblStockTransactions
            .Where(t => t.BusinessId == businessId && t.CreatedAt >= sevenDaysAgo)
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

        var expiring = new List<ExpiringProductDto>();
        if (biz?.EnableExpiryTracking == true)
        {
            var cutoff = todayUtc.AddDays(30);
            var expProds = await _db.TblProducts
                .Where(p => p.BusinessId == businessId && p.IsActive && p.ExpiryDate != null && p.ExpiryDate <= cutoff)
                .OrderBy(p => p.ExpiryDate)
                .ToListAsync();

            foreach (var p in expProds)
            {
                var totalQty = allStocks.Where(s => s.ProductId == p.Id).Sum(s => s.CurrentStock);
                expiring.Add(new ExpiringProductDto
                {
                    ProductId = p.Id,
                    Sku = p.Sku,
                    ProductName = p.Name,
                    ExpiryDate = p.ExpiryDate!.Value,
                    DaysLeft = (int)(p.ExpiryDate.Value.Date - todayUtc).TotalDays,
                    TotalStockAcrossBranches = totalQty
                });
            }
        }

        return new AdminDashboardDto
        {
            BusinessName = biz?.Name ?? "Smart Inventory",
            Currency = biz?.Currency ?? "MMK",
            EnableExpiryTracking = biz?.EnableExpiryTracking ?? false,
            TotalActiveSkus = activeSkus,
            TotalInventoryValue = allStocks.Sum(s => s.CurrentStock * s.Product.CostPrice),
            LowStockCount = allStocks.Count(s => s.CurrentStock > 0 && s.CurrentStock <= s.MinThreshold),
            OutOfStockCount = allStocks.Count(s => s.CurrentStock == 0),
            ActiveAlertCount = activeAlerts,
            Last7DaysChart = chart,
            BranchSummaries = branches,
            ExpiringSoonItems = expiring
        };
    }

    public async Task<List<BranchHealthDto>> GetBranchesAsync(int businessId)
    {
        var locations = await _db.TblLocations
            .Where(l => l.BusinessId == businessId)
            .OrderBy(l => l.Name)
            .ToListAsync();

        var stocks = await _db.TblLocationStocks
            .Include(s => s.Product)
            .Where(s => s.Product.BusinessId == businessId && s.Product.IsActive)
            .ToListAsync();

        var users = await _db.TblUsers
            .Where(u => u.BusinessId == businessId && u.Role == "Staff" && u.IsActive)
            .ToListAsync();

        return locations.Select(loc =>
        {
            var locStocks = stocks.Where(s => s.LocationId == loc.Id).ToList();
            return new BranchHealthDto
            {
                LocationId = loc.Id,
                BranchName = loc.Name,
                IsActive = loc.IsActive,
                StaffCount = users.Count(u => u.LocationId == loc.Id),
                TotalUnits = locStocks.Sum(s => s.CurrentStock),
                StockValue = locStocks.Sum(s => s.CurrentStock * s.Product.CostPrice),
                LowStockItems = locStocks.Count(s => s.CurrentStock > 0 && s.CurrentStock <= s.MinThreshold),
                OutOfStockItems = locStocks.Count(s => s.CurrentStock == 0)
            };
        }).ToList();
    }

    public async Task<(bool Success, string Message)> SaveBranchAsync(int businessId, int id, string name, bool isActive, bool copyExistingProducts = false)
    {
        if (string.IsNullOrWhiteSpace(name)) return (false, "Branch name is required.");

        if (id == 0)
        {
            var loc = new TblLocation { BusinessId = businessId, Name = name.Trim(), IsActive = isActive, CreatedAt = DateTime.UtcNow };
            _db.TblLocations.Add(loc);
            await _db.SaveChangesAsync();

            if (copyExistingProducts)
            {
                var productIds = await _db.TblProducts.Where(p => p.BusinessId == businessId).Select(p => p.Id).ToListAsync();
                foreach (var pid in productIds)
                {
                    _db.TblLocationStocks.Add(new TblLocationStock
                    {
                        LocationId = loc.Id,
                        ProductId = pid,
                        CurrentStock = 0,
                        MinThreshold = 10,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
                await _db.SaveChangesAsync();
                return (true, $"Branch '{loc.Name}' created and initialized with {productIds.Count} products.");
            }

            return (true, $"Branch '{loc.Name}' created. Assign products to it under Products & Barcodes.");
        }

        var existing = await _db.TblLocations.FirstOrDefaultAsync(l => l.Id == id && l.BusinessId == businessId);
        if (existing == null) return (false, "Branch not found.");
        existing.Name = name.Trim();
        existing.IsActive = isActive;
        await _db.SaveChangesAsync();
        return (true, "Branch updated.");
    }

    public async Task<(bool Success, string Message)> ToggleBranchActiveAsync(int businessId, int locationId)
    {
        var loc = await _db.TblLocations.FirstOrDefaultAsync(l => l.Id == locationId && l.BusinessId == businessId);
        if (loc == null) return (false, "Branch not found.");
        loc.IsActive = !loc.IsActive;
        await _db.SaveChangesAsync();
        return (true, $"Branch '{loc.Name}' is now {(loc.IsActive ? "Active" : "Inactive")}.");
    }

    public Task<List<TblUser>> GetUsersAsync(int businessId) =>
        _db.TblUsers.Include(u => u.Location).Where(u => u.BusinessId == businessId).OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync();

    public Task<List<TblLocation>> GetActiveLocationsAsync(int businessId) =>
        _db.TblLocations.Where(l => l.BusinessId == businessId && l.IsActive).OrderBy(l => l.Name).ToListAsync();

    public async Task<(bool Success, string Message)> SaveUserAsync(int businessId, UserFormDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Email))
            return (false, "Full name and email are required.");

        if (dto.Role != "Admin" && dto.Role != "Staff")
            return (false, "Role must be Admin or Staff.");

        if (dto.Role == "Staff" && !dto.LocationId.HasValue)
            return (false, "Staff accounts must be assigned to a branch.");

        var email = dto.Email.Trim().ToLowerInvariant();
        if (dto.Id == 0)
        {
            if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
                return (false, "Password must be at least 6 characters.");

            if (await _db.TblUsers.AnyAsync(u => u.Email.ToLower() == email))
                return (false, "This email is already in use.");

            _db.TblUsers.Add(new TblUser
            {
                BusinessId = businessId,
                LocationId = dto.Role == "Admin" ? null : dto.LocationId,
                FullName = dto.FullName.Trim(),
                Email = email,
                PasswordHash = PasswordHelper.HashPassword(dto.Password),
                Role = dto.Role,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            return (true, $"User '{dto.FullName}' created.");
        }

        var existing = await _db.TblUsers.FirstOrDefaultAsync(u => u.Id == dto.Id && u.BusinessId == businessId);
        if (existing == null) return (false, "User not found.");

        if (await _db.TblUsers.AnyAsync(u => u.Email.ToLower() == email && u.Id != dto.Id))
            return (false, "Another user already has this email.");

        existing.FullName = dto.FullName.Trim();
        existing.Email = email;
        existing.Role = dto.Role;
        existing.LocationId = dto.Role == "Admin" ? null : dto.LocationId;
        existing.IsActive = dto.IsActive;
        await _db.SaveChangesAsync();
        return (true, "User updated.");
    }

    public async Task<(bool Success, string Message)> ResetUserPasswordAsync(int businessId, int userId, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            return (false, "Password must be at least 6 characters.");
        var user = await _db.TblUsers.FirstOrDefaultAsync(u => u.Id == userId && u.BusinessId == businessId);
        if (user == null) return (false, "User not found.");
        user.PasswordHash = PasswordHelper.HashPassword(newPassword);
        await _db.SaveChangesAsync();
        return (true, $"Password reset for {user.FullName}.");
    }

    public async Task<(bool Success, string Message)> ToggleUserActiveAsync(int businessId, int userId, int currentAdminId)
    {
        if (userId == currentAdminId) return (false, "You cannot deactivate your own account.");
        var user = await _db.TblUsers.FirstOrDefaultAsync(u => u.Id == userId && u.BusinessId == businessId);
        if (user == null) return (false, "User not found.");
        user.IsActive = !user.IsActive;
        await _db.SaveChangesAsync();
        return (true, $"User '{user.FullName}' is now {(user.IsActive ? "Active" : "Inactive")}.");
    }

    public Task<List<TblCategory>> GetCategoriesAsync(int businessId) =>
        _db.TblCategories.Where(c => c.BusinessId == businessId).OrderBy(c => c.Name).ToListAsync();

    public async Task<(bool Success, string Message)> SaveCategoryAsync(int businessId, int id, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return (false, "Category name is required.");
        if (id == 0)
        {
            _db.TblCategories.Add(new TblCategory { BusinessId = businessId, Name = name.Trim() });
        }
        else
        {
            var cat = await _db.TblCategories.FirstOrDefaultAsync(c => c.Id == id && c.BusinessId == businessId);
            if (cat == null) return (false, "Category not found.");
            cat.Name = name.Trim();
        }
        await _db.SaveChangesAsync();
        return (true, "Category saved.");
    }

    public async Task<(bool Success, string Message)> DeleteCategoryAsync(int businessId, int id)
    {
        var cat = await _db.TblCategories.FirstOrDefaultAsync(c => c.Id == id && c.BusinessId == businessId);
        if (cat == null) return (false, "Category not found.");
        if (await _db.TblProducts.AnyAsync(p => p.CategoryId == id))
            return (false, "Cannot delete category because products are currently using it.");
        _db.TblCategories.Remove(cat);
        await _db.SaveChangesAsync();
        return (true, "Category deleted.");
    }

    public Task<List<TblUnit>> GetUnitsAsync(int businessId) =>
        _db.TblUnits.Where(u => u.BusinessId == businessId).OrderBy(u => u.Name).ToListAsync();

    public async Task<(bool Success, string Message)> SaveUnitAsync(int businessId, int id, string name, string shortName)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(shortName))
            return (false, "Unit name and short name are required.");
        if (id == 0)
        {
            _db.TblUnits.Add(new TblUnit { BusinessId = businessId, Name = name.Trim(), ShortName = shortName.Trim() });
        }
        else
        {
            var u = await _db.TblUnits.FirstOrDefaultAsync(x => x.Id == id && x.BusinessId == businessId);
            if (u == null) return (false, "Unit not found.");
            u.Name = name.Trim();
            u.ShortName = shortName.Trim();
        }
        await _db.SaveChangesAsync();
        return (true, "Unit saved.");
    }

    public async Task<(bool Success, string Message)> DeleteUnitAsync(int businessId, int id)
    {
        var u = await _db.TblUnits.FirstOrDefaultAsync(x => x.Id == id && x.BusinessId == businessId);
        if (u == null) return (false, "Unit not found.");
        if (await _db.TblProducts.AnyAsync(p => p.UnitId == id))
            return (false, "Cannot delete unit because products are currently using it.");
        _db.TblUnits.Remove(u);
        await _db.SaveChangesAsync();
        return (true, "Unit deleted.");
    }

    public Task<List<TblSupplier>> GetSuppliersAsync(int businessId) =>
        _db.TblSuppliers.Where(s => s.BusinessId == businessId).OrderBy(s => s.Name).ToListAsync();

    public async Task<(bool Success, string Message)> SaveSupplierAsync(int businessId, int id, string name, string? phone, string? email)
    {
        if (string.IsNullOrWhiteSpace(name)) return (false, "Supplier name is required.");
        if (id == 0)
        {
            _db.TblSuppliers.Add(new TblSupplier { BusinessId = businessId, Name = name.Trim(), Phone = phone?.Trim(), Email = email?.Trim() });
        }
        else
        {
            var s = await _db.TblSuppliers.FirstOrDefaultAsync(x => x.Id == id && x.BusinessId == businessId);
            if (s == null) return (false, "Supplier not found.");
            s.Name = name.Trim();
            s.Phone = phone?.Trim();
            s.Email = email?.Trim();
        }
        await _db.SaveChangesAsync();
        return (true, "Supplier saved.");
    }

    public async Task<(bool Success, string Message)> DeleteSupplierAsync(int businessId, int id)
    {
        var s = await _db.TblSuppliers.FirstOrDefaultAsync(x => x.Id == id && x.BusinessId == businessId);
        if (s == null) return (false, "Supplier not found.");
        if (await _db.TblProducts.AnyAsync(p => p.SupplierId == id))
            return (false, "Cannot delete supplier because products are linked to it.");
        _db.TblSuppliers.Remove(s);
        await _db.SaveChangesAsync();
        return (true, "Supplier deleted.");
    }

    public async Task<List<ProductListItemDto>> GetProductsAsync(int businessId, string? search, int? categoryId)
    {
        var query = _db.TblProducts
            .Include(p => p.Category)
            .Include(p => p.Unit)
            .Include(p => p.Supplier)
            .Include(p => p.TblLocationStocks)
            .Where(p => p.BusinessId == businessId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.Name.Contains(term) || p.Sku.Contains(term) || p.BarcodeValue.Contains(term));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        return await query
            .OrderByDescending(p => p.Id)
            .Select(p => new ProductListItemDto
            {
                Id = p.Id,
                Sku = p.Sku,
                BarcodeValue = p.BarcodeValue,
                Name = p.Name,
                CategoryName = p.Category.Name,
                UnitShortName = p.Unit.ShortName,
                SupplierName = p.Supplier != null ? p.Supplier.Name : null,
                CostPrice = p.CostPrice,
                SellingPrice = p.SellingPrice,
                ExpiryDate = p.ExpiryDate,
                Specifications = p.Specifications,
                IsActive = p.IsActive,
                TotalStock = p.TblLocationStocks.Sum(s => s.CurrentStock)
            })
            .ToListAsync();
    }

    public async Task<ProductFormDto> GetProductFormAsync(int businessId, int? productId)
    {
        var locations = await _db.TblLocations.Where(l => l.BusinessId == businessId).OrderBy(l => l.Name).ToListAsync();

        if (!productId.HasValue || productId.Value == 0)
        {
            return new ProductFormDto
            {
                IsActive = true,
                BranchThresholds = locations.Select(l => new BranchThresholdInputDto
                {
                    LocationId = l.Id,
                    LocationName = l.Name,
                    IsAssigned = false,
                    InitialStock = 0,
                    MinThreshold = 10
                }).ToList()
            };
        }

        var prod = await _db.TblProducts.FirstOrDefaultAsync(p => p.Id == productId.Value && p.BusinessId == businessId);
        if (prod == null) return new ProductFormDto();

        var existingStocks = await _db.TblLocationStocks.Where(s => s.ProductId == prod.Id).ToListAsync();

        return new ProductFormDto
        {
            Id = prod.Id,
            CategoryId = prod.CategoryId,
            UnitId = prod.UnitId,
            SupplierId = prod.SupplierId,
            Sku = prod.Sku,
            BarcodeValue = prod.BarcodeValue,
            Name = prod.Name,
            CostPrice = prod.CostPrice,
            SellingPrice = prod.SellingPrice,
            ExpiryDate = prod.ExpiryDate,
            Specifications = prod.Specifications,
            IsActive = prod.IsActive,
            BranchThresholds = locations.Select(l =>
            {
                var st = existingStocks.FirstOrDefault(s => s.LocationId == l.Id);
                return new BranchThresholdInputDto
                {
                    LocationId = l.Id,
                    LocationName = l.Name,
                    IsAssigned = st != null,
                    InitialStock = st?.CurrentStock ?? 0,
                    MinThreshold = st?.MinThreshold ?? 10
                };
            }).ToList()
        };
    }

    public async Task<(bool Success, string Message)> SaveProductAsync(int businessId, ProductFormDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.CategoryId <= 0 || dto.UnitId <= 0)
            return (false, "Product name, category, and unit are required.");

        var sku = string.IsNullOrWhiteSpace(dto.Sku)
            ? $"SKU-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(1000, 9999)}"
            : dto.Sku.Trim().ToUpperInvariant();

        var barcode = string.IsNullOrWhiteSpace(dto.BarcodeValue)
            ? GenerateEan13()
            : dto.BarcodeValue.Trim();

        if (dto.Id == 0)
        {
            if (await _db.TblProducts.AnyAsync(p => p.BusinessId == businessId && p.Sku == sku))
                return (false, $"SKU '{sku}' already exists.");

            var selectedBranches = dto.BranchThresholds.Where(b => b.IsAssigned).ToList();
            if (!selectedBranches.Any())
                return (false, "Please assign this product to at least one branch.");

            var validLocIds = await _db.TblLocations
                .Where(l => l.BusinessId == businessId)
                .Select(l => l.Id)
                .ToHashSetAsync();

            var prod = new TblProduct
            {
                BusinessId = businessId,
                CategoryId = dto.CategoryId,
                UnitId = dto.UnitId,
                SupplierId = dto.SupplierId > 0 ? dto.SupplierId : null,
                Sku = sku,
                BarcodeValue = barcode,
                Name = dto.Name.Trim(),
                CostPrice = dto.CostPrice,
                SellingPrice = dto.SellingPrice,
                ExpiryDate = dto.ExpiryDate,
                Specifications = dto.Specifications?.Trim(),
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };
            _db.TblProducts.Add(prod);
            await _db.SaveChangesAsync();

            foreach (var input in selectedBranches.Where(b => validLocIds.Contains(b.LocationId)))
            {
                _db.TblLocationStocks.Add(new TblLocationStock
                {
                    LocationId = input.LocationId,
                    ProductId = prod.Id,
                    CurrentStock = Math.Max(0, input.InitialStock),
                    MinThreshold = Math.Max(0, input.MinThreshold),
                    UpdatedAt = DateTime.UtcNow
                });
            }
            await _db.SaveChangesAsync();
            return (true, $"Product '{prod.Name}' created for {selectedBranches.Count} branch(es) (SKU: {sku}, Barcode: {barcode}).");
        }

        var existing = await _db.TblProducts.FirstOrDefaultAsync(p => p.Id == dto.Id && p.BusinessId == businessId);
        if (existing == null) return (false, "Product not found.");

        if (await _db.TblProducts.AnyAsync(p => p.BusinessId == businessId && p.Sku == sku && p.Id != dto.Id))
            return (false, $"Another product already uses SKU '{sku}'.");

        existing.CategoryId = dto.CategoryId;
        existing.UnitId = dto.UnitId;
        existing.SupplierId = dto.SupplierId > 0 ? dto.SupplierId : null;
        existing.Sku = sku;
        existing.BarcodeValue = barcode;
        existing.Name = dto.Name.Trim();
        existing.CostPrice = dto.CostPrice;
        existing.SellingPrice = dto.SellingPrice;
        existing.ExpiryDate = dto.ExpiryDate;
        existing.Specifications = dto.Specifications?.Trim();
        existing.IsActive = dto.IsActive;

        foreach (var b in dto.BranchThresholds)
        {
            var st = await _db.TblLocationStocks.FirstOrDefaultAsync(s => s.LocationId == b.LocationId && s.ProductId == existing.Id);
            if (b.IsAssigned)
            {
                if (st == null)
                {
                    _db.TblLocationStocks.Add(new TblLocationStock
                    {
                        LocationId = b.LocationId,
                        ProductId = existing.Id,
                        CurrentStock = Math.Max(0, b.InitialStock),
                        MinThreshold = Math.Max(0, b.MinThreshold),
                        UpdatedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    st.MinThreshold = Math.Max(0, b.MinThreshold);
                    st.UpdatedAt = DateTime.UtcNow;
                }
            }
            else if (st != null && st.CurrentStock == 0)
            {
                _db.TblLocationStocks.Remove(st);
            }
        }

        await _db.SaveChangesAsync();
        return (true, "Product and branch thresholds updated.");
    }

    public async Task<(bool Success, string Message)> ToggleProductActiveAsync(int businessId, int productId)
    {
        var p = await _db.TblProducts.FirstOrDefaultAsync(x => x.Id == productId && x.BusinessId == businessId);
        if (p == null) return (false, "Product not found.");
        p.IsActive = !p.IsActive;
        await _db.SaveChangesAsync();
        return (true, $"Product '{p.Name}' is now {(p.IsActive ? "Active" : "Inactive")}.");
    }

    public async Task<List<GlobalAlertItemDto>> GetGlobalAlertsAsync(int businessId, string? status, int? locationId)
    {
        var query = _db.TblLowStockAlerts
            .Include(a => a.Location)
            .Include(a => a.Product)
            .Where(a => a.BusinessId == businessId);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(a => a.Status == status);
        if (locationId.HasValue && locationId.Value > 0)
            query = query.Where(a => a.LocationId == locationId.Value);

        var alerts = await query.OrderByDescending(a => a.CreatedAt).Take(100).ToListAsync();
        var prodIds = alerts.Select(a => a.ProductId).Distinct().ToList();

        var allStocks = await _db.TblLocationStocks
            .Include(s => s.Location)
            .Where(s => prodIds.Contains(s.ProductId) && s.Location.BusinessId == businessId && s.Location.IsActive)
            .ToListAsync();

        return alerts.Select(a =>
        {
            var cur = allStocks.FirstOrDefault(s => s.LocationId == a.LocationId && s.ProductId == a.ProductId);
            var others = allStocks
                .Where(s => s.ProductId == a.ProductId && s.LocationId != a.LocationId)
                .Select(s => new BranchStockSnapshotDto
                {
                    LocationId = s.LocationId,
                    LocationName = s.Location.Name,
                    CurrentStock = s.CurrentStock,
                    MinThreshold = s.MinThreshold
                }).ToList();

            return new GlobalAlertItemDto
            {
                AlertId = a.Id,
                LocationId = a.LocationId,
                LocationName = a.Location.Name,
                ProductId = a.ProductId,
                ProductName = a.Product.Name,
                Sku = a.Product.Sku,
                CurrentStock = cur?.CurrentStock ?? a.StockAtAlert,
                StockAtAlert = a.StockAtAlert,
                ThresholdAtAlert = a.ThresholdAtAlert,
                Status = a.Status,
                TelegramSent = a.TelegramSent,
                EmailSent = a.EmailSent,
                CreatedAt = a.CreatedAt,
                ResolvedAt = a.ResolvedAt,
                OtherBranches = others
            };
        }).ToList();
    }

    public async Task<(bool Success, string Message)> UpdateAlertStatusAsync(int businessId, int alertId, string newStatus)
    {
        var alert = await _db.TblLowStockAlerts.FirstOrDefaultAsync(a => a.Id == alertId && a.BusinessId == businessId);
        if (alert == null) return (false, "Alert not found.");
        alert.Status = newStatus;
        if (newStatus == "Resolved") alert.ResolvedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, $"Alert #{alert.Id} marked as {newStatus}.");
    }

    public async Task<(bool Success, string Message)> RetryAlertNotificationsAsync(int businessId, int alertId)
    {
        var alert = await _db.TblLowStockAlerts
            .Include(a => a.Business)
            .Include(a => a.Location)
            .Include(a => a.Product)
            .FirstOrDefaultAsync(a => a.Id == alertId && a.BusinessId == businessId);

        if (alert == null) return (false, "Alert not found.");

        var curStock = await _db.TblLocationStocks
            .Where(s => s.LocationId == alert.LocationId && s.ProductId == alert.ProductId)
            .Select(s => s.CurrentStock)
            .FirstOrDefaultAsync();

        var tgOk = await _telegram.SendLowStockAlertAsync(
            alert.Business.TelegramChatId, alert.Business.Name, alert.Location.Name,
            alert.Product.Name, alert.Product.Sku, curStock, alert.ThresholdAtAlert);

        var targetEmail = alert.Business.AlertEmailAddress ?? await _db.TblUsers
            .Where(u => u.BusinessId == businessId && u.Role == "Admin" && u.IsActive)
            .Select(u => u.Email).FirstOrDefaultAsync();

        var mailOk = await _email.SendLowStockEmailAsync(
            targetEmail, alert.Business.Name, alert.Location.Name,
            alert.Product.Name, alert.Product.Sku, curStock, alert.ThresholdAtAlert);

        if (tgOk) alert.TelegramSent = true;
        if (mailOk) alert.EmailSent = true;
        await _db.SaveChangesAsync();

        return (tgOk || mailOk, $"Retry complete — Telegram: {(tgOk ? "Sent" : "Not Sent")}, Email: {(mailOk ? "Sent" : "Not Sent")}.");
    }

    public async Task<List<TransactionLogItemDto>> GetGlobalTransactionsAsync(
        int businessId, int? locationId, DateTime? fromDate, DateTime? toDate, string? type, string? search)
    {
        var query = _db.TblStockTransactions
            .Include(t => t.Location)
            .Include(t => t.Product)
            .Include(t => t.User)
            .Where(t => t.BusinessId == businessId);

        if (locationId.HasValue && locationId.Value > 0)
            query = query.Where(t => t.LocationId == locationId.Value);
        if (fromDate.HasValue)
            query = query.Where(t => t.CreatedAt >= fromDate.Value.Date);
        if (toDate.HasValue)
            query = query.Where(t => t.CreatedAt < toDate.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(t => t.TransactionType == type);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t => t.Product.Name.Contains(term) || t.Product.Sku.Contains(term) || t.User.FullName.Contains(term));
        }

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Take(300)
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

    public async Task<List<StockoutForecastDto>> GetStockoutForecastAsync(int businessId, int? locationId)
    {
        var stockQuery = _db.TblLocationStocks
            .Include(s => s.Location)
            .Include(s => s.Product)
            .Where(s => s.Product.BusinessId == businessId && s.Product.IsActive && s.Location.IsActive);

        if (locationId.HasValue && locationId.Value > 0)
            stockQuery = stockQuery.Where(s => s.LocationId == locationId.Value);

        var stocks = await stockQuery.ToListAsync();
        var since = DateTime.UtcNow.AddDays(-30);

        var outs = await _db.TblStockTransactions
            .Where(t => t.BusinessId == businessId && t.TransactionType == "OUT" && t.CreatedAt >= since)
            .GroupBy(t => new { t.LocationId, t.ProductId })
            .Select(g => new { g.Key.LocationId, g.Key.ProductId, TotalOut = g.Sum(x => x.Quantity) })
            .ToListAsync();

        var list = new List<StockoutForecastDto>();
        foreach (var s in stocks)
        {
            var out30 = outs.FirstOrDefault(o => o.LocationId == s.LocationId && o.ProductId == s.ProductId)?.TotalOut ?? 0;
            var avgDaily = Math.Round(out30 / 30.0, 2);
            int? daysLeft = avgDaily > 0 ? (int)Math.Floor(s.CurrentStock / avgDaily) : null;
            var targetStock = Math.Max(s.MinThreshold * 2, (int)Math.Ceiling(avgDaily * 14));
            var suggested = Math.Max(0, targetStock - s.CurrentStock);

            list.Add(new StockoutForecastDto
            {
                LocationName = s.Location.Name,
                Sku = s.Product.Sku,
                ProductName = s.Product.Name,
                CurrentStock = s.CurrentStock,
                MinThreshold = s.MinThreshold,
                AvgDailyUsage30Days = avgDaily,
                EstimatedDaysLeft = daysLeft,
                SuggestedReorderQty = suggested
            });
        }

        return list.OrderBy(x => x.EstimatedDaysLeft ?? 9999).ThenBy(x => x.CurrentStock).ToList();
    }

    private static string GenerateEan13()
    {
        // Generate valid 13-digit EAN-13 barcode with check digit
        var digits = new int[12];
        digits[0] = 8; digits[1] = 8; digits[2] = 5;
        for (int i = 3; i < 12; i++) digits[i] = Random.Shared.Next(0, 10);
        int sum = 0;
        for (int i = 0; i < 12; i++) sum += digits[i] * (i % 2 == 0 ? 1 : 3);
        int check = (10 - (sum % 10)) % 10;
        return string.Concat(digits) + check;
    }
}
