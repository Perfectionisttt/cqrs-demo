using System.Reflection;
using CqrsDemo.Application.Common.Behaviors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CqrsDemo.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Wires up MediatR and FluentValidation for this project.
    /// RegisterServicesFromAssembly scans for every IRequestHandler in the assembly,
    /// so a new handler is picked up automatically - there is nothing to add here.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(assembly);

            // Order matters: logging wraps validation wraps the handler.
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
