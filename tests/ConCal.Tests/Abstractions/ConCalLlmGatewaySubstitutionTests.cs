using ConCal.Abstractions;

namespace ConCal.Tests.Abstractions;

public sealed class ConCalLlmGatewaySubstitutionTests
{
    private readonly IConCalLlmGateway _gateway = Substitute.For<IConCalLlmGateway>();
    private readonly CancellationToken _token = new CancellationTokenSource().Token;

    [Fact]
    public async Task DecomposeCreditsAsync_Substituted_ReturnsConfiguredResult()
    {
        IReadOnlyList<CreditBatchItem> batch = [new(1, "A feat. B")];
        var expected = new LlmBatchResult<CreditBatchResultItem>([new(1, ["A"], ["B"])], 0);
        _gateway.DecomposeCreditsAsync(batch, _token).Returns(expected);

        var result = await _gateway.DecomposeCreditsAsync(batch, _token);

        result.Should().BeSameAs(expected);
        await _gateway.Received(1).DecomposeCreditsAsync(batch, _token);
    }

    [Fact]
    public async Task ExtractAlbumCuratorsAsync_Substituted_ReturnsConfiguredResult()
    {
        IReadOnlyList<AlbumBatchItem> batch = [new(1, "Late Night Tales: Bonobo")];
        var expected = new LlmBatchResult<AlbumBatchResultItem>([new(1, ["Bonobo"])], 2);
        _gateway.ExtractAlbumCuratorsAsync(batch, _token).Returns(expected);

        var result = await _gateway.ExtractAlbumCuratorsAsync(batch, _token);

        result.Should().BeSameAs(expected);
        await _gateway.Received(1).ExtractAlbumCuratorsAsync(batch, _token);
    }

    [Fact]
    public async Task ExtractTitleArtistsAsync_Substituted_ReturnsConfiguredResult()
    {
        IReadOnlyList<TitleBatchItem> batch = [new(1, ["A"], "Song (B Remix)")];
        var expected = new LlmBatchResult<TitleBatchResultItem>([new(1, [], ["B"])], 1);
        _gateway.ExtractTitleArtistsAsync(batch, _token).Returns(expected);

        var result = await _gateway.ExtractTitleArtistsAsync(batch, _token);

        result.Should().BeSameAs(expected);
        await _gateway.Received(1).ExtractTitleArtistsAsync(batch, _token);
    }

    [Fact]
    public async Task AllMethods_CalledWithoutToken_UseDefaultToken()
    {
        await _gateway.DecomposeCreditsAsync([]);
        await _gateway.ExtractAlbumCuratorsAsync([]);
        await _gateway.ExtractTitleArtistsAsync([]);

        await _gateway.Received(1).DecomposeCreditsAsync(Arg.Any<IReadOnlyList<CreditBatchItem>>(), CancellationToken.None);
        await _gateway.Received(1).ExtractAlbumCuratorsAsync(Arg.Any<IReadOnlyList<AlbumBatchItem>>(), CancellationToken.None);
        await _gateway.Received(1).ExtractTitleArtistsAsync(Arg.Any<IReadOnlyList<TitleBatchItem>>(), CancellationToken.None);
    }

    [Fact]
    public async Task DecomposeCreditsAsync_SubstitutedToThrow_SurfacesLlmBatchException()
    {
        var failure = new LlmBatchException("rate limited", isTransient: true, retryCount: 5, httpStatusCode: 429);
        _gateway.DecomposeCreditsAsync(Arg.Any<IReadOnlyList<CreditBatchItem>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<LlmBatchResult<CreditBatchResultItem>>(failure));

        var act = () => _gateway.DecomposeCreditsAsync([new(1, "A")], _token);

        (await act.Should().ThrowExactlyAsync<LlmBatchException>()).Which.Should().BeSameAs(failure);
    }
}
