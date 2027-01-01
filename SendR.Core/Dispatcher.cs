using System.Collections.Concurrent;
using System.Reflection;
using SendR.Core.Abstractions;
using SendR.Core.Exceptions;

namespace SendR.Core;

public delegate Task<TResponse> RequestHandlerInvoker<TResponse>(
    IServiceProvider serviceProvider,
    IRequest<TResponse> request,
    CancellationToken cancellationToken);

public sealed class Dispatcher
{
    private readonly ConcurrentDictionary<(Type, Type), Delegate> _cache = [];

    private readonly MethodInfo CreateRequestHandlerInvokerStub =
        typeof(Dispatcher).GetMethod(
            nameof(CreateRequestHandlerInvoker),
            BindingFlags.NonPublic | BindingFlags.Static)!;

    public RequestHandlerInvoker<TResponse> GetInvoker<TResponse>(Type requestType)
    {
        var responseType = typeof(TResponse);
        var types = (requestType, responseType);
        if (!_cache.TryGetValue(types, out var invoker))
        {
            var invokerCreator = CreateRequestHandlerInvokerStub.MakeGenericMethod(requestType, responseType);
            invoker = (Delegate)invokerCreator.Invoke(null, null)!;
            _cache.TryAdd(types, invoker);
        }

        return (RequestHandlerInvoker<TResponse>)invoker;
    }

    private static RequestHandlerInvoker<TResponse> CreateRequestHandlerInvoker<TRequest, TResponse>() where TRequest : IRequest<TResponse>
    {
        return (serviceProvider, request, cancellationToken) =>
            {
                var generic = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
                var service = serviceProvider.GetService(generic) as IRequestHandler<TRequest, TResponse>
                    ?? throw new NoHandlerRegisteredException(typeof(TRequest));
                return service.Handle((TRequest)request, cancellationToken);
            };
    }
}
