using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using SmartInventory.Domain.DTOs;

namespace SmartInventory.Domain.Services.Common;

public interface ITelegramAlertService
{
    Task<bool> SendLowStockAlertAsync(string? chatId, string businessName, string locationName, string productName, string sku, int currentStock, int minThreshold);
    Task<(bool Success, string Message)> SendTestMessageAsync(string? chatId, string businessName);
}

public interface IEmailAlertService
{
    Task<bool> SendLowStockEmailAsync(string? toEmail, string businessName, string locationName, string productName, string sku, int currentStock, int minThreshold);
    Task<(bool Success, string Message)> SendTestEmailAsync(string? toEmail, string businessName);
}

public class TelegramAlertService : ITelegramAlertService
{
    private readonly HttpClient _httpClient;
    private readonly NotificationSettings _settings;

    public TelegramAlertService(HttpClient httpClient, NotificationSettings settings)
    {
        _httpClient = httpClient;
        _settings = settings;
    }

    public async Task<bool> SendLowStockAlertAsync(
        string? chatId, string businessName, string locationName,
        string productName, string sku, int currentStock, int minThreshold)
    {
        if (string.IsNullOrWhiteSpace(_settings.TelegramBotToken) || string.IsNullOrWhiteSpace(chatId))
            return false;

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var resolvedChatId = await ResolveChatIdAsync(chatId, cts.Token);
            if (string.IsNullOrWhiteSpace(resolvedChatId))
                return false;

            var statusLabel = currentStock == 0 ? "OUT OF STOCK" : "LOW STOCK ALERT";
            var text = $"[{statusLabel}]\n" +
                       $"Business: {businessName}\n" +
                       $"Branch: {locationName}\n" +
                       $"Product: {productName} ({sku})\n" +
                       $"Remaining: {currentStock} (Min Threshold: {minThreshold})\n" +
                       $"Time (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm}";

            var url = $"https://api.telegram.org/bot{_settings.TelegramBotToken}/sendMessage";
            var response = await _httpClient.PostAsJsonAsync(url, new { chat_id = resolvedChatId, text }, cts.Token);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(bool Success, string Message)> SendTestMessageAsync(string? chatId, string businessName)
    {
        if (string.IsNullOrWhiteSpace(_settings.TelegramBotToken))
            return (false, "Telegram BotToken is not configured in appsettings.json.");
        if (string.IsNullOrWhiteSpace(chatId))
            return (false, "Please save a Telegram Chat ID first.");

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var resolvedChatId = await ResolveChatIdAsync(chatId, cts.Token);
            if (string.IsNullOrWhiteSpace(resolvedChatId))
                return (false, "Could not resolve Telegram Chat ID. Tap /start on the bot first or enter numeric Chat ID.");

            var url = $"https://api.telegram.org/bot{_settings.TelegramBotToken}/sendMessage";
            var text = $"[TEST ALERT] Smart Inventory connected successfully for {businessName}!";
            var response = await _httpClient.PostAsJsonAsync(url, new { chat_id = resolvedChatId, text }, cts.Token);
            return response.IsSuccessStatusCode
                ? (true, "Test Telegram message sent successfully!")
                : (false, $"Telegram API returned status {(int)response.StatusCode}. Verify BotToken and Chat ID.");
        }
        catch (Exception ex)
        {
            return (false, $"Telegram error: {ex.Message}");
        }
    }

    /// <summary>
    /// Supports numeric IDs ("5542310847"), Admin formatted strings ("@CML3303 (5542310847)"),
    /// and plain "@username" (resolved via Telegram getUpdates).
    /// </summary>
    private async Task<string?> ResolveChatIdAsync(string? raw, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var trimmed = raw.Trim();

        // Already a numeric chat ID (including negative group IDs)
        if (Regex.IsMatch(trimmed, @"^-?\d+$"))
            return trimmed;

        // Format saved by Admin UI: "@username (5542310847)"
        var parenMatch = Regex.Match(trimmed, @"\((-?\d+)\)");
        if (parenMatch.Success)
            return parenMatch.Groups[1].Value;

        // Plain @username -> attempt lookup via getUpdates
        var handle = trimmed.TrimStart('@');
        try
        {
            var updatesUrl = $"https://api.telegram.org/bot{_settings.TelegramBotToken}/getUpdates";
            using var doc = await _httpClient.GetFromJsonAsync<JsonDocument>(updatesUrl, ct);
            if (doc != null && doc.RootElement.TryGetProperty("result", out var results))
            {
                foreach (var item in results.EnumerateArray())
                {
                    if (item.TryGetProperty("message", out var msg) && msg.TryGetProperty("chat", out var chat))
                    {
                        if (chat.TryGetProperty("username", out var uname) &&
                            string.Equals(uname.GetString(), handle, StringComparison.OrdinalIgnoreCase) &&
                            chat.TryGetProperty("id", out var idProp))
                        {
                            return idProp.GetInt64().ToString();
                        }
                    }
                }
            }
        }
        catch { }

        return null;
    }
}

public class EmailAlertService : IEmailAlertService
{
    private readonly NotificationSettings _settings;

    public EmailAlertService(NotificationSettings settings)
    {
        _settings = settings;
    }

    public async Task<bool> SendLowStockEmailAsync(
        string? toEmail, string businessName, string locationName,
        string productName, string sku, int currentStock, int minThreshold)
    {
        if (!IsConfigured() || string.IsNullOrWhiteSpace(toEmail))
            return false;

        try
        {
            var statusLabel = currentStock == 0 ? "OUT OF STOCK" : "LOW STOCK ALERT";
            var subject = $"[{statusLabel}] {productName} ({sku}) - {locationName}";
            var body = $"Hello,\n\n" +
                       $"An automated inventory alert was triggered for {businessName}.\n\n" +
                       $"Branch: {locationName}\n" +
                       $"Product: {productName} ({sku})\n" +
                       $"Current Stock: {currentStock}\n" +
                       $"Minimum Threshold: {minThreshold}\n" +
                       $"Timestamp (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm}\n\n" +
                       $"Please check cross-branch availability or restock soon.\n" +
                       $"-- Smart Inventory Management System";

            await SendMailCoreAsync(toEmail.Trim(), subject, body);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(bool Success, string Message)> SendTestEmailAsync(string? toEmail, string businessName)
    {
        if (!IsConfigured())
            return (false, "Email SMTP settings are not configured in appsettings.json.");
        if (string.IsNullOrWhiteSpace(toEmail))
            return (false, "Please save an Alert Email Address first.");

        try
        {
            await SendMailCoreAsync(
                toEmail.Trim(),
                $"[TEST] Smart Inventory Email Alert - {businessName}",
                $"This is a test alert confirming SMTP email notifications are active for {businessName}.");
            return (true, $"Test email sent successfully to {toEmail}!");
        }
        catch (Exception ex)
        {
            return (false, $"SMTP Error: {ex.Message}");
        }
    }

    private bool IsConfigured() =>
        !string.IsNullOrWhiteSpace(_settings.SmtpHost) &&
        !string.IsNullOrWhiteSpace(_settings.SmtpUser) &&
        !string.IsNullOrWhiteSpace(_settings.SmtpPassword);

    private async Task SendMailCoreAsync(string toEmail, string subject, string body)
    {
        using var client = new SmtpClient(_settings.SmtpHost!, _settings.SmtpPort)
        {
            EnableSsl = _settings.EnableSsl,
            Timeout = 5000,
            Credentials = new NetworkCredential(_settings.SmtpUser, _settings.SmtpPassword)
        };
        var from = string.IsNullOrWhiteSpace(_settings.SenderEmail) ? _settings.SmtpUser! : _settings.SenderEmail;
        using var mail = new MailMessage(from, toEmail, subject, body);
        await client.SendMailAsync(mail);
    }
}
