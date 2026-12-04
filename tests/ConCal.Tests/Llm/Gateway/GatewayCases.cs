using ConCal.Abstractions;
using ConCal.Llm.Prompts;
using ConCal.Tests.Llm.Prompts;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>Which batch a <see cref="GatewayCase"/> should send.</summary>
internal enum BatchKind
{
    Valid,
    Null,
    Empty,
    NullElement,
    NullField,
    DuplicateId,
    Sentinel,
}

/// <summary>Type-erased outcome of one gateway call, so the three methods share one theory.</summary>
internal sealed record GatewayOutcome(IReadOnlyList<object> Items, int RetryCount);

/// <summary>
/// One <see cref="IConCalLlmGateway"/> method plus its canned batches, expected payload/prompt/schema fields and
/// canned responses. Theories pass the case name as a string (internal types cannot appear in public test methods).
/// </summary>
internal sealed class GatewayCase
{
    public const string Credits = nameof(LlmOperation.DecomposeCredits);
    public const string Albums = nameof(LlmOperation.ExtractAlbumCurators);
    public const string Titles = nameof(LlmOperation.ExtractTitleArtists);

    public const string SentinelCredit = "SENTINEL-CREDIT-0b5c-do-not-leak";
    public const string SentinelAlbum = "SENTINEL-ALBUM-71ea-do-not-leak";
    public const string SentinelTitle = "SENTINEL-TITLE-c3d9-do-not-leak";
    public const string SentinelMainArtist = "SENTINEL-MAIN-ARTIST-2f80-do-not-leak";

    private static readonly CreditBatchItem[] ValidCredits =
        [new(1, "Gorillaz feat. De La Soul"), new(2, "Florence and the Machine")];

    private static readonly AlbumBatchItem[] ValidAlbums =
        [new(1, "Late Night Tales: Bonobo"), new(2, "Buddha Bar VII")];

    private static readonly TitleBatchItem[] ValidTitles =
        [new(1, ["Bonobo"], "Cirrus (DJ Koze Remix)"), new(2, [], "Consequence (feat. Saya)")];

    private GatewayCase()
    {
    }

    public static IEnumerable<object[]> Names => [[Credits], [Albums], [Titles]];

    public required string Name { get; init; }

    public required string ExpectedPrompt { get; init; }

    public required string[] ArrayFields { get; init; }

    /// <summary>The expected user payload for <see cref="BatchKind.Valid"/> / <see cref="BatchKind.Sentinel"/>.</summary>
    public required Func<BatchKind, string> ExpectedPayload { get; init; }

    public required Func<IConCalLlmGateway, BatchKind, CancellationToken, Task<GatewayOutcome>> Invoke { get; init; }

    /// <summary>Valid response for the <see cref="BatchKind.Valid"/> batch (ids out of order, untrimmed strings).</summary>
    public required string ValidResponse { get; init; }

    /// <summary>The sanitized items <see cref="ValidResponse"/> must map to.</summary>
    public required IReadOnlyList<object> ExpectedItems { get; init; }

    /// <summary>A response for the <see cref="BatchKind.Valid"/> batch that omits id 2.</summary>
    public required string MissingIdResponse { get; init; }

    /// <summary>A response carrying only id 999 (never in any batch), echoing <paramref name="echo"/>.</summary>
    public required Func<string, string> UnknownIdResponse { get; init; }

    /// <summary>A valid response for the <see cref="BatchKind.Sentinel"/> batch (single id 1).</summary>
    public required string SentinelValidResponse { get; init; }

    public static GatewayCase Get(string name) => name switch
    {
        Credits => CreditsCase,
        Albums => AlbumsCase,
        Titles => TitlesCase,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };

    public override string ToString() => Name;

    private static readonly GatewayCase CreditsCase = new()
    {
        Name = Credits,
        ExpectedPrompt = ExpectedPrompts.DecomposeCredits,
        ArrayFields = SchemaAssertions.DecomposeCreditsArrayFields,
        ExpectedPayload = kind => LlmRequestPayloads.Credits(CreditBatch(kind)!),
        Invoke = async (gateway, kind, ct) =>
        {
            var result = await gateway.DecomposeCreditsAsync(CreditBatch(kind)!, ct);
            return new GatewayOutcome([.. result.Items], result.RetryCount);
        },
        ValidResponse =
            """{"items":[{"id":2,"primary_artists":[" Florence and the Machine "],"featured_artists":[]},{"id":1,"primary_artists":["Gorillaz"],"featured_artists":["De La Soul","  "]}]}""",
        ExpectedItems =
        [
            new CreditBatchResultItem(2, ["Florence and the Machine"], []),
            new CreditBatchResultItem(1, ["Gorillaz"], ["De La Soul"]),
        ],
        MissingIdResponse = """{"items":[{"id":1,"primary_artists":["Gorillaz"],"featured_artists":["De La Soul"]}]}""",
        UnknownIdResponse = echo =>
            "{\"items\":[{\"id\":999,\"primary_artists\":[\"" + echo + "\"],\"featured_artists\":[]}]}",
        SentinelValidResponse = """{"items":[{"id":1,"primary_artists":["A"],"featured_artists":[]}]}""",
    };

    private static readonly GatewayCase AlbumsCase = new()
    {
        Name = Albums,
        ExpectedPrompt = ExpectedPrompts.ExtractAlbumCurators,
        ArrayFields = SchemaAssertions.ExtractAlbumCuratorsArrayFields,
        ExpectedPayload = kind => LlmRequestPayloads.Albums(AlbumBatch(kind)!),
        Invoke = async (gateway, kind, ct) =>
        {
            var result = await gateway.ExtractAlbumCuratorsAsync(AlbumBatch(kind)!, ct);
            return new GatewayOutcome([.. result.Items], result.RetryCount);
        },
        ValidResponse = """{"items":[{"id":2,"curators":[]},{"id":1,"curators":[" Bonobo ",""]}]}""",
        ExpectedItems =
        [
            new AlbumBatchResultItem(2, []),
            new AlbumBatchResultItem(1, ["Bonobo"]),
        ],
        MissingIdResponse = """{"items":[{"id":1,"curators":["Bonobo"]}]}""",
        UnknownIdResponse = echo => "{\"items\":[{\"id\":999,\"curators\":[\"" + echo + "\"]}]}",
        SentinelValidResponse = """{"items":[{"id":1,"curators":[]}]}""",
    };

    private static readonly GatewayCase TitlesCase = new()
    {
        Name = Titles,
        ExpectedPrompt = ExpectedPrompts.ExtractTitleArtists,
        ArrayFields = SchemaAssertions.ExtractTitleArtistsArrayFields,
        ExpectedPayload = kind => LlmRequestPayloads.Tracks(TitleBatch(kind)!),
        Invoke = async (gateway, kind, ct) =>
        {
            var result = await gateway.ExtractTitleArtistsAsync(TitleBatch(kind)!, ct);
            return new GatewayOutcome([.. result.Items], result.RetryCount);
        },
        ValidResponse =
            """{"items":[{"id":2,"featured_artists":["Saya "],"remixers":[]},{"id":1,"featured_artists":[],"remixers":["DJ Koze"]}]}""",
        ExpectedItems =
        [
            new TitleBatchResultItem(2, ["Saya"], []),
            new TitleBatchResultItem(1, [], ["DJ Koze"]),
        ],
        MissingIdResponse = """{"items":[{"id":1,"featured_artists":[],"remixers":["DJ Koze"]}]}""",
        UnknownIdResponse = echo =>
            "{\"items\":[{\"id\":999,\"featured_artists\":[\"" + echo + "\"],\"remixers\":[]}]}",
        SentinelValidResponse = """{"items":[{"id":1,"featured_artists":[],"remixers":[]}]}""",
    };

    internal static IReadOnlyList<CreditBatchItem>? CreditBatch(BatchKind kind) => kind switch
    {
        BatchKind.Valid => ValidCredits,
        BatchKind.Null => null,
        BatchKind.Empty => [],
        BatchKind.NullElement => [ValidCredits[0], null!],
        BatchKind.NullField => [new(1, null!)],
        BatchKind.DuplicateId => [new(7, "a"), new(7, "b")],
        BatchKind.Sentinel => [new(1, SentinelCredit)],
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    internal static IReadOnlyList<AlbumBatchItem>? AlbumBatch(BatchKind kind) => kind switch
    {
        BatchKind.Valid => ValidAlbums,
        BatchKind.Null => null,
        BatchKind.Empty => [],
        BatchKind.NullElement => [ValidAlbums[0], null!],
        BatchKind.NullField => [new(1, null!)],
        BatchKind.DuplicateId => [new(7, "a"), new(7, "b")],
        BatchKind.Sentinel => [new(1, SentinelAlbum)],
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    internal static IReadOnlyList<TitleBatchItem>? TitleBatch(BatchKind kind) => kind switch
    {
        BatchKind.Valid => ValidTitles,
        BatchKind.Null => null,
        BatchKind.Empty => [],
        BatchKind.NullElement => [ValidTitles[0], null!],
        BatchKind.NullField => [new(1, ["A"], null!)],
        BatchKind.DuplicateId => [new(7, [], "a"), new(7, [], "b")],
        BatchKind.Sentinel => [new(1, [SentinelMainArtist], SentinelTitle)],
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
