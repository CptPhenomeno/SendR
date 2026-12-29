using SendR.Core.Abstractions;

namespace SendR.Test.DependencyInjectionTests.Fixtures;

public sealed record FakeCommand : ICommand;

public sealed record FakeCommandWithResponse(Guid Response) : ICommand<Guid>;

public sealed record FakeQuery : IQuery<string>;

public sealed record MultiCommand : ICommand;

public sealed record MultiQuery : IQuery<bool>;
