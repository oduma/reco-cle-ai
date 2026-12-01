using MediatR;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.LibraryIntegration.Queries;

/// <summary>
/// Handles <see cref="GetEnvironmentalContextQuery"/>. Weather is only looked up when a location is
/// known; provider failures degrade to <see langword="null"/> members via the gateway, while
/// cancellation propagates to the caller.
/// </summary>
public sealed class GetEnvironmentalContextQueryHandler(IEnvironmentalContextGateway gateway)
    : IRequestHandler<GetEnvironmentalContextQuery, EnvironmentalContextResult>
{
    public async Task<EnvironmentalContextResult> Handle(
        GetEnvironmentalContextQuery request,
        CancellationToken cancellationToken)
    {
        var location = await gateway.GetLocationAsync(cancellationToken);
        if (location is null)
        {
            return new EnvironmentalContextResult(null, null, null);
        }

        var weather = await gateway.GetCurrentWeatherAsync(location, cancellationToken);

        return new EnvironmentalContextResult(location.DisplayLabel, location.PromptContext, weather?.ToPromptContext());
    }
}
