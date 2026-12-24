using Microsoft.AspNetCore.Http;

namespace SmartInventory.Web.Helpers;

public static class UiLang
{
    public const string CookieName = "si_lang";

    public static bool IsMyanmar(HttpRequest request) =>
        string.Equals(request.Cookies[CookieName], "mm", StringComparison.OrdinalIgnoreCase);

    public static string T(HttpRequest request, string en, string mm) =>
        IsMyanmar(request) ? mm : en;

    public static string Status(HttpRequest request, string status) => status switch
    {
        "In Stock" => T(request, "In Stock", "လက်ကျန်ရှိ"),
        "Low Stock" => T(request, "Low Stock", "လက်ကျန်နည်း"),
        "Out of Stock" => T(request, "Out of Stock", "ပြတ်နေ"),
        "Not Assigned" => T(request, "Not Assigned", "မရှိပါ"),
        "Active" => T(request, "Active", "သတိပေးနေဆဲ"),
        "Acknowledged" => T(request, "Acknowledged", "စစ်ဆေးပြီး"),
        "Resolved" => T(request, "Resolved", "ဖြေရှင်းပြီး"),
        _ => status
    };

    public static string Reason(HttpRequest request, string reason) => reason switch
    {
        "Purchase" => T(request, "Purchase", "အဝယ်"),
        "TransferIn" => T(request, "TransferIn", "အဝင်လွှဲ"),
        "Return" => T(request, "Return", "ပြန်ဝင်"),
        "Sale" => T(request, "Sale", "အရောင်း"),
        "Dispatch" => T(request, "Dispatch", "ထုတ်ယူသုံး"),
        "TransferOut" => T(request, "TransferOut", "အထွက်လွှဲ"),
        "Damaged" => T(request, "Damaged", "ပျက်စီး"),
        "Expired" => T(request, "Expired", "သက်တမ်းကုန်"),
        "Adjustment" => T(request, "Adjustment", "စာရင်းညှိ"),
        _ => reason
    };
}
