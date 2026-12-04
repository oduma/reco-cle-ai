using System.Text.Json.Nodes;

namespace ConCal.Pipeline.Startup;

internal static class JsonObjectExtensions
{
    /// <summary>
    /// Index of the property whose name matches <paramref name="name"/> ignoring case, or -1. Independent of the
    /// object's own comparer so hand-built (case-sensitive) objects behave like parsed ones.
    /// </summary>
    public static int IndexOfIgnoreCase(this JsonObject obj, string name)
    {
        for (var i = 0; i < obj.Count; i++)
        {
            if (string.Equals(obj.GetAt(i).Key, name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }
}
