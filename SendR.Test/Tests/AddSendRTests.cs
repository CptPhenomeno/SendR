using System.Reflection;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using SendR.Core;
using SendR.Core.Abstractions;
using SendR.Test.Common.Fixtures;

namespace SendR.Test.Tests;

public sealed class AddSendRTests
{
    private static readonly Assembly[] TestAssemblies = [typeof(FakeRequest).Assembly];

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSendR(TestAssemblies);
        return services;
    }

    private static ServiceProvider BuildProvider(ServiceCollection services)
        => services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

    [Fact]
    public void AddSendR_EmptyAssemblies_RegistersSenderAndDispatcher()
    {
        var services = new ServiceCollection();

        services.AddSendR([]);

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(Sender) &&
            d.ImplementationType == typeof(Sender) &&
            d.Lifetime == ServiceLifetime.Scoped);
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(Dispatcher) &&
            d.ImplementationType == typeof(Dispatcher) &&
            d.Lifetime == ServiceLifetime.Singleton);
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
    public void AddSendR_RegistersRequestHandlerWithoutResponse()
    {
        var services = CreateServices();

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IRequestHandler<FakeRequest>) &&
            d.ImplementationType == typeof(FakeRequestHandler) &&
            d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddSendR_RegistersRequestHandlerWithResponse()
    {
        var services = CreateServices();

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IRequestHandler<FakeRequestWithResponse, Guid>) &&
            d.ImplementationType == typeof(FakeRequestWithResponseHandler) &&
            d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddSendR_RegistersStringRequestHandler()
    {
        var services = CreateServices();

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IRequestHandler<FakeStringRequest, string>) &&
            d.ImplementationType == typeof(FakeStringRequestHandler) &&
            d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddSendR_RegistersAllInterfacesOfMultiInterfaceHandler()
    {
        var services = CreateServices();

        services.Should().Contain(d =>
            d.ServiceType == typeof(IRequestHandler<MultiRequest>) &&
            d.ImplementationType == typeof(MultiHandler));
        services.Should().Contain(d =>
            d.ServiceType == typeof(IRequestHandler<MultiRequestWithResponse, bool>) &&
            d.ImplementationType == typeof(MultiHandler));

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IRequestHandler<MultiRequest>>()
            .Should().BeOfType<MultiHandler>();
        scope.ServiceProvider.GetRequiredService<IRequestHandler<MultiRequestWithResponse, bool>>()
            .Should().BeOfType<MultiHandler>();
    }

    [Fact]
    public void AddSendR_MultiInterfaceHandler_IsRegisteredOncePerInterface()
    {
        var services = CreateServices();

        services.Where(d => d.ImplementationType == typeof(MultiHandler))
            .Should().HaveCount(2);
    }

    [Fact]
    public void AddSendR_DoesNotRegisterConcreteHandlerTypes()
    {
        var services = CreateServices();

        services.Should().NotContain(d =>
            d.ServiceType == typeof(FakeRequestHandler) ||
            d.ServiceType == typeof(FakeRequestWithResponseHandler) ||
            d.ServiceType == typeof(FakeStringRequestHandler) ||
            d.ServiceType == typeof(MultiHandler));

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetService<FakeRequestHandler>().Should().BeNull();
    }

    [Fact]
    public void AddSendR_DoesNotRegisterNonHandlerTypes()
    {
        var services = CreateServices();

        services.Should().NotContain(d =>
            d.ServiceType == typeof(DummyService) ||
            d.ServiceType == typeof(MarkerOnlyRequest) ||
            d.ServiceType == typeof(IRequest));

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetService<DummyService>().Should().BeNull();
        scope.ServiceProvider.GetService<MarkerOnlyRequest>().Should().BeNull();
        scope.ServiceProvider.GetService<IRequest>().Should().BeNull();
    }

    [Fact]
    public void AddSendR_DoesNotRegisterHandlersFromAssembliesNotPassed()
    {
        var services = new ServiceCollection();

        services.AddSendR([typeof(Core.Extensions).Assembly]);

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetService<IRequestHandler<FakeRequest>>().Should().BeNull();
        scope.ServiceProvider.GetService<IRequestHandler<FakeStringRequest, string>>().Should().BeNull();
    }

    [Fact]
    public void AddSendR_HandlersAreScoped()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        var first = scope1.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequest>>();
        var second = scope1.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequest>>();
        var other = scope2.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequest>>();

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
        scope.ServiceProvider.GetRequiredService<IRequestHandler<FakeStringRequest, string>>().Should().NotBeNull();
    }

    [Fact]
    public void AddSendR_DuplicateAssemblies_StillResolvesHandlers()
    {
        var services = new ServiceCollection();

        services.AddSendR([typeof(FakeRequest).Assembly, typeof(FakeRequest).Assembly]);

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequest>>()
            .Should().BeOfType<FakeRequestHandler>();
    }

    [Fact]
    public async Task AddSendR_ResolvedRequestHandler_HandlesRequest()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        using var cts = new CancellationTokenSource();
        var request = new FakeRequest();

        var handler = scope.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequest>>();
        await handler.Handle(request, cts.Token);

        var concrete = handler.Should().BeOfType<FakeRequestHandler>().Which;
        concrete.HandledRequest.Should().BeSameAs(request);
        concrete.ReceivedToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task AddSendR_ResolvedRequestWithResponseHandler_ReturnsResponse()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var expected = Guid.NewGuid();

        var handler = scope.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequestWithResponse, Guid>>();
        var result = await handler.Handle(new FakeRequestWithResponse(expected), TestContext.Current.CancellationToken);

        result.Should().Be(expected);
    }

    [Fact]
    public async Task AddSendR_ResolvedStringRequestHandler_ReturnsResponse()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<IRequestHandler<FakeStringRequest, string>>();
        var result = await handler.Handle(new FakeStringRequest(), TestContext.Current.CancellationToken);

        result.Should().Be("request-result");
    }
}
