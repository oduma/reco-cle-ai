using System.Globalization;

namespace ConCal.Llm.Transport;

/// <summary>
/// Formats an HTTP failure with its optional safe provider detail, always ending in exactly one period:
/// <c>HTTP 403.</c>, <c>HTTP 403 (PERMISSION_DENIED).</c>, <c>HTTP 403: msg.</c> or <c>HTTP 403 (PERMISSION_DENIED): msg.</c>
/// A message already ending in <c>.</c> (including a truncation <c>...</c>) gets no extra period.
/// </summary>
internal static class ProviderErrorText
{
    public static string Describe(int httpStatusCode, string? providerStatus, string? providerMessage)
    {
        var head = providerStatus is null
            ? string.Create(CultureInfo.InvariantCulture, $"HTTP {httpStatusCode}")
            : string.Create(CultureInfo.InvariantCulture, $"HTTP {httpStatusCode} ({providerStatus})");

        if (providerMessage is null)
        {
            return head + ".";
        }

        return providerMessage.EndsWith('.') ? $"{head}: {providerMessage}" : $"{head}: {providerMessage}.";
    }
}
