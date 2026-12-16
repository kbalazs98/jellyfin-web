using Jellyfin.FamilyProfiles;
using Jellyfin.Data.Events.Users;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Authentication;
using MediaBrowser.Controller.Events;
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
        serviceCollection.AddSingleton<IEventConsumer<UserDeletedEventArgs>, FamilyProfileUserDeletedConsumer>();
    }
}

public sealed class FamilyProfileUserDeletedConsumer : IEventConsumer<UserDeletedEventArgs>
{
    private readonly FamilyProfilesAuthenticationProvider _authenticationProvider;

    public FamilyProfileUserDeletedConsumer(FamilyProfilesAuthenticationProvider authenticationProvider)
    {
        _authenticationProvider = authenticationProvider;
    }

    public Task OnEvent(UserDeletedEventArgs eventArgs)
    {
        _authenticationProvider.RemoveProfile(eventArgs.Argument.Username);
        return Task.CompletedTask;
    }
}