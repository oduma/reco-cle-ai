using MediatR;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.LibraryIntegration.Commands;

/// <summary>Handles <see cref="AddTracksToPlaylistCommand"/> by delegating to the Clementine launcher.</summary>
public sealed class AddTracksToPlaylistCommandHandler(IClementineLauncherGateway launcher)
    : IRequestHandler<AddTracksToPlaylistCommand, ClementineLaunchResult>
{
    public Task<ClementineLaunchResult> Handle(AddTracksToPlaylistCommand request, CancellationToken cancellationToken) =>
        launcher.AddToPlaylistAsync(request.FilePaths, cancellationToken);
}
