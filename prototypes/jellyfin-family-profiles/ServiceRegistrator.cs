using Jellyfin.FamilyProfiles;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Authentication;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.FamilyProfiles;

public sealed class ServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<FamilyProfilesAuthenticationProvider>();
        serviceCollection.AddSingleton<IAuthenticationProvider>(services =>
            services.GetRequiredService<FamilyProfilesAuthenticationProvider>());
    }
}