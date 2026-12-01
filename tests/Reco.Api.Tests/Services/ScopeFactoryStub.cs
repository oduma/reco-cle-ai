using Microsoft.Extensions.DependencyInjection;

namespace Reco.Api.Tests.Services;

/// <summary>
/// An NSubstitute-backed <see cref="IServiceScopeFactory"/> whose every scope resolves the given
/// services and records how many scopes were created and disposed.
/// </summary>
internal sealed class ScopeFactoryStub
{
    private readonly Dictionary<Type, object> _services = [];

    public ScopeFactoryStub()
    {
        Factory = Substitute.For<IServiceScopeFactory>();
        Factory.CreateScope().Returns(_ => CreateScope());
    }

    public IServiceScopeFactory Factory { get; }

    public int Created { get; private set; }

    public int Disposed { get; private set; }

    public ScopeFactoryStub With<T>(T service)
        where T : class
    {
        _services[typeof(T)] = service;
        return this;
    }

    private IServiceScope CreateScope()
    {
        Created++;
        var provider = Substitute.For<IServiceProvider>();
        provider.GetService(Arg.Any<Type>()).Returns(call => _services.GetValueOrDefault(call.Arg<Type>()));

        // CreateAsyncScope wraps CreateScope; AsyncServiceScope.DisposeAsync falls back to
        // Dispose when the scope is not IAsyncDisposable.
        var scope = Substitute.For<IServiceScope>();
        scope.ServiceProvider.Returns(provider);
        scope.When(s => s.Dispose()).Do(_ => Disposed++);
        return scope;
    }
}
