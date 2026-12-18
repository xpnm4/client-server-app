using EventHub.Api.Options;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace EventHub.Api.Configuration;

public static class ApiDocumentationExtensions
{
    public static IServiceCollection AddEventHubDocumentation(this IServiceCollection services)
    {
        services.AddSwaggerGen();
        services
            .AddOptions<SwaggerGenOptions>()
            .Configure<IOptions<OpenApiOptions>>((options, openApi) =>
            {
                options.SwaggerDoc(openApi.Value.Version, new OpenApiInfo
                {
                    Title = openApi.Value.Title,
                    Version = openApi.Value.Version,
                    Description = openApi.Value.Description
                });
                options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "EventHub.Api.xml"));
                options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "EventHub.Application.xml"));
            });

        return services;
    }
}
