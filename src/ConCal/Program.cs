using ConCal.Pipeline.Hosting;

namespace ConCal;

public static class Program
{
    public static Task<int> Main(string[] args) => ConCalApplication.RunAsync(args, ConCalRunEnvironment.CreateDefault());
}
