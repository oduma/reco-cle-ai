using ConCal.Llm.Transport;
using Google.GenAI.Types;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>One captured <see cref="IGeminiContentTransport.GenerateAsync"/> call.</summary>
internal sealed record TransportCall(string Model, string Payload, GenerateContentConfig Config, CancellationToken Token);

/// <summary>
/// Hand-written <see cref="IGeminiContentTransport"/>: records each call, then plays the next scripted step. When the
/// script runs out, the optional <see cref="Always"/> step repeats forever; otherwise the call fails the test.
/// </summary>
internal sealed class FakeContentTransport : IGeminiContentTransport
{
    private readonly object _gate = new();
    private readonly Queue<Func<CancellationToken, Task<string?>>> _steps = new();
    private readonly List<TransportCall> _calls = [];
    private Func<CancellationToken, Task<string?>>? _always;

    public IReadOnlyList<TransportCall> Calls
    {
        get
        {
            lock (_gate)
            {
                return [.. _calls];
            }
        }
    }

    public int CallCount => Calls.Count;

    public FakeContentTransport Respond(string? text) => Add(_ => Task.FromResult(text));

    public FakeContentTransport Throw(Exception ex) => Add(_ => Task.FromException<string?>(ex));

    /// <summary>Never completes on its own; ends only when the attempt token is cancelled.</summary>
    public FakeContentTransport Hang() => Add(async ct =>
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, ct);
        return null;
    });

    public FakeContentTransport Always(string? text)
    {
        lock (_gate)
        {
            _always = _ => Task.FromResult(text);
        }

        return this;
    }

    public FakeContentTransport AlwaysThrow(Func<Exception> factory)
    {
        lock (_gate)
        {
            _always = _ => Task.FromException<string?>(factory());
        }

        return this;
    }

    public FakeContentTransport AlwaysHang()
    {
        lock (_gate)
        {
            _always = async ct =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                return null;
            };
        }

        return this;
    }

    public Task<string?> GenerateAsync(
        string model, string userPayloadJson, GenerateContentConfig config, CancellationToken cancellationToken)
    {
        Func<CancellationToken, Task<string?>> step;
        lock (_gate)
        {
            _calls.Add(new TransportCall(model, userPayloadJson, config, cancellationToken));
            step = _steps.Count > 0
                ? _steps.Dequeue()
                : _always ?? (_ => throw new Xunit.Sdk.XunitException("FakeContentTransport script exhausted."));
        }

        return step(cancellationToken);
    }

    private FakeContentTransport Add(Func<CancellationToken, Task<string?>> step)
    {
        lock (_gate)
        {
            _steps.Enqueue(step);
        }

        return this;
    }
}
