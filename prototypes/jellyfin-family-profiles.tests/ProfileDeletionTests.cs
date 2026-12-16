using Jellyfin.FamilyProfiles;
using Xunit;

namespace Jellyfin.FamilyProfiles.Tests;

public sealed class ProfileDeletionTests
{
    [Fact]
    public void DeletingProfilePreservesFamilyAndSessions()
    {
        var config = CreateConfiguration();

        var changed = config.RemoveProfiles(name => string.Equals(name, "ALICE", StringComparison.OrdinalIgnoreCase));

        Assert.True(changed);
        Assert.Equal(new[] { "bob" }, config.Accounts[0].JellyfinUsernames);
        Assert.Equal(2, config.Accounts.Count);
        Assert.Equal(3, config.FamilySessions.Count);
    }

    [Fact]
    public void DeletingLastProfileRemovesOnlyItsFamilyAndSessions()
    {
        var config = CreateConfiguration();

        var changed = config.RemoveProfiles(name => string.Equals(name, "CHARLIE", StringComparison.OrdinalIgnoreCase));

        Assert.True(changed);
        Assert.Single(config.Accounts);
        Assert.Equal("family-a", config.Accounts[0].Username);
        Assert.Equal(2, config.FamilySessions.Count);
        Assert.All(config.FamilySessions, session => Assert.Equal("family-a", session.MasterUsername));
    }

    [Fact]
    public void ReconciliationRemovesMissingProfilesAndEmptyFamilies()
    {
        var config = CreateConfiguration();
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "BOB" };

        var changed = config.RemoveProfiles(name => !existing.Contains(name));

        Assert.True(changed);
        Assert.Single(config.Accounts);
        Assert.Equal(new[] { "bob" }, config.Accounts[0].JellyfinUsernames);
        Assert.Equal(2, config.FamilySessions.Count);
    }

    [Fact]
    public void UnknownProfileDoesNotChangeConfiguration()
    {
        var config = CreateConfiguration();

        Assert.False(config.RemoveProfiles(name => name == "unknown"));
        Assert.Equal(2, config.Accounts.Count);
        Assert.Equal(3, config.FamilySessions.Count);
    }

    private static PluginConfiguration CreateConfiguration()
    {
        return new PluginConfiguration
        {
            Accounts =
            [
                new MasterAccountConfiguration { Username = "family-a", JellyfinUsernames = [ "alice", "bob" ] },
                new MasterAccountConfiguration { Username = "family-b", JellyfinUsernames = [ "charlie" ] }
            ],
            FamilySessions =
            [
                new FamilySessionConfiguration { MasterUsername = "family-a", TokenHash = "first" },
                new FamilySessionConfiguration { MasterUsername = "family-a", TokenHash = "second" },
                new FamilySessionConfiguration { MasterUsername = "FAMILY-B", TokenHash = "third" }
            ]
        };
    }
}