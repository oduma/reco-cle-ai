using ConCal.Abstractions;
using ConCal.Llm;
using ConCal.Tests.Llm.Prompts;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Issue #121 / Epic #96 AC-3, AC-4, AC-5, AC-6: each gateway method sends the configured model, the verbatim
/// system prompt, the exact JSON payload and schema with no sampling parameters, and maps a valid response.
/// </summary>
public class ConCalLlmGatewayContractTests
{
    private const string DefaultModel = "gemini-3.5-flash-lite";

    [Fact]
    public void Type_IsInternalSealed_AndImplementsPort()
    {
        var type = typeof(ConCalLlmGateway);

        type.IsSealed.Should().BeTrue();
        type.IsPublic.Should().BeFalse();
        type.Should().Implement<IConCalLlmGateway>();
    }

    [Fact]
    public void Constructing_PerformsNoTransportCall_AndCreatesNoTimer()
    {
        var harness = new GatewayHarness();

        harness.Gateway.Should().NotBeNull();
        harness.Transport.CallCount.Should().Be(0);
        harness.Clock.CreatedTimerCount.Should().Be(0);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task DefaultModel_IsSentToTransport(string name)
    {
        var @case = GatewayCase.Get(name);
        var harness = new GatewayHarness();
        harness.Options.Llm.Model.Should().Be(DefaultModel);
        harness.Transport.Respond(@case.ValidResponse);

        await harness.Finish(harness.Start(@case));

        harness.Transport.Calls.Should().ContainSingle().Which.Model.Should().Be(DefaultModel);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task CustomModel_IsSentToTransport(string name)
    {
        var @case = GatewayCase.Get(name);
        var harness = new GatewayHarness(llm => llm.Model = "gemini-custom-model-z3");
        harness.Transport.Respond(@case.ValidResponse);

        await harness.Finish(harness.Start(@case));

        harness.Transport.Calls.Should().ContainSingle().Which.Model.Should().Be("gemini-custom-model-z3");
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task Config_HasJsonMimeType_ExactSchema_VerbatimSystemPrompt_AndNoSamplingParameters(string name)
    {
        var @case = GatewayCase.Get(name);
        var harness = new GatewayHarness();
        harness.Transport.Respond(@case.ValidResponse);

        await harness.Finish(harness.Start(@case));

        var config = harness.Transport.Calls.Should().ContainSingle().Subject.Config;
        config.ResponseMimeType.Should().Be("application/json");
        config.ResponseSchema.ShouldBeBatchSchema(@case.ArrayFields);
        config.SystemInstruction.Should().NotBeNull();
        config.SystemInstruction!.Parts.Should().ContainSingle().Which.Text.Should().Be(@case.ExpectedPrompt);
        config.Temperature.Should().BeNull();
        config.TopP.Should().BeNull();
        config.TopK.Should().BeNull();
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task Payload_EqualsRequestPayloadsOutput(string name)
    {
        var @case = GatewayCase.Get(name);
        var harness = new GatewayHarness();
        harness.Transport.Respond(@case.ValidResponse);

        await harness.Finish(harness.Start(@case));

        harness.Transport.Calls.Should().ContainSingle().Which.Payload.Should().Be(@case.ExpectedPayload(BatchKind.Valid));
    }

    [Fact]
    public async Task TitlesPayload_SerializesEmptyMainArtistsAsEmptyArray()
    {
        var harness = new GatewayHarness();
        harness.Transport.Respond(GatewayCase.Get(GatewayCase.Titles).ValidResponse);

        await harness.Finish(harness.Start(GatewayCase.Get(GatewayCase.Titles)));

        harness.Transport.Calls.Should().ContainSingle().Which.Payload
            .Should().Contain("{\"id\":2,\"main_artists\":[],\"title\":\"Consequence (feat. Saya)\"}");
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task ValidResponse_MapsToResultRecords_WithZeroRetries(string name)
    {
        var @case = GatewayCase.Get(name);
        var harness = new GatewayHarness();
        harness.Transport.Respond(@case.ValidResponse);

        var outcome = await harness.Finish(harness.Start(@case));

        outcome.RetryCount.Should().Be(0);
        outcome.Items.Should().BeEquivalentTo(@case.ExpectedItems, o => o.RespectingRuntimeTypes());
        harness.Transport.CallCount.Should().Be(1);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task Retries_ReuseTheSamePayloadAndConfig_BuiltOnce(string name)
    {
        var @case = GatewayCase.Get(name);
        var harness = new GatewayHarness();
        harness.Transport.Respond("not json").Respond(@case.ValidResponse);

        var run = harness.Start(@case);
        await harness.AdvanceBackoffAsync(1);
        var outcome = await harness.Finish(run);

        outcome.RetryCount.Should().Be(1);
        var calls = harness.Transport.Calls;
        calls.Should().HaveCount(2);
        calls[1].Payload.Should().BeSameAs(calls[0].Payload);
        calls[1].Config.Should().BeSameAs(calls[0].Config);
        calls[1].Model.Should().Be(calls[0].Model);
    }

    [Fact]
    public async Task DefaultCancellationToken_IsAccepted_ByAllThreeMethods()
    {
        var harness = new GatewayHarness();
        harness.Transport
            .Respond(GatewayCase.Get(GatewayCase.Credits).ValidResponse)
            .Respond(GatewayCase.Get(GatewayCase.Albums).ValidResponse)
            .Respond(GatewayCase.Get(GatewayCase.Titles).ValidResponse);

        var credits = await harness.Gateway.DecomposeCreditsAsync(GatewayCase.CreditBatch(BatchKind.Valid)!);
        var albums = await harness.Gateway.ExtractAlbumCuratorsAsync(GatewayCase.AlbumBatch(BatchKind.Valid)!);
        var titles = await harness.Gateway.ExtractTitleArtistsAsync(GatewayCase.TitleBatch(BatchKind.Valid)!);

        credits.Items.Should().HaveCount(2);
        albums.Items.Should().HaveCount(2);
        titles.Items.Should().HaveCount(2);
        harness.Transport.Calls.Select(c => c.Config.SystemInstruction!.Parts![0].Text)
            .Should().Equal(ExpectedPrompts.DecomposeCredits, ExpectedPrompts.ExtractAlbumCurators, ExpectedPrompts.ExtractTitleArtists);
    }
}
