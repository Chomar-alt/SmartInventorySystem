namespace SmartInventory.Domain.DTOs;

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ExpectedRole { get; set; } = "Admin";
}

public class RegisterBusinessRequest
{
    public string BusinessName { get; set; } = string.Empty;
    public string BusinessType { get; set; } = "Retail";
    public string Currency { get; set; } = "MMK";
    public string DefaultBranchName { get; set; } = "Main Branch";
    public bool EnableExpiryTracking { get; set; }
    public string OwnerFullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? AlertEmailAddress { get; set; }
}

public class AuthenticatedUserDto
{
    public int UserId { get; set; }
    public int BusinessId { get; set; }
    public int? LocationId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string BusinessName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
}

public class NotificationSettings
{
    public string? TelegramBotToken { get; set; }
    public string? SmtpHost { get; set; }
    public int SmtpPort { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string? SmtpUser { get; set; }
    public string? SmtpPassword { get; set; }
    public string? SenderEmail { get; set; }
}
