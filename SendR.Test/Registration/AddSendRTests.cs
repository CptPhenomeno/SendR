using System.Reflection;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using SendR.Core;
using SendR.Core.Abstractions;
using SendR.Test.Common.Fixtures;

namespace SendR.Test.Registration;

public sealed class AddSendRTests
{
    private static readonly Assembly[] TestAssemblies = [typeof(FakeCommand).Assembly];

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSendR(TestAssemblies);
        return services;
    }

    private static ServiceProvider BuildProvider(ServiceCollection services)
        => services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

    [Fact]
    public void AddSendR_EmptyAssemblies_RegistersOnlySender()
    {
        var services = new ServiceCollection();

        services.AddSendR([]);

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(Sender) &&
            d.ImplementationType == typeof(Sender) &&
            d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddSendR_NullAssemblies_Throws()
    {
        var services = new ServiceCollection();

        var act = () => services.AddSendR(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddSendR_ReturnsSameServiceCollection()
    {
        var services = new ServiceCollection();

        var returned = services.AddSendR(TestAssemblies);

        returned.Should().BeSameAs(services);
    }

    [Fact]
    public void AddSendR_RegistersSenderAsScoped()
    {
        var services = CreateServices();

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(Sender) &&
            d.ImplementationType == typeof(Sender) &&
            d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddSendR_RegistersCommandHandlerWithoutResponse()
    {
        var services = CreateServices();

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(ICommandHandler<FakeCommand>) &&
            d.ImplementationType == typeof(FakeCommandHandler) &&
            d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddSendR_RegistersCommandHandlerWithResponse()
    {
        var services = CreateServices();

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(ICommandHandler<FakeCommandWithResponse, Guid>) &&
            d.ImplementationType == typeof(FakeCommandWithResponseHandler) &&
            d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddSendR_RegistersQueryHandler()
    {
        var services = CreateServices();

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IQueryHandler<FakeQuery, string>) &&
            d.ImplementationType == typeof(FakeQueryHandler) &&
            d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddSendR_RegistersAllInterfacesOfMultiInterfaceHandler()
    {
        var services = CreateServices();

        services.Should().Contain(d =>
            d.ServiceType == typeof(ICommandHandler<MultiCommand>) &&
            d.ImplementationType == typeof(MultiHandler));
        services.Should().Contain(d =>
            d.ServiceType == typeof(IQueryHandler<MultiQuery, bool>) &&
            d.ImplementationType == typeof(MultiHandler));

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<ICommandHandler<MultiCommand>>()
            .Should().BeOfType<MultiHandler>();
        scope.ServiceProvider.GetRequiredService<IQueryHandler<MultiQuery, bool>>()
            .Should().BeOfType<MultiHandler>();
    }

    [Fact]
    public void AddSendR_MultiInterfaceHandler_IsRegisteredOncePerInterface()
    {
        var services = CreateServices();

        services.Where(d => d.ImplementationType == typeof(MultiHandler))
            .Should().HaveCount(4);
    }

    [Fact]
    public void AddSendR_DoesNotRegisterConcreteHandlerTypes()
    {
        var services = CreateServices();

        services.Should().NotContain(d =>
            d.ServiceType == typeof(FakeCommandHandler) ||
            d.ServiceType == typeof(FakeCommandWithResponseHandler) ||
            d.ServiceType == typeof(FakeQueryHandler) ||
            d.ServiceType == typeof(MultiHandler));

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetService<FakeCommandHandler>().Should().BeNull();
    }

    [Fact]
    public void AddSendR_DoesNotRegisterNonHandlerTypes()
    {
        var services = CreateServices();

        services.Should().NotContain(d =>
            d.ServiceType == typeof(DummyService) ||
            d.ServiceType == typeof(MarkerOnlyCommand) ||
            d.ServiceType == typeof(ICommand));

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetService<DummyService>().Should().BeNull();
        scope.ServiceProvider.GetService<MarkerOnlyCommand>().Should().BeNull();
        scope.ServiceProvider.GetService<ICommand>().Should().BeNull();
    }

    [Fact]
    public void AddSendR_DoesNotRegisterHandlersFromAssembliesNotPassed()
    {
        var services = new ServiceCollection();

        services.AddSendR([typeof(Core.Extensions).Assembly]);

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetService<ICommandHandler<FakeCommand>>().Should().BeNull();
        scope.ServiceProvider.GetService<IQueryHandler<FakeQuery, string>>().Should().BeNull();
    }

    [Fact]
    public void AddSendR_HandlersAreScoped()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        var first = scope1.ServiceProvider.GetRequiredService<ICommandHandler<FakeCommand>>();
        var second = scope1.ServiceProvider.GetRequiredService<ICommandHandler<FakeCommand>>();
        var other = scope2.ServiceProvider.GetRequiredService<ICommandHandler<FakeCommand>>();

        first.Should().BeSameAs(second);
        first.Should().NotBeSameAs(other);
    }

    [Fact]
    public void AddSendR_ComposesWithOtherRegistrations()
    {
        var services = new ServiceCollection();
        services.AddSingleton<DummyService>();

        services.AddSendR(TestAssemblies);

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<DummyService>().Should().NotBeNull();
        scope.ServiceProvider.GetRequiredService<IQueryHandler<FakeQuery, string>>().Should().NotBeNull();
    }

    [Fact]
    public void AddSendR_DuplicateAssemblies_StillResolvesHandlers()
    {
        var services = new ServiceCollection();

        services.AddSendR([typeof(FakeCommand).Assembly, typeof(FakeCommand).Assembly]);

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<ICommandHandler<FakeCommand>>()
            .Should().BeOfType<FakeCommandHandler>();
    }

    [Fact]
    public async Task AddSendR_ResolvedCommandHandler_HandlesCommand()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        using var cts = new CancellationTokenSource();
        var command = new FakeCommand();

        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<FakeCommand>>();
        await handler.Handle(command, cts.Token);

        var concrete = handler.Should().BeOfType<FakeCommandHandler>().Which;
        concrete.HandledCommand.Should().BeSameAs(command);
        concrete.ReceivedToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task AddSendR_ResolvedCommandWithResponseHandler_ReturnsResponse()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var expected = Guid.NewGuid();

        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<FakeCommandWithResponse, Guid>>();
        var result = await handler.Handle(new FakeCommandWithResponse(expected), TestContext.Current.CancellationToken);

        result.Should().Be(expected);
    }

    [Fact]
    public async Task AddSendR_ResolvedQueryHandler_ReturnsResponse()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<IQueryHandler<FakeQuery, string>>();
        var result = await handler.Handle(new FakeQuery(), TestContext.Current.CancellationToken);

        result.Should().Be("query-result");
    }
}
