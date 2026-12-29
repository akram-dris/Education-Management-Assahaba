using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using MediatR;
using QuranSchool.Application.Abstractions.Behaviors;
using QuranSchool.Application.Features.Auth;

namespace QuranSchool.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            config.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddScoped<SessionIssuer>();
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
