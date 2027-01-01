# SendR

A request/handler dispatcher for .NET built on
`Microsoft.Extensions.DependencyInjection`.

SendR maps each request type to its handler and invokes it for you. Requests
and handlers are ordinary classes; there are no controllers or mediator
interfaces to inherit beyond the `IRequest` and `IRequestHandler` markers.

- `IRequest` / `IRequestHandler<TRequest>` for requests without a response
- `IRequest<TResponse>` / `IRequestHandler<TRequest, TResponse>` for requests
  that return a value

## Requirements

- .NET 11

## Defining requests and handlers

A request carries the input; its handler performs the work. Requests with a
response implement `IRequest<TResponse>`:

```csharp
using SendR.Core.Abstractions;

public sealed record User(Guid Id);

public sealed record GetUser(Guid Id) : IRequest<User>;

public sealed class GetUserHandler : IRequestHandler<GetUser, User>
{
    public Task<User> Handle(GetUser request, CancellationToken cancellationToken = default)
        => Task.FromResult(new User(request.Id));
}
```

Requests without a response implement `IRequest` and their handlers return a
plain `Task`:

```csharp
public sealed record Ping : IRequest;

public sealed class PingHandler : IRequestHandler<Ping>
{
    public Task Handle(Ping request, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
```

The `CancellationToken` passed to `Sender.Send` is forwarded to `Handle`, so
handlers should pass it to any async work they start.

## Registering handlers

`AddSendR` scans the assemblies you provide, registers every concrete class
implementing `IRequestHandler<TRequest>` or
`IRequestHandler<TRequest, TResponse>` against its implemented interfaces, and
registers `Sender` as scoped. Pass every assembly that contains handlers:

```csharp
using SendR.Core;

builder.Services.AddSendR([typeof(GetUser).Assembly]);
```

A handler is resolved only when a request is sent. If the assembly containing
its handler was not passed to `AddSendR`, `Send` throws
`NoHandlerRegisteredException` at that point.

## Sending requests

Resolve `Sender` from dependency injection and call the overload matching the
request:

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

For requests with a response, the compiler normally infers `TResponse` from
the request type, so this is enough:

```csharp
User user = await sender.Send(new GetUser(userId), cancellationToken);
```

You can still pass the response type explicitly when inference is ambiguous —
for example when a request implements more than one `IRequest<TResponse>`:

```csharp
User user = await sender.Send<User>(new GetUser(userId), cancellationToken);
```

At runtime, `Send` uses `request.GetType()` to pick the exact request type,
then resolves the matching `IRequestHandler<TRequest, TResponse>`. This is what
lets one `Sender` route different request records to different handlers.

## Lifetimes and scopes

Handlers and `Sender` are registered as scoped services. `Sender` keeps the
service provider of the scope it was created in and uses it to resolve
handlers, so resolve `Sender` from the same scope that should own the handler
instance:

- inject `Sender` into scoped or transient services;
- do not store `Sender` in a singleton or resolve it from the root provider;
- in background work, create a scope and resolve `Sender` from it:

```csharp
public sealed class UserSync(IServiceScopeFactory scopeFactory)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<Sender>();
        await sender.Send(new Ping(), cancellationToken);
    }
}
```

## Errors

- A missing handler throws `NoHandlerRegisteredException` (defined in
  `SendR.Core.Exceptions`, derived from `InvalidOperationException`); its
  message contains the request type.
- Passing `null` to `Send` throws `ArgumentNullException`.

## Project structure

- `SendR.Core` — request/handler abstractions, `Sender`, exceptions, and DI
  registration (`AddSendR`)
- `SendR.Test` — unit and integration tests

## Build and test

```bash
dotnet build SendR.slnx
dotnet test SendR.Test/SendR.Test.csproj
```

## License

MIT — see [LICENSE](LICENSE).
