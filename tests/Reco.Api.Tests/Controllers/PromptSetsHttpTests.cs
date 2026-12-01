// HTTP contract tests for /api/prompt-sets (Epic #2 FR-5.2, AC-7).

using System.Net;
using System.Text.Json;

namespace Reco.Api.Tests.Controllers;

public sealed class PromptSetsHttpTests : HttpTestBase
{
    private const string Url = "/api/prompt-sets";

    private sealed record Dto(int Id, string Name, bool UseSession, string RecommendationPrompt);

    private static Dto ToDto(JsonElement json)
    {
        PropertyNames(json).Should().Equal("id", "name", "useSession", "recommendationPrompt");
        return new Dto(
            json.GetProperty("id").GetInt32(),
            json.GetProperty("name").GetString()!,
            json.GetProperty("useSession").GetBoolean(),
            json.GetProperty("recommendationPrompt").GetString()!);
    }

    private async Task<List<Dto>> GetAllAsync()
    {
        var response = await Client.GetAsync(Url);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        return [.. json.EnumerateArray().Select(ToDto)];
    }

    private async Task<Dto> CreateAsync(string name, bool useSession = true, string prompt = "prompt")
    {
        var response = await PostJsonAsync(Url, new { name, useSession, recommendationPrompt = prompt });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return ToDto(await ReadJsonAsync(response));
    }

    private async Task<string> GetActiveAsync()
    {
        var response = await Client.GetAsync($"{Url}/active");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal("name");
        return json.GetProperty("name").GetString()!;
    }

    private Task<HttpResponseMessage> SetActiveAsync(string name) => PutJsonAsync($"{Url}/active", new { name });

    private Task<HttpResponseMessage> UpdateAsync(int id, string name, bool useSession = true, string prompt = "edited") =>
        PutJsonAsync($"{Url}/{id}", new { name, useSession, recommendationPrompt = prompt });

    private async Task<int> DefaultIdAsync() => (await GetAllAsync()).Single(s => s.Name == "Default").Id;

    // ── GET ──────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAll_Returns200_OrderedByNameIgnoringCase()
    {
        await CreateAsync("zeta");
        await CreateAsync("Alpha");
        await CreateAsync("beta");

        (await GetAllAsync()).Select(s => s.Name).Should().Equal("Alpha", "beta", "Default", "zeta");
    }

    // ── POST ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Create_Returns201_WithLocationAndDto_NameTrimmed()
    {
        var response = await PostJsonAsync(Url, new { name = "  Night Drive  ", useSession = false, recommendationPrompt = "Be moody." });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().EndWith(Url);
        var created = ToDto(await ReadJsonAsync(response));
        created.Id.Should().BePositive();
        created.Should().Be(new Dto(created.Id, "Night Drive", false, "Be moody."));
        (await GetAllAsync()).Should().ContainEquivalentOf(created);
    }

    [Theory]
    [InlineData("Default")]
    [InlineData("default")]
    [InlineData("  DEFAULT ")]
    public async Task Create_DuplicateNameIgnoringCase_Returns409WithError(string name)
    {
        var response = await PostJsonAsync(Url, new { name, useSession = true, recommendationPrompt = "" });

        (await ShouldBeErrorAsync(response, HttpStatusCode.Conflict)).Should().Contain("already exists");
        (await GetAllAsync()).Should().ContainSingle();
    }

    // A missing or whitespace-only name never reaches the controller: [Required] rejects it during
    // model validation ([ApiController] automatic 400 ValidationProblem), exactly as before the rewrite.
    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Create_BlankOrMissingName_Returns400ValidationProblem(string? name)
    {
        var response = await PostJsonAsync(Url, new { name, useSession = true, recommendationPrompt = "" });

        await ShouldBeValidationProblemAsync(response, "Name");
        (await GetAllAsync()).Should().ContainSingle();
    }

    // ── PUT {id} ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Update_Returns200_WithUpdatedDto()
    {
        var created = await CreateAsync("Focus");

        var response = await UpdateAsync(created.Id, "  Deep Focus ", useSession: false, prompt: "Calm.");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = ToDto(await ReadJsonAsync(response));
        updated.Should().Be(new Dto(created.Id, "Deep Focus", false, "Calm."));
        (await GetAllAsync()).Should().ContainEquivalentOf(updated);
    }

    [Fact]
    public async Task Update_CaseOnlyRenameOfItself_Returns200()
    {
        var created = await CreateAsync("Focus");

        var response = await UpdateAsync(created.Id, "FOCUS");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        ToDto(await ReadJsonAsync(response)).Name.Should().Be("FOCUS");
    }

    [Fact]
    public async Task Update_UnknownId_Returns404WithError()
    {
        await ShouldBeErrorAsync(await UpdateAsync(9999, "Anything"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_RenameCollidingWithAnotherSetIgnoringCase_Returns409WithError()
    {
        var created = await CreateAsync("Focus");

        var response = await UpdateAsync(created.Id, "dEfAuLt");

        (await ShouldBeErrorAsync(response, HttpStatusCode.Conflict)).Should().Contain("already exists");
        (await GetAllAsync()).Select(s => s.Name).Should().Equal("Default", "Focus");
    }

    [Fact]
    public async Task Update_BlankName_Returns400ValidationProblem()
    {
        var created = await CreateAsync("Focus");

        await ShouldBeValidationProblemAsync(await UpdateAsync(created.Id, "  "), "Name");
        (await GetAllAsync()).Select(s => s.Name).Should().Equal("Default", "Focus");
    }

    [Fact]
    public async Task Update_RenamingTheActiveSet_KeepsTheActivePointerInSync()
    {
        (await GetActiveAsync()).Should().Be("Default");

        (await UpdateAsync(await DefaultIdAsync(), "Main")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await GetActiveAsync()).Should().Be("Main");
    }

    [Fact]
    public async Task Update_RenamingAnInactiveSet_LeavesTheActivePointerAlone()
    {
        var created = await CreateAsync("Focus");

        (await UpdateAsync(created.Id, "Deep Focus")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await GetActiveAsync()).Should().Be("Default");
    }

    // ── DELETE {id} ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Delete_UnknownId_Returns404WithError()
    {
        await ShouldBeErrorAsync(await Client.DeleteAsync($"{Url}/9999"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_InactiveSet_Returns204_AndPreservesActive()
    {
        var created = await CreateAsync("Focus");

        var response = await Client.DeleteAsync($"{Url}/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetAllAsync()).Select(s => s.Name).Should().Equal("Default");
        (await GetActiveAsync()).Should().Be("Default");
    }

    [Fact]
    public async Task Delete_ActiveSet_ActivatesFirstRemainingSetByName()
    {
        await CreateAsync("zeta");
        await CreateAsync("beta");
        await CreateAsync("Alpha");

        var response = await Client.DeleteAsync($"{Url}/{await DefaultIdAsync()}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetActiveAsync()).Should().Be("Alpha");
    }

    [Fact]
    public async Task Delete_LastSet_RecreatesAndActivatesDefault()
    {
        var focus = await CreateAsync("Focus");
        (await SetActiveAsync("Focus")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.DeleteAsync($"{Url}/{await DefaultIdAsync()}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await Client.DeleteAsync($"{Url}/{focus.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var remaining = (await GetAllAsync()).Should().ContainSingle().Subject;
        remaining.Should().BeEquivalentTo(new { Name = "Default", UseSession = true, RecommendationPrompt = "" });
        (await GetActiveAsync()).Should().Be("Default");
    }

    // ── active ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetActive_WhenPointerAbsent_DefaultsToDefault()
    {
        var cleared = await PutJsonAsync("/api/settings",
            new { settings = new Dictionary<string, string?> { ["ACTIVE_PROMPT_SET_NAME"] = null } });
        cleared.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await GetActiveAsync()).Should().Be("Default");
    }

    [Fact]
    public async Task SetActive_ExistingSet_Returns204_AndPersistsCanonicalName()
    {
        await CreateAsync("Focus");

        var response = await SetActiveAsync("focus");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetActiveAsync()).Should().Be("Focus");
    }

    [Fact]
    public async Task SetActive_UnknownSet_Returns404WithError()
    {
        await ShouldBeErrorAsync(await SetActiveAsync("Nope"), HttpStatusCode.NotFound);
        (await GetActiveAsync()).Should().Be("Default");
    }

    [Fact]
    public async Task SetActive_BlankName_Returns400ValidationProblem()
    {
        await ShouldBeValidationProblemAsync(await SetActiveAsync("   "), "Name");
        (await GetActiveAsync()).Should().Be("Default");
    }
}
