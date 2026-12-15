using MediaBrowser.Model.Plugins;

namespace Jellyfin.FamilyProfiles;

public sealed class PluginConfiguration : BasePluginConfiguration
{
    public List<MasterAccountConfiguration> Accounts { get; set; } = [];

    public List<FamilySessionConfiguration> FamilySessions { get; set; } = [];
}

public sealed class MasterAccountConfiguration
{
    public string Username { get; set; } = string.Empty;

    public string PasswordSalt { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public List<string> JellyfinUsernames { get; set; } = [];
}

public sealed class FamilySessionConfiguration
{
    public string MasterUsername { get; set; } = string.Empty;

    public string TokenHash { get; set; } = string.Empty;
}