using SendR.Core.Abstractions;

namespace SendR.Test.Common.Fixtures;

public sealed class FakeRequestHandler : IRequestHandler<FakeRequest>
{
    public FakeRequest? HandledRequest { get; private set; }
    public CancellationToken ReceivedToken { get; private set; }

    public Task Handle(FakeRequest request, CancellationToken cancellationToken = default)
    {
        HandledRequest = request;
        ReceivedToken = cancellationToken;
        return Task.CompletedTask;
    }
}

public sealed class FakeRequestWithResponseHandler : IRequestHandler<FakeRequestWithResponse, Guid>
{
    public FakeRequestWithResponse? HandledRequest { get; private set; }
    public CancellationToken ReceivedToken { get; private set; }

    public Task<Guid> Handle(FakeRequestWithResponse request, CancellationToken cancellationToken = default)
    {
        HandledRequest = request;
        ReceivedToken = cancellationToken;
        return Task.FromResult(request.Response);
    }
}

public sealed class FakeStringRequestHandler : IRequestHandler<FakeStringRequest, string>
{
    public FakeStringRequest? HandledRequest { get; private set; }
    public CancellationToken ReceivedToken { get; private set; }

    public Task<string> Handle(FakeStringRequest request, CancellationToken cancellationToken = default)
    {
        HandledRequest = request;
        ReceivedToken = cancellationToken;
        return Task.FromResult("request-result");
    }
}

public sealed class MultiHandler : IRequestHandler<MultiRequest>, IRequestHandler<MultiRequestWithResponse, bool>
{
    public Task Handle(MultiRequest request, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<bool> Handle(MultiRequestWithResponse request, CancellationToken cancellationToken = default)
        => Task.FromResult(true);
}

public sealed class AlternativeGuidRequestHandler : IRequestHandler<AlternativeGuidRequest, Guid>
{
    public Task<Guid> Handle(AlternativeGuidRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(request.Response);
}

public sealed class DualGuidRequestHandler : IRequestHandler<DualResponseRequest, Guid>
{
    public Task<Guid> Handle(DualResponseRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(request.Response);
}

public sealed class DualStringRequestHandler : IRequestHandler<DualResponseRequest, string>
{
    public Task<string> Handle(DualResponseRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult("dual-response");
}
