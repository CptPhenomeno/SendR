using System.Reflection;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using SendR.Core;
using SendR.Core.Abstractions;
using SendR.Test.Common.Fixtures;

namespace SendR.Test.SenderTests;

public sealed class SenderTests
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
    public async Task Send_RequestWithoutResponse_InvokesRegisteredHandler()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var sender = new Sender(scope.ServiceProvider);
        var command = new FakeCommand();

        await sender.Send(command, CancellationToken.None);

        var handler = scope.ServiceProvider.GetRequiredService<IRequestHandler<FakeCommand>>()
            .Should().BeOfType<FakeCommandHandler>().Which;
        handler.HandledCommand.Should().BeSameAs(command);
        handler.ReceivedToken.Should().Be(CancellationToken.None);
    }

    [Fact]
    public async Task Send_ForwardsCancellationToken()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var sender = new Sender(scope.ServiceProvider);
        var command = new FakeCommand();
        using var cts = new CancellationTokenSource();

        await sender.Send(command, cts.Token);

        var handler = scope.ServiceProvider.GetRequiredService<IRequestHandler<FakeCommand>>()
            .Should().BeOfType<FakeCommandHandler>().Which;
        handler.ReceivedToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Send_RequestWithResponse_InvokesRegisteredHandlerAndReturnsResponse()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var sender = new Sender(scope.ServiceProvider);
        var expected = Guid.NewGuid();
        var command = new FakeCommandWithResponse(expected);
        using var cts = new CancellationTokenSource();

        Guid result = await sender.Send<Guid>(command, cts.Token);

        result.Should().Be(expected);
        var handler = scope.ServiceProvider
            .GetRequiredService<IRequestHandler<FakeCommandWithResponse, Guid>>()
            .Should().BeOfType<FakeCommandWithResponseHandler>().Which;
        handler.HandledCommand.Should().BeSameAs(command);
        handler.ReceivedToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Send_Query_InvokesRegisteredHandlerAndReturnsResponse()
    {
        var services = CreateServices();
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var sender = new Sender(scope.ServiceProvider);
        var query = new FakeQuery();
        using var cts = new CancellationTokenSource();

        string result = await sender.Send<string>(query, cts.Token);

        result.Should().Be("query-result");
        var handler = scope.ServiceProvider
            .GetRequiredService<IRequestHandler<FakeQuery, string>>()
            .Should().BeOfType<FakeQueryHandler>().Which;
        handler.HandledQuery.Should().BeSameAs(query);
        handler.ReceivedToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Send_RequestWithoutResponse_NoHandler_ThrowsInvalidOperationException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var sender = new Sender(provider);

        Func<Task> act = () => sender.Send(new FakeCommand());

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{nameof(FakeCommand)}*");
    }

    [Fact]
    public async Task Send_RequestWithResponse_NoHandler_ThrowsInvalidOperationException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var sender = new Sender(provider);

        Func<Task> act = () => sender.Send<Guid>(new FakeCommandWithResponse(Guid.NewGuid()));

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{nameof(FakeCommandWithResponse)}*");
    }

    [Fact]
    public async Task Send_Query_NoHandler_ThrowsInvalidOperationException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var sender = new Sender(provider);

        Func<Task> act = () => sender.Send<string>(new FakeQuery());

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{nameof(FakeQuery)}*");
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
        var command = new FakeCommand();

        sender1.Should().NotBeSameAs(sender2);

        await sender1.Send(command, CancellationToken.None);

        var handler1 = scope1.ServiceProvider.GetRequiredService<IRequestHandler<FakeCommand>>();
        var handler2 = scope2.ServiceProvider.GetRequiredService<IRequestHandler<FakeCommand>>();
        handler1.Should().BeOfType<FakeCommandHandler>().Which.HandledCommand.Should().BeSameAs(command);
        handler2.Should().BeOfType<FakeCommandHandler>().Which.HandledCommand.Should().BeNull();
    }
}
