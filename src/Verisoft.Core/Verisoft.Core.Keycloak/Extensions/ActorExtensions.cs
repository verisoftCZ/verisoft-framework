using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Verisoft.Core.Authentication;

namespace Verisoft.Core.Keycloak.Extensions;

public static class ActorExtensions
{
    public static IServiceCollection AddKeycloakActors(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentActor, CurrentActor>();
        services.AddAuthorization(options =>
        {
            options.AddPolicy("UserOnly", policy => policy.RequireAuthenticatedUser().RequireAssertion(context =>
                CurrentActor.IsHuman(context.User, configuration.GetSection("Keycloak:ServiceAccountClientIds").Get<string[]>() ?? [])));
            options.AddPolicy("ServiceAccountOnly", policy => policy.RequireAuthenticatedUser().RequireAssertion(context =>
                CurrentActor.IsService(context.User, configuration.GetSection("Keycloak:ServiceAccountClientIds").Get<string[]>() ?? [])));
        });
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.Events ??= new JwtBearerEvents();
            var previous = options.Events.OnTokenValidated;
            options.Events.OnTokenValidated = async context =>
            {
                if (previous != null)
                {
                    await previous(context);
                }

                if (context.Result?.Failure == null && context.Principal != null)
                {
                    var allowed = configuration.GetSection("Keycloak:ServiceAccountClientIds").Get<string[]>() ?? [];
                    if (!CurrentActor.IsHuman(context.Principal, allowed) && !CurrentActor.IsService(context.Principal, allowed))
                    {
                        context.Fail("The service actor claims are invalid or the client is not allowed.");
                        return;
                    }

                    KeycloakClaims.Map(context.Principal, allowed);
                }
            };
        });
        return services;
    }
}
