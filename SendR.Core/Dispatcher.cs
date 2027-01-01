using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using SendR.Core.Abstractions;
using SendR.Core.Exceptions;

namespace SendR.Core;

public delegate Task<TResponse> RequestHandlerInvoker<TResponse>(
    IServiceProvider serviceProvider,
    IRequest<TResponse> request,
    CancellationToken cancellationToken);

public sealed class Dispatcher
{
    private readonly ConcurrentDictionary<(Type, Type), Lazy<Delegate>> _cache = [];

    private static readonly MethodInfo CreateRequestHandlerInvokerMethodInfo =
        typeof(Dispatcher).GetMethod(
            nameof(CreateRequestHandlerInvoker),
            BindingFlags.NonPublic | BindingFlags.Static)!;

    internal RequestHandlerInvoker<TResponse> GetInvoker<TResponse>(Type requestType)
    {
        var responseType = typeof(TResponse);
        var types = (requestType, responseType);
        var invoker = _cache.GetOrAdd(
            types,
            static (key) => new Lazy<Delegate>(() =>
            {
                var invokerCreator = CreateRequestHandlerInvokerMethodInfo
                    .MakeGenericMethod(key.Item1, key.Item2);
                return (Delegate)invokerCreator.Invoke(null, null)!;
            }));

        return (RequestHandlerInvoker<TResponse>)invoker.Value;
    }

    private static RequestHandlerInvoker<TResponse> CreateRequestHandlerInvoker<TRequest, TResponse>() where TRequest : IRequest<TResponse>
    {
        return (serviceProvider, request, cancellationToken) =>
            {
                if (request is not TRequest typedRequest)
                {
                    throw new InvalidRequestTypeException(typeof(TRequest), request);
                }

                var service = serviceProvider.GetService<IRequestHandler<TRequest, TResponse>>()
                    ?? throw new NoHandlerRegisteredException(typeof(TRequest));
                return service.Handle(typedRequest, cancellationToken);
            };
    }
}
