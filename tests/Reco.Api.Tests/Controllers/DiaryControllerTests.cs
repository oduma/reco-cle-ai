using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute.ExceptionExtensions;
using Reco.Api.Controllers;
using Reco.Api.DTOs;
using Reco.Application.MusicalDiary;
using Reco.Application.MusicalDiary.Exceptions;
using Reco.Domain.Common;
using Reco.Domain.MusicalDiary;

namespace Reco.Api.Tests.Controllers;

public class DiaryControllerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly ILogger<DiaryController> _logger = Substitute.For<ILogger<DiaryController>>();
    private readonly DiaryController _sut;
    private readonly CancellationToken _ct = new CancellationTokenSource().Token;

    public DiaryControllerTests() => _sut = new DiaryController(_sender, _logger);

    private int LoggedWarnings() => _logger.ReceivedCalls()
        .Count(call => call.GetMethodInfo().Name == nameof(ILogger.Log)
                       && (LogLevel)call.GetArguments()[0]! == LogLevel.Warning);

    [Fact]
    public async Task GetActiveDates_ReturnsOkWithTheDates()
    {
        IReadOnlyList<string> dates = ["2026-11-28", "2026-11-30"];
        _sender.Send(Arg.Any<GetActiveDiaryDatesQuery>(), _ct).Returns(dates);

        var result = await _sut.GetActiveDates(_ct);

        result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(dates);
    }

    [Fact]
    public async Task GetOrGenerateEntry_ReturnsOkWithResponse_AndForwardsEveryField()
    {
        var generatedAt = new DateTimeOffset(2026, 11, 30, 21, 0, 0, TimeSpan.Zero);
        _sender.Send(Arg.Any<GetOrGenerateDiaryEntryCommand>(), _ct)
            .Returns(new DiaryEntryResult("Dear diary.", IsFromCache: false, generatedAt));

        var result = await _sut.GetOrGenerateEntry(new DiaryEntryRequest("2026-11-30", true, "inner-shout"), _ct);

        result.Result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().Be(new DiaryEntryResponse("Dear diary.", false, generatedAt));
        await _sender.Received(1).Send(new GetOrGenerateDiaryEntryCommand("2026-11-30", true, "inner-shout"), _ct);
    }

    [Fact]
    public async Task GetOrGenerateEntry_DomainException_Returns400WithError_AndLogsWarning()
    {
        _sender.Send(Arg.Any<GetOrGenerateDiaryEntryCommand>(), _ct)
            .ThrowsAsync(new DomainException("Invalid diary date 'not-a-date'. Expected yyyy-MM-dd."));

        var result = await _sut.GetOrGenerateEntry(new DiaryEntryRequest("not-a-date"), _ct);

        JsonSerializer.Serialize(result.Result.Should().BeOfType<BadRequestObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "Invalid diary date 'not-a-date'. Expected yyyy-MM-dd." }));
        LoggedWarnings().Should().Be(1);
    }

    [Fact]
    public async Task GetOrGenerateEntry_NoActivity_Returns422WithError_AndLogsWarning()
    {
        _sender.Send(Arg.Any<GetOrGenerateDiaryEntryCommand>(), _ct)
            .ThrowsAsync(new DiaryNoActivityException(DiaryDate.Parse("2026-11-29")));

        var result = await _sut.GetOrGenerateEntry(new DiaryEntryRequest("2026-11-29"), _ct);

        JsonSerializer.Serialize(result.Result.Should().BeOfType<UnprocessableEntityObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "No conversation data found for 2026-11-29." }));
        LoggedWarnings().Should().Be(1);
    }

    [Fact]
    public async Task GetOrGenerateEntry_ProviderInvalidOperation_Returns422WithError_AndLogsWarning()
    {
        _sender.Send(Arg.Any<GetOrGenerateDiaryEntryCommand>(), _ct)
            .ThrowsAsync(new InvalidOperationException("Gemini returned an empty diary entry."));

        var result = await _sut.GetOrGenerateEntry(new DiaryEntryRequest("2026-11-29"), _ct);

        JsonSerializer.Serialize(result.Result.Should().BeOfType<UnprocessableEntityObjectResult>().Subject.Value)
            .Should().Be(JsonSerializer.Serialize(new { error = "Gemini returned an empty diary entry." }));
        LoggedWarnings().Should().Be(1);
    }
}
