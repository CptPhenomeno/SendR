using System.Reflection;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using SendR.Core;
using SendR.Core.Abstractions;
using SendR.Core.Exceptions;
using SendR.Test.Common.Fixtures;

namespace SendR.Test.Tests;

public sealed class DispatcherTests
{
    private static readonly Assembly[] TestAssemblies = [typeof(FakeRequest).Assembly];

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSendR(TestAssemblies);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    [Fact]
    public async Task GetInvoker_RequestWithResponse_ResolvesHandlerAndReturnsResponse()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var dispatcher = new Dispatcher();
        var expected = Guid.NewGuid();
        var request = new FakeRequestWithResponse(expected);
        using var cts = new CancellationTokenSource();

        var invoker = dispatcher.GetInvoker<Guid>(typeof(FakeRequestWithResponse));
        Guid result = await invoker(scope.ServiceProvider, request, cts.Token);

        result.Should().Be(expected);
        var handler = scope.ServiceProvider
            .GetRequiredService<IRequestHandler<FakeRequestWithResponse, Guid>>()
            .Should().BeOfType<FakeRequestWithResponseHandler>().Which;
        handler.HandledRequest.Should().BeSameAs(request);
        handler.ReceivedToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task GetInvoker_StringRequest_ResolvesHandlerAndReturnsTypedResponse()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var dispatcher = new Dispatcher();
        var request = new FakeStringRequest();

        var invoker = dispatcher.GetInvoker<string>(typeof(FakeStringRequest));
        string result = await invoker(scope.ServiceProvider, request, CancellationToken.None);

        result.Should().Be("request-result");
        var handler = scope.ServiceProvider
            .GetRequiredService<IRequestHandler<FakeStringRequest, string>>()
            .Should().BeOfType<FakeStringRequestHandler>().Which;
        handler.HandledRequest.Should().BeSameAs(request);
    }

    [Fact]
    public void GetInvoker_SameRequestAndResponseType_ReturnsCachedInvoker()
    {
        var dispatcher = new Dispatcher();

        var first = dispatcher.GetInvoker<Guid>(typeof(FakeRequestWithResponse));
        var second = dispatcher.GetInvoker<Guid>(typeof(FakeRequestWithResponse));

        second.Should().BeSameAs(first);
    }

    [Fact]
    public async Task GetInvoker_DifferentRequestsWithSameResponseType_ReturnDistinctInvokers()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var dispatcher = new Dispatcher();
        var firstRequest = new FakeRequestWithResponse(Guid.NewGuid());
        var secondRequest = new AlternativeGuidRequest(Guid.NewGuid());

        var firstInvoker = dispatcher.GetInvoker<Guid>(typeof(FakeRequestWithResponse));
        var secondInvoker = dispatcher.GetInvoker<Guid>(typeof(AlternativeGuidRequest));

        secondInvoker.Should().NotBeSameAs(firstInvoker);

        Guid firstResult = await firstInvoker(scope.ServiceProvider, firstRequest, CancellationToken.None);
        Guid secondResult = await secondInvoker(scope.ServiceProvider, secondRequest, CancellationToken.None);

        firstResult.Should().Be(firstRequest.Response);
        secondResult.Should().Be(secondRequest.Response);
    }

    [Fact]
    public async Task GetInvoker_SameRequestWithDifferentResponseTypes_ReturnDistinctInvokers()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var dispatcher = new Dispatcher();
        var request = new DualResponseRequest(Guid.NewGuid());

        var guidInvoker = dispatcher.GetInvoker<Guid>(typeof(DualResponseRequest));
        var stringInvoker = dispatcher.GetInvoker<string>(typeof(DualResponseRequest));

        Guid guidResult = await guidInvoker(scope.ServiceProvider, request, CancellationToken.None);
        string stringResult = await stringInvoker(scope.ServiceProvider, request, CancellationToken.None);

        guidResult.Should().Be(request.Response);
        stringResult.Should().Be("dual-response");
    }

    [Fact]
    public async Task GetInvoker_UsesServiceProviderPassedAtInvocationTime()
    {
        using var firstProvider = BuildProvider();
        using var secondProvider = BuildProvider();
        using var firstScope = firstProvider.CreateScope();
        using var secondScope = secondProvider.CreateScope();
        var dispatcher = new Dispatcher();
        var firstRequest = new FakeRequestWithResponse(Guid.NewGuid());
        var secondRequest = new FakeRequestWithResponse(Guid.NewGuid());

        var invoker = dispatcher.GetInvoker<Guid>(typeof(FakeRequestWithResponse));

        Guid firstResult = await invoker(firstScope.ServiceProvider, firstRequest, CancellationToken.None);
        Guid secondResult = await invoker(secondScope.ServiceProvider, secondRequest, CancellationToken.None);

        firstResult.Should().Be(firstRequest.Response);
        secondResult.Should().Be(secondRequest.Response);

        var firstHandler = firstScope.ServiceProvider
            .GetRequiredService<IRequestHandler<FakeRequestWithResponse, Guid>>()
            .Should().BeOfType<FakeRequestWithResponseHandler>().Which;
        var secondHandler = secondScope.ServiceProvider
            .GetRequiredService<IRequestHandler<FakeRequestWithResponse, Guid>>()
            .Should().BeOfType<FakeRequestWithResponseHandler>().Which;

        firstHandler.HandledRequest.Should().BeSameAs(firstRequest);
        secondHandler.HandledRequest.Should().BeSameAs(secondRequest);
    }

    [Fact]
    public async Task GetInvoker_NoHandlerRegistered_ThrowsNoHandlerRegisteredExceptionForRequestType()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var dispatcher = new Dispatcher();
        var request = new FakeRequestWithResponse(Guid.NewGuid());

        Func<Task> act = async () =>
        {
            var invoker = dispatcher.GetInvoker<Guid>(typeof(FakeRequestWithResponse));
            await invoker(provider, request, CancellationToken.None);
        };

        await act.Should().ThrowAsync<NoHandlerRegisteredException>()
            .WithMessage($"*{nameof(FakeRequestWithResponse)}*");
    }

    [Fact]
    public async Task GetInvoker_ConcurrentCallsForSamePair_ReturnSameCachedInvoker()
    {
        var dispatcher = new Dispatcher();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, 32)
            .Select(async _ =>
            {
                await gate.Task;
                return dispatcher.GetInvoker<Guid>(typeof(FakeRequestWithResponse));
            })
            .ToArray();

        gate.SetResult(true);
        var invokers = await Task.WhenAll(tasks);

        foreach (var invoker in invokers)
        {
            invoker.Should().BeSameAs(invokers[0]);
        }
    }

    [Fact]
    public async Task Invoker_RequestInstanceTypeDifferentFromCachedType_ThrowsInvalidRequestTypeException()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var dispatcher = new Dispatcher();
        var invoker = dispatcher.GetInvoker<Guid>(typeof(FakeRequestWithResponse));
        var request = new AlternativeGuidRequest(Guid.NewGuid());

        Func<Task> act = async () =>
        {
            await invoker(scope.ServiceProvider, request, CancellationToken.None);
        };

        await act.Should().ThrowAsync<InvalidRequestTypeException>()
            .WithMessage($"*{nameof(FakeRequestWithResponse)}*{nameof(AlternativeGuidRequest)}*")
            .WithParameterName("request");
    }

    [Fact]
    public async Task Invoker_NullRequest_ThrowsInvalidRequestTypeException()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var dispatcher = new Dispatcher();
        var invoker = dispatcher.GetInvoker<Guid>(typeof(FakeRequestWithResponse));

        Func<Task> act = async () =>
        {
            await invoker(scope.ServiceProvider, null!, CancellationToken.None);
        };

        await act.Should().ThrowAsync<InvalidRequestTypeException>()
            .WithMessage($"*{nameof(FakeRequestWithResponse)}*null*")
            .WithParameterName("request");
    }
}
