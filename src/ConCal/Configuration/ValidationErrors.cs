namespace ConCal.Configuration;

/// <summary>Collects configuration validation failures, each naming its colon-path key.</summary>
internal sealed class ValidationErrors
{
    private readonly List<string> _errors = [];

    public IReadOnlyList<string> All => _errors;

    public bool HasAny => _errors.Count > 0;

    public void Add(string error) => _errors.Add(error);

    /// <summary>Runs <paramref name="validate"/> when the section exists; otherwise records a null-section failure.</summary>
    public void Section<T>(T? section, string path, Action<T> validate)
        where T : class
    {
        if (section is null)
        {
            Add($"{path} section must not be null.");
            return;
        }

        validate(section);
    }

    /// <summary>Returns <see langword="true"/> when <paramref name="value"/> has content; otherwise records a failure.</summary>
    public bool RequireNotBlank(string? value, string path)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        Add($"{path} must not be empty or whitespace.");
        return false;
    }

    public void RequireAtLeast(int value, int minimum, string path)
    {
        if (value < minimum)
        {
            Add($"{path} must be greater than or equal to {minimum}.");
        }
    }

    /// <summary>The list must exist (it may be empty) and every element must have content.</summary>
    public void RequireListWithoutBlanks(List<string>? list, string path)
    {
        if (list is null)
        {
            Add($"{path} must not be null.");
            return;
        }

        for (var i = 0; i < list.Count; i++)
        {
            RequireNotBlank(list[i], $"{path}[{i}]");
        }
    }
}
