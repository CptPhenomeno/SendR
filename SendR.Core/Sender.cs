using SendR.Core.Abstractions;

namespace SendR.Core;

public sealed class Sender(IServiceProvider serviceProvider)
{
    public Task Send(IRequest request, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
