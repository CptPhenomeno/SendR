# SendR

A small request/handler dispatcher for .NET built on top of
`Microsoft.Extensions.DependencyInjection`.

SendR uses a single request abstraction for both requests with and without a
response:

- `IRequest` / `IRequest<TResponse>`
- `IRequestHandler<TRequest>` / `IRequestHandler<TRequest, TResponse>`

## Requirements

- .NET 11

## Getting started

### Define a request and its handler

Requests with a response implement `IRequest<TResponse>`:

```csharp
using SendR.Core.Abstractions;

public sealed record GetUser(Guid Id) : IRequest<User>;

public sealed class GetUserHandler : IRequestHandler<GetUser, User>
{
    public Task<User> Handle(GetUser request, CancellationToken cancellationToken = default)
        => Task.FromResult(new User(request.Id));
}
```

Requests without a response implement `IRequest`:

```csharp
public sealed record Ping : IRequest;

public sealed class PingHandler : IRequestHandler<Ping>
{
    public Task Handle(Ping request, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
```

### Register handlers

Call `AddSendR` with the assemblies containing your handlers. Handlers are
discovered and registered as scoped services; `Sender` is registered as scoped
as well.

```csharp
using SendR.Core;

builder.Services.AddSendR([typeof(GetUser).Assembly]);
```

### Send requests

Inject `Sender` through the constructor and call `Send`:

```csharp
using SendR.Core;

public sealed class UserService(Sender sender)
{
    public async Task<User> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await sender.Send(new Ping(), cancellationToken);

        return await sender.Send<User>(new GetUser(userId), cancellationToken);
    }
}
```

`Sender` is registered as scoped, so inject it into scoped or transient
services. Avoid injecting it directly into a singleton; resolve it from a scope
instead.

For requests with a response, specify the response type explicitly:

```csharp
User user = await sender.Send<User>(new GetUser(userId), cancellationToken);
```

If no handler is registered for a request, `Send` throws an
`NoHandlerRegisteredException` whose message includes the request type.

## Project structure

- `SendR.Core` – abstractions, `Sender`, and DI registration (`AddSendR`)
- `SendR.Test` – unit and integration tests

## Build and test

```bash
dotnet build SendR.slnx
dotnet test SendR.Test/SendR.Test.csproj
```

## License

MIT – see [LICENSE](LICENSE).
