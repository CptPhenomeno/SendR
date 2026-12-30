using SendR.Core.Abstractions;

namespace SendR.Test.Common.Fixtures;

public sealed class FakeCommandHandler : ICommandHandler<FakeCommand>
{
    public FakeCommand? HandledCommand { get; private set; }
    public CancellationToken ReceivedToken { get; private set; }

    public Task Handle(FakeCommand command, CancellationToken cancellationToken = default)
    {
        HandledCommand = command;
        ReceivedToken = cancellationToken;
        return Task.CompletedTask;
    }
}

public sealed class FakeCommandWithResponseHandler : ICommandHandler<FakeCommandWithResponse, Guid>
{
    public FakeCommandWithResponse? HandledCommand { get; private set; }
    public CancellationToken ReceivedToken { get; private set; }

    public Task<Guid> Handle(FakeCommandWithResponse command, CancellationToken cancellationToken = default)
    {
        HandledCommand = command;
        ReceivedToken = cancellationToken;
        return Task.FromResult(command.Response);
    }
}

public sealed class FakeQueryHandler : IQueryHandler<FakeQuery, string>
{
    public FakeQuery? HandledQuery { get; private set; }
    public CancellationToken ReceivedToken { get; private set; }

    public Task<string> Handle(FakeQuery query, CancellationToken cancellationToken = default)
    {
        HandledQuery = query;
        ReceivedToken = cancellationToken;
        return Task.FromResult("query-result");
    }
}

public sealed class MultiHandler : ICommandHandler<MultiCommand>, IQueryHandler<MultiQuery, bool>
{
    public Task Handle(MultiCommand command, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<bool> Handle(MultiQuery query, CancellationToken cancellationToken = default)
        => Task.FromResult(true);
}
