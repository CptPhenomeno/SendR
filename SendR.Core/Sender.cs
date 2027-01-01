using Microsoft.Extensions.DependencyInjection;
using SendR.Core.Abstractions;

namespace SendR.Core;

public sealed class Sender(IServiceProvider serviceProvider)
{
    public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest
    {
        var handler = serviceProvider.GetService<IRequestHandler<TRequest>>()
            ?? throw NoHandlerRegistered(typeof(TRequest));
        return handler.Handle(request, cancellationToken);
    }

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        var method = this.GetType().GetMethod(
                "FindRequiredService",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .MakeGenericMethod(request.GetType(), typeof(TResponse));

        var response = (Task<TResponse>?)method.Invoke(this, [request, cancellationToken])!;
        return response ?? throw NoHandlerRegistered(request.GetType());
    }

#pragma warning disable IDE0051
    private Task<TResponse>? FindRequiredService<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken) where TRequest : IRequest<TResponse>
    {
        var generic = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        var service = serviceProvider.GetService(generic) as IRequestHandler<TRequest, TResponse>;
        return service?.Handle(request, cancellationToken);
    }
#pragma warning restore IDE0051

    private static InvalidOperationException NoHandlerRegistered(Type requestType)
        => new($@"No handler registered for request type '{requestType.FullName}'.
            Ensure an IRequestHandler for this request is registered by passing its assembly to AddSendR.");
}
