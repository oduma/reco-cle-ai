namespace ConCal.Tests.Pipeline.Startup;

/// <summary>A unique temp directory per test; only the directory this fixture created is ever deleted.</summary>
internal sealed class TempConfigDirectory : IDisposable
{
    public TempConfigDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "concal-startup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string BaseFile => System.IO.Path.Combine(Path, "appsettings.json");

    public string LocalFile => System.IO.Path.Combine(Path, "appsettings.Local.json");

    public void WriteBase(string json) => File.WriteAllText(BaseFile, json);

    public void WriteLocal(string json) => File.WriteAllText(LocalFile, json);

    public void Dispose()
    {
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
