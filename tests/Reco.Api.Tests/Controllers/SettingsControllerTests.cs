using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute.ExceptionExtensions;
using Reco.Api.Controllers;
using Reco.Api.DTOs;
using Reco.Application.SettingsAndPrompts.Settings;
using Reco.Domain.Common;

namespace Reco.Api.Tests.Controllers;

public class SettingsControllerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly SettingsController _sut;
    private readonly CancellationToken _ct = new CancellationTokenSource().Token;

    public SettingsControllerTests() => _sut = new SettingsController(_sender);

    [Fact]
    public async Task GetSettings_MapsEveryItemUnmasked_IntoSettingsResponse()
    {
        IReadOnlyList<SettingItem> items =
        [
            new("GEMINI_API_KEY", "secret-gemini"),
            new("GEMINI_MODEL", "gemini-2.5-pro"),
        ];
        _sender.Send(Arg.Any<GetSettingsQuery>(), _ct).Returns(items);

        var response = await _sut.GetSettings(_ct);

        response.Settings.Should().Equal(
            new SettingsEntry("GEMINI_API_KEY", "secret-gemini"),
            new SettingsEntry("GEMINI_MODEL", "gemini-2.5-pro"));
    }

    [Fact]
    public async Task GetDefaults_ReturnsOkWithTheFlatDictionary()
    {
        IReadOnlyDictionary<string, string> defaults = new Dictionary<string, string> { ["GEMINI_MODEL"] = "gemini-2.5-pro" };
        _sender.Send(Arg.Any<GetSettingDefaultsQuery>(), _ct).Returns(defaults);

        var result = await _sut.GetDefaults(_ct);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(defaults);
    }

    [Fact]
    public async Task UpdateSettings_SendsTheRawDictionary_AndReturnsNoContent()
    {
        var settings = new Dictionary<string, string?> { ["GEMINI_MODEL"] = "m", ["OLD"] = null };

        var result = await _sut.UpdateSettings(new UpdateSettingsRequest(settings), _ct);

        result.Should().BeOfType<NoContentResult>();
        await _sender.Received(1).Send(
            Arg.Is<UpdateSettingsCommand>(c => ReferenceEquals(c.Settings, settings)), _ct);
    }

    [Fact]
    public async Task UpdateSettings_DomainException_ReturnsBadRequestWithError()
    {
        _sender.Send(Arg.Any<UpdateSettingsCommand>(), _ct).ThrowsAsync(new DomainException("Setting key is required."));

        var result = await _sut.UpdateSettings(new UpdateSettingsRequest(new Dictionary<string, string?> { [" "] = "x" }), _ct);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        JsonSerializer.Serialize(badRequest.Value).Should().Be(JsonSerializer.Serialize(new { error = "Setting key is required." }));
    }
}
