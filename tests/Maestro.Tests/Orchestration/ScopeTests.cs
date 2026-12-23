using Microsoft.Extensions.DependencyInjection;
using static Maestro.Tests.Orchestration.FakeRouteTable;

namespace Maestro.Tests.Orchestration;

public class ScopeTests
{
    sealed class Connection : IDisposable
    {
        public bool Disposed { get; private set; }

        public void Dispose() => Disposed = true;
    }

    [Fact]
    public async Task Each_call_gets_its_own_scope_that_is_disposed_afterwards()
    {
        await using var services = new ServiceCollection()
            .AddScoped<Connection>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        var seen = new List<Connection>();
        var orchestrator = new Orchestrator(
            With("a", c =>
            {
                var connection = c.Services.GetRequiredService<Connection>();
                Assert.Same(connection, c.Services.GetRequiredService<Connection>());
                Assert.False(connection.Disposed);
                seen.Add(connection);
                c.Data.WriteNullValue();
            }),
            services);

        Assert.Equal("""{"id":1,"ok":true,"data":null}""", await orchestrator.HandleAsync("""{"id":1,"route":"a"}"""));
        Assert.Equal("""{"id":2,"ok":true,"data":null}""", await orchestrator.HandleAsync("""{"id":2,"route":"a"}"""));

        Assert.Equal(2, seen.Distinct().Count());
        Assert.All(seen, connection => Assert.True(connection.Disposed));
    }

    [Fact]
    public async Task Services_without_scopes_are_used_directly()
    {
        var services = new PlainServices();
        IServiceProvider? seen = null;

        await new Orchestrator(With("a", c => { seen = c.Services; }), services).HandleAsync("""{"id":1,"route":"a"}""");

        Assert.Same(services, seen);
    }

    sealed class PlainServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
