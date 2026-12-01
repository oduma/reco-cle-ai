// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #40, Epic #2 FR-3.1):
//   sealed record GetActiveDiaryDatesQuery : IQuery<IReadOnlyList<string>>
//   sealed class GetActiveDiaryDatesQueryHandler(IDiaryRepository, IDateTimeProvider)
//     - asks the repository for dates strictly before IDateTimeProvider.UtcToday.
//     - returns ascending ISO "yyyy-MM-dd" strings.
// -----------------------------------------------------------------------------
using Reco.Application.Common.Abstractions;
using Reco.Application.MusicalDiary;
using Reco.Application.MusicalDiary.Abstractions;
using Reco.Domain.MusicalDiary;

namespace Reco.Application.Tests.MusicalDiary;

public class GetActiveDiaryDatesQueryHandlerTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);

    private readonly IDiaryRepository _repository = Substitute.For<IDiaryRepository>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    public GetActiveDiaryDatesQueryHandlerTests() => _clock.UtcToday.Returns(Today);

    private GetActiveDiaryDatesQueryHandler CreateHandler() => new(_repository, _clock);

    [Fact]
    public async Task Handle_QueriesRepositoryWithUtcTodayAndToken()
    {
        using var cts = new CancellationTokenSource();
        _repository.GetActiveDatesAsync(Arg.Any<DateOnly>(), Arg.Any<CancellationToken>()).Returns([]);

        await CreateHandler().Handle(new GetActiveDiaryDatesQuery(), cts.Token);

        await _repository.Received(1).GetActiveDatesAsync(Today, cts.Token);
    }

    [Fact]
    public async Task Handle_ReturnsAscendingIsoStrings()
    {
        _repository.GetActiveDatesAsync(Today, Arg.Any<CancellationToken>()).Returns(
        [
            DiaryDate.From(new DateOnly(2026, 11, 30)),
            DiaryDate.From(new DateOnly(2025, 1, 5)),
            DiaryDate.From(new DateOnly(2026, 2, 14)),
        ]);

        var result = await CreateHandler().Handle(new GetActiveDiaryDatesQuery(), CancellationToken.None);

        result.Should().Equal("2025-01-05", "2026-02-14", "2026-11-30");
    }

    [Fact]
    public async Task Handle_WithNoActiveDates_ReturnsEmptyList()
    {
        _repository.GetActiveDatesAsync(Today, Arg.Any<CancellationToken>()).Returns([]);

        var result = await CreateHandler().Handle(new GetActiveDiaryDatesQuery(), CancellationToken.None);

        result.Should().BeEmpty();
    }
}
