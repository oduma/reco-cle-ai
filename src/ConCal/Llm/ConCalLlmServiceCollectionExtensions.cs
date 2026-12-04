using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Llm.Resilience;
using ConCal.Llm.Transport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConCal.Llm;

/// <summary>DI registration for the ConCal Gemini LLM gateway (Epic #96 FR-8).</summary>
public static class ConCalLlmServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IConCalLlmGateway"/> and its collaborators as singletons (TryAdd).
    /// Requires <c>IOptions&lt;ConCalOptions&gt;</c> and <c>IGeminiApiKeyGuard</c> to be registered elsewhere.
    /// </summary>
    public static IServiceCollection AddConCalLlm(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddCore(
            sp => new GoogleGenAiContentTransport(sp.GetRequiredService<IGeminiApiKeyGuard>()));
    }

    /// <summary>Test seam: registers the Gemini transport over <paramref name="primaryHandlerFactory"/>.</summary>
    internal static IServiceCollection AddConCalLlm(
        this IServiceCollection services, Func<HttpMessageHandler> primaryHandlerFactory)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(primaryHandlerFactory);
        return services.AddCore(
            sp => new GoogleGenAiContentTransport(sp.GetRequiredService<IGeminiApiKeyGuard>(), primaryHandlerFactory));
    }

    private static IServiceCollection AddCore(
        this IServiceCollection services, Func<IServiceProvider, GoogleGenAiContentTransport> transportFactory)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IJitterSource, RandomJitterSource>();
        services.TryAddSingleton<RequestThrottler>();
        services.TryAddSingleton<LlmResilientExecutor>();
        services.TryAddSingleton<IGeminiContentTransport>(transportFactory);
        services.TryAddSingleton<IConCalLlmGateway, ConCalLlmGateway>();
        return services;
    }
}
