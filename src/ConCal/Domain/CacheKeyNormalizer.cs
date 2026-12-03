using System.Text;

namespace ConCal.Domain;

/// <summary>Produces canonical cache keys: trimmed, NFC-composed, and lower-cased (invariant).</summary>
public static class CacheKeyNormalizer
{
    public static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        return raw.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
