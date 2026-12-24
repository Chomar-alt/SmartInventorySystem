using Microsoft.EntityFrameworkCore;
using SmartInventory.Database.AppDbContextModels;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Helpers;

namespace SmartInventory.Domain.Services.Common;

public interface IAuthService
{
    Task<(bool Success, string Message, AuthenticatedUserDto? User)> LoginAsync(LoginRequest request);
    Task<(bool Success, string Message, AuthenticatedUserDto? User)> RegisterBusinessAsync(RegisterBusinessRequest request);
    Task<(bool Success, string Message)> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;

    public AuthService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(bool Success, string Message, AuthenticatedUserDto? User)> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return (false, "Email and password are required.", null);

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.TblUsers
            .Include(u => u.Business)
            .Include(u => u.Location)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

        if (user == null || !user.IsActive)
            return (false, "Invalid credentials or account disabled.", null);

        if (!PasswordHelper.VerifyPassword(request.Password, user.PasswordHash))
            return (false, "Invalid email or password.", null);

        if (!string.IsNullOrWhiteSpace(request.ExpectedRole) &&
            !string.Equals(user.Role, request.ExpectedRole, StringComparison.OrdinalIgnoreCase))
        {
            return (false, $"This is a {user.Role} account. Please switch to the {user.Role} Login tab.", null);
        }

        if (user.Role == "Staff" && (user.LocationId == null || user.Location == null || !user.Location.IsActive))
            return (false, "Your assigned branch is inactive. Contact your administrator.", null);

        return (true, "Login successful.", new AuthenticatedUserDto
        {
            UserId = user.Id,
            BusinessId = user.BusinessId,
            LocationId = user.LocationId,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            BusinessName = user.Business.Name,
            BranchName = user.Location?.Name ?? "All Branches"
        });
    }

    public async Task<(bool Success, string Message, AuthenticatedUserDto? User)> RegisterBusinessAsync(RegisterBusinessRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.BusinessName) || string.IsNullOrWhiteSpace(request.OwnerFullName) ||
            string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return (false, "Please fill in all required fields.", null);

        if (request.Password.Length < 6)
            return (false, "Password must be at least 6 characters.", null);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.TblUsers.AnyAsync(u => u.Email.ToLower() == email))
            return (false, "An account with this email already exists.", null);

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var biz = new TblBusiness
            {
                Name = request.BusinessName.Trim(),
                BusinessType = string.IsNullOrWhiteSpace(request.BusinessType) ? "General Retail" : request.BusinessType.Trim(),
                Currency = string.IsNullOrWhiteSpace(request.Currency) ? "MMK" : request.Currency.Trim().ToUpperInvariant(),
                EnableExpiryTracking = request.EnableExpiryTracking,
                AlertEmailAddress = string.IsNullOrWhiteSpace(request.AlertEmailAddress) ? email : request.AlertEmailAddress.Trim(),
                CreatedAt = DateTime.UtcNow
            };
            _db.TblBusinesses.Add(biz);
            await _db.SaveChangesAsync();

            var defaultBranch = new TblLocation
            {
                BusinessId = biz.Id,
                Name = string.IsNullOrWhiteSpace(request.DefaultBranchName) ? "Main Branch" : request.DefaultBranchName.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            _db.TblLocations.Add(defaultBranch);

            // Seed starter units & categories so business can start immediately
            _db.TblUnits.AddRange(
                new TblUnit { BusinessId = biz.Id, Name = "Piece", ShortName = "pcs" },
                new TblUnit { BusinessId = biz.Id, Name = "Box", ShortName = "box" },
                new TblUnit { BusinessId = biz.Id, Name = "Pack", ShortName = "pack" }
            );
            _db.TblCategories.Add(new TblCategory { BusinessId = biz.Id, Name = "General" });

            var owner = new TblUser
            {
                BusinessId = biz.Id,
                LocationId = null,
                FullName = request.OwnerFullName.Trim(),
                Email = email,
                PasswordHash = PasswordHelper.HashPassword(request.Password),
                Role = "Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            _db.TblUsers.Add(owner);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, "Business workspace created successfully.", new AuthenticatedUserDto
            {
                UserId = owner.Id,
                BusinessId = biz.Id,
                LocationId = null,
                FullName = owner.FullName,
                Email = owner.Email,
                Role = owner.Role,
                BusinessName = biz.Name,
                BranchName = "All Branches"
            });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return (false, $"Registration failed: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message)> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            return (false, "New password must be at least 6 characters.");

        var user = await _db.TblUsers.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return (false, "User account not found.");

        if (!PasswordHelper.VerifyPassword(currentPassword, user.PasswordHash))
            return (false, "Current password is incorrect.");

        user.PasswordHash = PasswordHelper.HashPassword(newPassword);
        await _db.SaveChangesAsync();
        return (true, "Password changed successfully.");
    }
}
