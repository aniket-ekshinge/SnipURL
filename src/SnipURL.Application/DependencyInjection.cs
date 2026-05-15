using Microsoft.Extensions.DependencyInjection;
using SnipURL.Application.Links;

namespace SnipURL.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ILinkService, LinkService>();
        return services;
    }
}
