// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #43, Epic #2 FR-5.4) - legacy IAppSettingsService bridge.
//
//   AppSettingsService(IServiceScopeFactory) is Singleton-safe: every call opens its own async
//   scope, resolves the scoped Reco.Application IAppSettingsReader, delegates with
//   SettingKey.Create(key) and disposes the scope. Invalidate() is a no-op.
// ─────────────────────────────────────────────────────────────────────────────

using Reco.Api.Services;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Api.Tests.Services;

public sealed class AppSettingsServiceTests
{
    private readonly IAppSettingsReader _reader = Substitute.For<IAppSettingsReader>();
    private readonly ScopeFactoryStub _scopes = new();
    private readonly AppSettingsService _sut;

    public AppSettingsServiceTests()
    {
        _scopes.With(_reader);
        _sut = new AppSettingsService(_scopes.Factory);
    }

    [Fact]
    public async Task GetStringAsync_DelegatesToReader_WithSettingKey()
    {
        _reader.GetStringAsync(SettingKey.Create("GEMINI_MODEL"), "fallback", Arg.Any<CancellationToken>())
            .Returns("gemini-2.5-pro");

        var result = await _sut.GetStringAsync(" GEMINI_MODEL ", "fallback");

        result.Should().Be("gemini-2.5-pro");
        await _reader.Received(1).GetStringAsync(
            Arg.Is<SettingKey>(k => k.Value == "GEMINI_MODEL"), "fallback", Arg.Any<CancellationToken>());
        _scopes.Created.Should().Be(1);
        _scopes.Disposed.Should().Be(1);
    }

    [Fact]
    public async Task GetIntAsync_DelegatesToReader_WithSettingKey()
    {
        _reader.GetIntAsync(SettingKey.Create("SESSION_MEMORY_SIZE"), 25, Arg.Any<CancellationToken>())
            .Returns(30);

        var result = await _sut.GetIntAsync("SESSION_MEMORY_SIZE", 25);

        result.Should().Be(30);
        _scopes.Created.Should().Be(1);
        _scopes.Disposed.Should().Be(1);
    }

    [Fact]
    public async Task GetDoubleAsync_DelegatesToReader_WithSettingKey()
    {
        _reader.GetDoubleAsync(SettingKey.Create("CLEMENTINE_MATCH_THRESHOLD"), 0.75, Arg.Any<CancellationToken>())
            .Returns(0.9);

        var result = await _sut.GetDoubleAsync("CLEMENTINE_MATCH_THRESHOLD", 0.75);

        result.Should().Be(0.9);
        _scopes.Created.Should().Be(1);
        _scopes.Disposed.Should().Be(1);
    }

    [Fact]
    public async Task EveryCall_OpensAndDisposesItsOwnScope()
    {
        await _sut.GetStringAsync("A", "x");
        await _sut.GetIntAsync("B", 1);
        await _sut.GetDoubleAsync("C", 1.5);

        _scopes.Created.Should().Be(3);
        _scopes.Disposed.Should().Be(3);
    }

    [Fact]
    public async Task ScopeIsDisposed_WhenReaderThrows()
    {
        _reader.GetStringAsync(Arg.Any<SettingKey>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<string>(_ => throw new InvalidOperationException("boom"));

        var act = () => _sut.GetStringAsync("GEMINI_MODEL", "x");

        await act.Should().ThrowAsync<InvalidOperationException>();
        _scopes.Disposed.Should().Be(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankKey_ThrowsDomainException_WithoutOpeningAScope(string key)
    {
        var act = () => _sut.GetStringAsync(key, "x");

        await act.Should().ThrowAsync<DomainException>();
        _scopes.Created.Should().Be(0);
    }

    [Fact]
    public void Invalidate_IsANoOp()
    {
        var act = () => _sut.Invalidate();

        act.Should().NotThrow();
        _scopes.Created.Should().Be(0);
    }
}
