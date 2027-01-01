using SendR.Core.Abstractions;

namespace SendR.Test.Common.Fixtures;

public sealed record FakeRequest : IRequest;

public sealed record FakeRequestWithResponse(Guid Response) : IRequest<Guid>;

public sealed record FakeStringRequest : IRequest<string>;

public sealed record MultiRequest : IRequest;

public sealed record MultiRequestWithResponse : IRequest<bool>;

public sealed record AlternativeGuidRequest(Guid Response) : IRequest<Guid>;

public sealed record DualResponseRequest(Guid Response) : IRequest<Guid>, IRequest<string>;
