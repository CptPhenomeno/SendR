using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Scrutor;
using SendR.Core.Abstractions;

namespace SendR.Core;

public static class Extensions
{
    public static IServiceCollection AddSendR(this IServiceCollection services, Assembly[] assemblies)
    {
        services.Scan(scan =>
            scan.FromAssemblies(assemblies)
                .AddClasses(c => c.AssignableTo(typeof(IRequestHandler<,>)))
                .UsingRegistrationStrategy(RegistrationStrategy.Skip)
                .AsImplementedInterfaces()
                .WithScopedLifetime()
                .AddClasses(c => c.AssignableTo(typeof(IRequestHandler<>)))
                .UsingRegistrationStrategy(RegistrationStrategy.Skip)
                .AsImplementedInterfaces()
                .WithScopedLifetime()
        );

        services.AddSingleton<Dispatcher>();
        services.AddScoped<Sender>();

        return services;
    }
}
