using System.Text;
using EventHub.Application.Interfaces;
using EventHub.Domain.Entities;
using EventHub.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EventHub.Api.Configuration;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddEventHubAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Secret) && Encoding.UTF8.GetByteCount(options.Secret) >= 32,
                "Jwt:Secret must contain at least 32 UTF-8 bytes. Supply a random secret outside source control.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer), "Jwt:Issuer is required.")
            .Validate(options => options.ExpiryMinutes is > 0 and <= 60, "Jwt:ExpiryMinutes must be between 1 and 60.")
            .ValidateOnStart();

        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                var settings = jwt.Value;
                bearer.MapInboundClaims = false;
                bearer.IncludeErrorDetails = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = "sub",
                    RoleClaimType = "role"
                };
            });
        services.AddAuthorization(options =>
        {
            foreach (var authority in Enum.GetValues<Authority>())
                options.AddPolicy(authority.ToString(), policy => policy
                    .RequireAuthenticatedUser()
                    .RequireClaim("authority", authority.ToString()));

            options.AddPolicy("EventsUpdate", policy => policy.RequireAuthenticatedUser()
                .RequireClaim("authority", nameof(Authority.EventsUpdateOwn), nameof(Authority.EventsUpdateAny)));
            options.AddPolicy("EventsCover", policy => policy.RequireAuthenticatedUser()
                .RequireClaim("authority", nameof(Authority.EventsCoverOwn), nameof(Authority.EventsCoverAny)));
            options.AddPolicy("RegistrationsRead", policy => policy.RequireAuthenticatedUser()
                .RequireClaim("authority", nameof(Authority.RegistrationsReadOwn),
                    nameof(Authority.RegistrationsReadEvent), nameof(Authority.RegistrationsReadAny)));
        });
        return services;
    }
}
