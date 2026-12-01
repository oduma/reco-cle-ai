using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.MusicalDiary.Abstractions;

namespace Reco.Application.MusicalDiary;

/// <summary>Handles <see cref="GetActiveDiaryDatesQuery"/>.</summary>
public sealed class GetActiveDiaryDatesQueryHandler(IDiaryRepository repository, IDateTimeProvider clock)
    : IRequestHandler<GetActiveDiaryDatesQuery, IReadOnlyList<string>>
{
    public async Task<IReadOnlyList<string>> Handle(GetActiveDiaryDatesQuery request, CancellationToken cancellationToken)
    {
        var dates = await repository.GetActiveDatesAsync(clock.UtcToday, cancellationToken);

        // Sorted here as well, so the order never depends on the repository implementation.
        return [.. dates.OrderBy(date => date.Date).Select(date => date.Value)];
    }
}
