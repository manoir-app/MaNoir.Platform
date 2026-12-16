using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace MaNoir.Core.AdminUi.Hosting;

/// <summary>
/// Lets a domain module validate, locally, the user JWT issued by the Core (bearer header or cookie).
/// No call to the Core is made: the module shares the signing key through configuration.
/// </summary>
public static class DomainAuthenticationModule
{
    /// <summary>Adds JWT bearer authentication and authorization with the same rules as the Core API.</summary>
    public static WebApplicationBuilder AddMaNoirDomainAuthentication(
        this WebApplicationBuilder builder,
        Action<DomainAuthenticationOptions> configure = null)
    {
        DomainAuthenticationOptions options = Resolve(builder.Configuration, builder.Environment, configure);

        builder.Services.AddSingleton(options);
        builder.Services.AddAuthorization();
        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwtOptions =>
            {
                jwtOptions.MapInboundClaims = false;
                jwtOptions.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = options.Issuer,
                    ValidAudience = options.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };

                jwtOptions.Events = new JwtBearerEvents()
                {
                    OnMessageReceived = context =>
                    {
                        if (string.IsNullOrWhiteSpace(context.Token)
                            && context.Request.Cookies.TryGetValue(options.CookieName, out string cookieToken)
                            && !string.IsNullOrWhiteSpace(cookieToken))
                        {
                            context.Token = cookieToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        return builder;
    }

    /// <summary>Enables authentication and authorization in the pipeline. Call it before mapping the controllers.</summary>
    public static WebApplication UseMaNoirDomainAuthentication(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    /// <summary>Gets the Core user id of the authenticated caller, or null when anonymous.</summary>
    public static string GetUserId(this ClaimsPrincipal user)
    {
        return user?.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? user?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    internal static DomainAuthenticationOptions Resolve(
        IConfiguration configuration,
        IHostEnvironment environment,
        Action<DomainAuthenticationOptions> configure = null)
    {
        DomainAuthenticationOptions options = new DomainAuthenticationOptions();
        configuration.GetSection(DomainAuthenticationOptions.ConfigurationSectionName).Bind(options);
        configure?.Invoke(options);

        if (string.IsNullOrWhiteSpace(options.SigningKey))
            options.SigningKey = Environment.GetEnvironmentVariable(DomainAuthenticationOptions.SigningKeyEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(options.SigningKey) && environment.IsDevelopment())
            options.SigningKey = DomainAuthenticationOptions.DevelopmentSigningKey;

        if (string.IsNullOrWhiteSpace(options.SigningKey) || options.SigningKey.Length < 32)
            throw new InvalidOperationException("Domain JWT authentication requires the same signing key as the Core (at least 32 characters) via configuration or the HOMEAUTOMATION_AUTH_JWT_SIGNING_KEY environment variable.");

        if (string.IsNullOrWhiteSpace(options.CookieName))
            options.CookieName = "manoir_users_access_token";

        return options;
    }
}
