using ConCal.Abstractions;
using ConCal.Domain;

namespace ConCal.Tests.Abstractions;

/// <summary>
/// Tripwire against signature churn on the frozen port contracts (Epic #94 FR-9, AC-13, CN-1).
/// </summary>
public sealed class InterfaceContractTests
{
    private static readonly (Type, string) Ct = (typeof(CancellationToken), "cancellationToken");

    [Fact]
    public void IClementineLibraryReader_DeclaresExactlyTheFrozenContract()
    {
        ContractSignature.AssertInterfaceMatches(
            typeof(IClementineLibraryReader),
            new ContractSignature("ReadAllSongsAsync", typeof(Task<IReadOnlyList<ClementineSong>>), Ct));
    }

    [Fact]
    public void IConnectionsStore_DeclaresExactlyTheFrozenElevenMembers()
    {
        ContractSignature.AssertInterfaceMatches(
            typeof(IConnectionsStore),
            new ContractSignature("InitializeAsync", typeof(Task), Ct),
            new ContractSignature(
                "SyncProcessingStatusAsync",
                typeof(Task<SyncStatusResult>),
                (typeof(IReadOnlyCollection<string>), "filenames"),
                Ct),
            new ContractSignature("GetPendingFilenamesAsync", typeof(Task<IReadOnlySet<string>>), Ct),
            new ContractSignature(
                "GetCachedCreditsAsync",
                typeof(Task<IReadOnlyDictionary<string, CreditDecomposition>>),
                (typeof(IReadOnlyCollection<string>), "creditKeys"),
                Ct),
            new ContractSignature(
                "UpsertCreditDecompositionsAsync",
                typeof(Task),
                (typeof(IReadOnlyCollection<CreditDecomposition>), "decompositions"),
                Ct),
            new ContractSignature(
                "GetCachedAlbumsAsync",
                typeof(Task<IReadOnlyDictionary<string, AlbumCuratorResult>>),
                (typeof(IReadOnlyCollection<string>), "albumKeys"),
                Ct),
            new ContractSignature(
                "UpsertAlbumCuratorsAsync",
                typeof(Task),
                (typeof(IReadOnlyCollection<AlbumCuratorResult>), "results"),
                Ct),
            new ContractSignature(
                "CommitTrackBatchAsync",
                typeof(Task),
                (typeof(IReadOnlyCollection<string>), "batchFilenames"),
                (typeof(IReadOnlyCollection<SongArtistConnection>), "connections"),
                Ct),
            new ContractSignature(
                "GetArtistNameFrequenciesAsync",
                typeof(Task<IReadOnlyDictionary<string, int>>),
                Ct),
            new ContractSignature(
                "ApplyArtistRenamesAsync",
                typeof(Task<int>),
                (typeof(IReadOnlyDictionary<string, string>), "renameMap"),
                Ct),
            new ContractSignature("GetSummaryAsync", typeof(Task<ConnectionStoreSummary>), Ct));
    }

    [Fact]
    public void IConnectionsStore_HasExactlyElevenMethods()
    {
        typeof(IConnectionsStore).GetMethods().Should().HaveCount(11);
    }

    [Fact]
    public void IConCalLlmGateway_DeclaresExactlyTheFrozenThreeMethods()
    {
        ContractSignature.AssertInterfaceMatches(
            typeof(IConCalLlmGateway),
            new ContractSignature(
                "DecomposeCreditsAsync",
                typeof(Task<LlmBatchResult<CreditBatchResultItem>>),
                (typeof(IReadOnlyList<CreditBatchItem>), "batch"),
                Ct),
            new ContractSignature(
                "ExtractAlbumCuratorsAsync",
                typeof(Task<LlmBatchResult<AlbumBatchResultItem>>),
                (typeof(IReadOnlyList<AlbumBatchItem>), "batch"),
                Ct),
            new ContractSignature(
                "ExtractTitleArtistsAsync",
                typeof(Task<LlmBatchResult<TitleBatchResultItem>>),
                (typeof(IReadOnlyList<TitleBatchItem>), "batch"),
                Ct));
    }

    [Fact]
    public void IConCalLlmGateway_HasExactlyThreeMethods()
    {
        typeof(IConCalLlmGateway).GetMethods().Should().HaveCount(3);
    }

    [Fact]
    public void IClementineLibraryReader_HasExactlyOneMethod()
    {
        typeof(IClementineLibraryReader).GetMethods().Should().HaveCount(1);
    }

    [Fact]
    public void AbstractionsNamespace_ContainsExactlyTheFrozenPublicTypes()
    {
        var publicTypes = typeof(IConnectionsStore).Assembly.GetExportedTypes()
            .Where(t => t.Namespace == "ConCal.Abstractions")
            .Select(t => t.Name);

        publicTypes.Should().BeEquivalentTo(
            "IClementineLibraryReader",
            "IConnectionsStore",
            "SyncStatusResult",
            "ConnectionStoreSummary",
            "IConCalLlmGateway",
            "CreditBatchItem",
            "CreditBatchResultItem",
            "AlbumBatchItem",
            "AlbumBatchResultItem",
            "TitleBatchItem",
            "TitleBatchResultItem",
            "LlmBatchResult`1",
            "LlmBatchException");
    }
}
