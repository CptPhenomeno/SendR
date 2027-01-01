using Microsoft.Extensions.DependencyInjection;
using SendR.Core.Abstractions;
using SendR.Core.Exceptions;

namespace SendR.Core;

public sealed class Sender(IServiceProvider serviceProvider, Dispatcher dispatcher)
{
    public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest
    {
        ArgumentNullException.ThrowIfNull(request);

        var handler = serviceProvider.GetService<IRequestHandler<TRequest>>()
            ?? throw new NoHandlerRegisteredException(typeof(TRequest));
        return handler.Handle(request, cancellationToken);
    }

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var handler = dispatcher.GetInvoker<TResponse>(request.GetType());
        return handler(serviceProvider, request, cancellationToken)!;
    }
}
