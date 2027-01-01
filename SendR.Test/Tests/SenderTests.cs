using System.Reflection;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using SendR.Core;
using SendR.Core.Abstractions;
using SendR.Core.Exceptions;
using SendR.Test.Common.Fixtures;

namespace SendR.Test.Tests;

public sealed class SenderTests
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
    public async Task Send_RequestWithoutResponse_InvokesRegisteredHandler()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var sender = new Sender(scope.ServiceProvider, new Dispatcher());
        var request = new FakeRequest();

        await sender.Send(request, CancellationToken.None);

        var handler = scope.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequest>>()
            .Should().BeOfType<FakeRequestHandler>().Which;
        handler.HandledRequest.Should().BeSameAs(request);
        handler.ReceivedToken.Should().Be(CancellationToken.None);
    }

    [Fact]
    public async Task Send_ForwardsCancellationToken()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var sender = new Sender(scope.ServiceProvider, new Dispatcher());
        var request = new FakeRequest();
        using var cts = new CancellationTokenSource();

        await sender.Send(request, cts.Token);

        var handler = scope.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequest>>()
            .Should().BeOfType<FakeRequestHandler>().Which;
        handler.ReceivedToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Send_RequestWithResponse_InvokesRegisteredHandlerAndReturnsResponse()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var sender = new Sender(scope.ServiceProvider, new Dispatcher());
        var expected = Guid.NewGuid();
        var request = new FakeRequestWithResponse(expected);
        using var cts = new CancellationTokenSource();

        Guid result = await sender.Send<Guid>(request, cts.Token);

        result.Should().Be(expected);
        var handler = scope.ServiceProvider
            .GetRequiredService<IRequestHandler<FakeRequestWithResponse, Guid>>()
            .Should().BeOfType<FakeRequestWithResponseHandler>().Which;
        handler.HandledRequest.Should().BeSameAs(request);
        handler.ReceivedToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Send_StringRequest_InvokesRegisteredHandlerAndReturnsResponse()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var sender = new Sender(scope.ServiceProvider, new Dispatcher());
        var request = new FakeStringRequest();
        using var cts = new CancellationTokenSource();

        string result = await sender.Send<string>(request, cts.Token);

        result.Should().Be("request-result");
        var handler = scope.ServiceProvider
            .GetRequiredService<IRequestHandler<FakeStringRequest, string>>()
            .Should().BeOfType<FakeStringRequestHandler>().Which;
        handler.HandledRequest.Should().BeSameAs(request);
        handler.ReceivedToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Send_RequestWithoutResponse_NullRequest_ThrowsArgumentNullException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var sender = new Sender(provider, new Dispatcher());
        FakeRequest request = null!;

        Func<Task> act = () => sender.Send(request);

        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("request");
    }

    [Fact]
    public async Task Send_RequestWithResponse_NullRequest_ThrowsArgumentNullException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var sender = new Sender(provider, new Dispatcher());
        IRequest<Guid> request = null!;

        Func<Task> act = () => sender.Send<Guid>(request);

        await act.Should().ThrowAsync<ArgumentNullException>()
            .WithParameterName("request");
    }

    [Fact]
    public async Task Send_RequestWithoutResponse_NoHandler_ThrowsNoHandlerRegisteredException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var sender = new Sender(provider, new Dispatcher());

        Func<Task> act = () => sender.Send(new FakeRequest());

        await act.Should().ThrowAsync<NoHandlerRegisteredException>()
            .WithMessage($"*{nameof(FakeRequest)}*");
    }

    [Fact]
    public async Task Send_RequestWithResponse_NoHandler_ThrowsNoHandlerRegisteredException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var sender = new Sender(provider, new Dispatcher());

        Func<Task> act = () => sender.Send<Guid>(new FakeRequestWithResponse(Guid.NewGuid()));

        await act.Should().ThrowAsync<NoHandlerRegisteredException>()
            .WithMessage($"*{nameof(FakeRequestWithResponse)}*");
    }

    [Fact]
    public async Task Send_StringRequest_NoHandler_ThrowsNoHandlerRegisteredException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var sender = new Sender(provider, new Dispatcher());

        Func<Task> act = () => sender.Send<string>(new FakeStringRequest());

        await act.Should().ThrowAsync<NoHandlerRegisteredException>()
            .WithMessage($"*{nameof(FakeStringRequest)}*");
    }

    [Fact]
    public async Task Sender_ResolvedFromDifferentScopes_UsesScopedHandlerInstances()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();
        var sender1 = scope1.ServiceProvider.GetRequiredService<Sender>();
        var sender2 = scope2.ServiceProvider.GetRequiredService<Sender>();
        var request = new FakeRequest();

        sender1.Should().NotBeSameAs(sender2);

        await sender1.Send(request, CancellationToken.None);

        var handler1 = scope1.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequest>>();
        var handler2 = scope2.ServiceProvider.GetRequiredService<IRequestHandler<FakeRequest>>();
        handler1.Should().BeOfType<FakeRequestHandler>().Which.HandledRequest.Should().BeSameAs(request);
        handler2.Should().BeOfType<FakeRequestHandler>().Which.HandledRequest.Should().BeNull();
    }
}
