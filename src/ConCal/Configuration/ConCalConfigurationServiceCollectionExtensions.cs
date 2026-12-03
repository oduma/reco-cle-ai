using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConCal.Configuration;

/// <summary>DI registration for <see cref="ConCalOptions"/> with startup validation.</summary>
public static class ConCalConfigurationServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="ConCalOptions"/> from <paramref name="configuration"/>, applies replace-not-append semantics
    /// to the list settings, and validates on start with <see cref="ConCalOptionsValidator"/>.
    /// </summary>
    public static IServiceCollection AddConCalConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ConCalOptions>()
            .Bind(configuration)
            .Configure(options =>
            {
                ReplaceListIfPresent(
                    configuration, CollectionsOptions.SectionName, nameof(CollectionsOptions.PathMatchTokens),
                    values => options.Collections.PathMatchTokens = values);
                ReplaceListIfPresent(
                    configuration, FilteringOptions.SectionName, nameof(FilteringOptions.VariousArtistsIgnoreList),
                    values => options.Filtering.VariousArtistsIgnoreList = values);
            })
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<ConCalOptions>, ConCalOptionsValidator>();
        return services;
    }

    /// <summary>
    /// The binder appends to C#-initialized list defaults and ignores an empty JSON array, so when the key is present
    /// (including as <c>[]</c>) the bound list is replaced with exactly the configured values.
    /// </summary>
    private static void ReplaceListIfPresent(
        IConfiguration configuration, string sectionName, string key, Action<List<string>> assign)
    {
        var section = configuration.GetSection(sectionName);
        var isPresent = section.GetChildren().Any(child => string.Equals(child.Key, key, StringComparison.OrdinalIgnoreCase));
        if (isPresent)
        {
            assign(section.GetSection(key).GetChildren().Select(child => child.Value!).ToList());
        }
    }
}
