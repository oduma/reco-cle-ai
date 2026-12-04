namespace ConCal.Pipeline;

/// <summary>
/// Facts gathered by the composition root before the container is built, registered as a singleton so the
/// Startup Summary can list the configuration files that were loaded. Public because it is a parameter of the
/// public <see cref="ConCalPipelineServiceCollectionExtensions.AddConCalPipeline"/>.
/// </summary>
public sealed record StartupContext(IReadOnlyList<string> LoadedConfigFiles);
