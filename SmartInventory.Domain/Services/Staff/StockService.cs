using Microsoft.EntityFrameworkCore;
using SmartInventory.Database.AppDbContextModels;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Services.Common;

namespace SmartInventory.Domain.Services.Staff;

public interface IStockService
{
    Task<StockOperationResult> StockInAsync(int businessId, int userId, StockOperationRequest request);
    Task<StockOperationResult> StockOutAsync(int businessId, int userId, StockOperationRequest request);
    Task<StockOperationResult> AdjustStockAsync(int businessId, int userId, StockOperationRequest request);
}

public class StockService : IStockService
{
    private readonly AppDbContext _db;
    private readonly ITelegramAlertService _telegram;
    private readonly IEmailAlertService _email;

    public StockService(AppDbContext db, ITelegramAlertService telegram, IEmailAlertService email)
    {
        _db = db;
        _telegram = telegram;
        _email = email;
    }

    public async Task<StockOperationResult> StockInAsync(int businessId, int userId, StockOperationRequest request)
    {
        if (request.Quantity <= 0)
            return new StockOperationResult { Success = false, Message = "Quantity must be greater than 0." };

        var allowed = new[] { "Purchase", "TransferIn", "Return" };
        if (!allowed.Contains(request.Reason))
            return new StockOperationResult { Success = false, Message = "Invalid Stock-In reason." };

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var validLoc = await _db.TblLocations.AnyAsync(l => l.Id == request.LocationId && l.BusinessId == businessId && l.IsActive);
            var validProd = await _db.TblProducts.AnyAsync(p => p.Id == request.ProductId && p.BusinessId == businessId && p.IsActive);
            if (!validLoc || !validProd)
                return new StockOperationResult { Success = false, Message = "Invalid branch or product." };

            var locStock = await _db.TblLocationStocks
                .FirstOrDefaultAsync(s => s.LocationId == request.LocationId && s.ProductId == request.ProductId);

            if (locStock == null)
                return new StockOperationResult
                {
                    Success = false,
                    Message = "This product is not assigned to your branch. Ask Admin to assign it first."
                };

            var stockBefore = locStock.CurrentStock;
            locStock.CurrentStock += request.Quantity;
            locStock.UpdatedAt = DateTime.UtcNow;
            var stockAfter = locStock.CurrentStock;

            var log = new TblStockTransaction
            {
                BusinessId = businessId,
                LocationId = request.LocationId,
                ProductId = request.ProductId,
                UserId = userId,
                TransactionType = "IN",
                Reason = request.Reason,
                Quantity = request.Quantity,
                StockBefore = stockBefore,
                StockAfter = stockAfter,
                Notes = request.Notes?.Trim(),
                CreatedAt = DateTime.UtcNow
            };
            _db.TblStockTransactions.Add(log);

            var alertResolved = false;
            if (stockAfter > locStock.MinThreshold)
            {
                var openAlerts = await _db.TblLowStockAlerts
                    .Where(a => a.LocationId == request.LocationId
                             && a.ProductId == request.ProductId
                             && (a.Status == "Active" || a.Status == "Acknowledged"))
                    .ToListAsync();

                foreach (var alert in openAlerts)
                {
                    alert.Status = "Resolved";
                    alert.ResolvedAt = DateTime.UtcNow;
                    alertResolved = true;
                }
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return new StockOperationResult
            {
                Success = true,
                Message = $"Stock-In recorded (+{request.Quantity}). New stock: {stockAfter}.",
                StockBefore = stockBefore,
                StockAfter = stockAfter,
                AlertResolved = alertResolved,
                TransactionId = log.Id
            };
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return new StockOperationResult { Success = false, Message = $"Stock-In failed: {ex.Message}" };
        }
    }

    public Task<StockOperationResult> StockOutAsync(int businessId, int userId, StockOperationRequest request)
    {
        var allowed = new[] { "Sale", "Dispatch", "TransferOut" };
        if (!allowed.Contains(request.Reason))
            return Task.FromResult(new StockOperationResult { Success = false, Message = "Invalid Stock-Out reason." });

        return DeductInternalAsync(businessId, userId, request);
    }

    public Task<StockOperationResult> AdjustStockAsync(int businessId, int userId, StockOperationRequest request)
    {
        var allowed = new[] { "Damaged", "Expired", "Adjustment" };
        if (!allowed.Contains(request.Reason))
            return Task.FromResult(new StockOperationResult { Success = false, Message = "Invalid adjustment reason." });

        if (string.IsNullOrWhiteSpace(request.Notes))
            return Task.FromResult(new StockOperationResult { Success = false, Message = "Mandatory reason notes are required for write-offs/adjustments." });

        return DeductInternalAsync(businessId, userId, request);
    }

    private async Task<StockOperationResult> DeductInternalAsync(int businessId, int userId, StockOperationRequest request)
    {
        if (request.Quantity <= 0)
            return new StockOperationResult { Success = false, Message = "Quantity must be greater than 0." };

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var locStock = await _db.TblLocationStocks
                .Include(s => s.Location).ThenInclude(l => l.Business)
                .Include(s => s.Product)
                .FirstOrDefaultAsync(s => s.LocationId == request.LocationId
                                       && s.ProductId == request.ProductId
                                       && s.Location.BusinessId == businessId
                                       && s.Location.IsActive);

            if (locStock == null)
                return new StockOperationResult { Success = false, Message = "Stock record not found for this branch." };

            if (locStock.CurrentStock < request.Quantity)
                return new StockOperationResult
                {
                    Success = false,
                    Message = $"Insufficient stock! Available: {locStock.CurrentStock}, Requested: {request.Quantity}."
                };

            var stockBefore = locStock.CurrentStock;
            locStock.CurrentStock -= request.Quantity;
            locStock.UpdatedAt = DateTime.UtcNow;
            var stockAfter = locStock.CurrentStock;

            var log = new TblStockTransaction
            {
                BusinessId = businessId,
                LocationId = request.LocationId,
                ProductId = request.ProductId,
                UserId = userId,
                TransactionType = "OUT",
                Reason = request.Reason,
                Quantity = request.Quantity,
                StockBefore = stockBefore,
                StockAfter = stockAfter,
                Notes = request.Notes?.Trim(),
                CreatedAt = DateTime.UtcNow
            };
            _db.TblStockTransactions.Add(log);

            var lowStockTriggered = false;
            TblLowStockAlert? newAlert = null;

            if (stockAfter <= locStock.MinThreshold)
            {
                var hasActiveAlert = await _db.TblLowStockAlerts
                    .AnyAsync(a => a.LocationId == request.LocationId
                                && a.ProductId == request.ProductId
                                && a.Status == "Active");

                if (!hasActiveAlert)
                {
                    newAlert = new TblLowStockAlert
                    {
                        BusinessId = businessId,
                        LocationId = request.LocationId,
                        ProductId = request.ProductId,
                        StockAtAlert = stockAfter,
                        ThresholdAtAlert = locStock.MinThreshold,
                        Status = "Active",
                        TelegramSent = false,
                        EmailSent = false,
                        CreatedAt = DateTime.UtcNow
                    };
                    _db.TblLowStockAlerts.Add(newAlert);
                    lowStockTriggered = true;
                }
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            var tgSent = false;
            var mailSent = false;
            if (newAlert != null)
            {
                var biz = locStock.Location.Business;
                var targetEmail = biz.AlertEmailAddress;
                if (string.IsNullOrWhiteSpace(targetEmail))
                {
                    targetEmail = await _db.TblUsers
                        .Where(u => u.BusinessId == businessId && u.Role == "Admin" && u.IsActive)
                        .Select(u => u.Email)
                        .FirstOrDefaultAsync();
                }

                var targetChatId = !string.IsNullOrWhiteSpace(locStock.Location.TelegramChatId)
                    ? locStock.Location.TelegramChatId
                    : biz.TelegramChatId;

                var tgTask = _telegram.SendLowStockAlertAsync(
                    targetChatId, biz.Name, locStock.Location.Name,
                    locStock.Product.Name, locStock.Product.Sku, stockAfter, locStock.MinThreshold);
                var mailTask = _email.SendLowStockEmailAsync(
                    targetEmail, biz.Name, locStock.Location.Name,
                    locStock.Product.Name, locStock.Product.Sku, stockAfter, locStock.MinThreshold);

                await Task.WhenAll(tgTask, mailTask);
                tgSent = tgTask.Result;
                mailSent = mailTask.Result;

                if (tgSent || mailSent)
                {
                    newAlert.TelegramSent = tgSent;
                    newAlert.EmailSent = mailSent;
                    await _db.SaveChangesAsync();
                }
            }

            return new StockOperationResult
            {
                Success = true,
                Message = $"Stock deducted (-{request.Quantity}). Remaining stock: {stockAfter}.",
                StockBefore = stockBefore,
                StockAfter = stockAfter,
                LowStockTriggered = lowStockTriggered,
                TelegramSent = tgSent,
                EmailSent = mailSent,
                TransactionId = log.Id
            };
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return new StockOperationResult { Success = false, Message = $"Stock operation failed: {ex.Message}" };
        }
    }
}
