using System.Security.Cryptography;
using System.Text;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Authentication;
using MediaBrowser.Model.Users;

namespace Jellyfin.FamilyProfiles;

public sealed class FamilyProfilesAuthenticationProvider : IAuthenticationProvider, IRequiresResolvedUser
{
    public const int PasswordHashIterations = 600_000;

    private static readonly byte[] DummySalt = RandomNumberGenerator.GetBytes(16);
    private static readonly byte[] DummyHash = new byte[32];
    private readonly object _familySessionLock = new();

    public string Name => "Family Profiles PoC";

    public bool IsEnabled => true;

    public static MasterAccountConfiguration CreateAccount(
        string username,
        string password,
        List<string> jellyfinUsernames)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            PasswordHashIterations,
            HashAlgorithmName.SHA256,
            32);

        return new MasterAccountConfiguration
        {
            Username = username.Trim(),
            PasswordSalt = Convert.ToBase64String(salt),
            PasswordHash = Convert.ToBase64String(hash),
            JellyfinUsernames = jellyfinUsernames
        };
    }

    public bool TryAuthenticateMaster(string username, string password, out IReadOnlyList<string> profiles)
    {
        MasterAccountConfiguration? account;
        lock (_familySessionLock)
        {
            account = Plugin.Instance?.Configuration.Accounts.FirstOrDefault(item =>
                string.Equals(item.Username, username, StringComparison.OrdinalIgnoreCase));
        }

        profiles = Array.Empty<string>();

        byte[] salt;
        byte[] expectedHash;
        if (account is null)
        {
            salt = DummySalt;
            expectedHash = DummyHash;
        }
        else
        {
            try
            {
                salt = Convert.FromBase64String(account.PasswordSalt);
                expectedHash = Convert.FromBase64String(account.PasswordHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            PasswordHashIterations,
            HashAlgorithmName.SHA256,
            32);
        var passwordMatches = CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);

        if (account is null || !passwordMatches)
        {
            return false;
        }

        lock (_familySessionLock)
        {
            if (Plugin.Instance?.Configuration.Accounts.Contains(account) != true)
            {
                return false;
            }

            profiles = account.JellyfinUsernames.ToArray();
            return true;
        }
    }

    public string? CreateFamilySession(string username)
    {
        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            return null;
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var tokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(token));

        lock (_familySessionLock)
        {
            var account = plugin.Configuration.Accounts.FirstOrDefault(item =>
                string.Equals(item.Username, username, StringComparison.OrdinalIgnoreCase));
            if (account is null)
            {
                return null;
            }

            plugin.Configuration.FamilySessions.Add(new FamilySessionConfiguration
            {
                MasterUsername = account.Username,
                TokenHash = Convert.ToBase64String(tokenHash)
            });
            plugin.SaveConfiguration();
        }

        return token;
    }

    public bool TryGetFamilySessionProfiles(string token, out IReadOnlyList<string> profiles)
    {
        lock (_familySessionLock)
        {
            profiles = Array.Empty<string>();
            if (!TryGetFamilySessionAccount(token, out var account) || account is null)
            {
                return false;
            }

            profiles = account.JellyfinUsernames.ToArray();
            return true;
        }
    }

    public void RevokeFamilySession(string token)
    {
        var plugin = Plugin.Instance;
        if (plugin is null || string.IsNullOrEmpty(token))
        {
            return;
        }

        var tokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        lock (_familySessionLock)
        {
            var removed = plugin.Configuration.FamilySessions.RemoveAll(session =>
                TokenHashMatches(session.TokenHash, tokenHash));
            if (removed > 0)
            {
                plugin.SaveConfiguration();
            }
        }
    }

    public void RevokeAllFamilySessions()
    {
        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            return;
        }

        lock (_familySessionLock)
        {
            plugin.Configuration.FamilySessions.Clear();
            plugin.SaveConfiguration();
        }
    }

    public void RemoveProfile(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return;
        }

        RemoveProfiles(name => string.Equals(name, username, StringComparison.OrdinalIgnoreCase));
    }

    public void ReconcileProfiles(IEnumerable<string> existingUsernames)
    {
        var existing = new HashSet<string>(existingUsernames, StringComparer.OrdinalIgnoreCase);
        RemoveProfiles(name => !existing.Contains(name));
    }

    private void RemoveProfiles(Predicate<string> shouldRemove)
    {
        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            return;
        }

        lock (_familySessionLock)
        {
            if (plugin.Configuration.RemoveProfiles(shouldRemove))
            {
                plugin.SaveConfiguration();
            }
        }
    }

    public bool IsConfiguredProfile(string username)
    {
        return Plugin.Instance?.Configuration.Accounts.Any(account =>
            account.JellyfinUsernames.Contains(username, StringComparer.OrdinalIgnoreCase)) ?? false;
    }

    public Task<ProviderAuthenticationResult> Authenticate(string username, string password)
    {
        throw new AuthenticationException("A resolved Jellyfin profile is required.");
    }

    public Task<ProviderAuthenticationResult> Authenticate(string username, string password, User? resolvedUser)
    {
        if (resolvedUser is null
            || !string.Equals(username, resolvedUser.Username, StringComparison.OrdinalIgnoreCase)
            || !TryAuthenticateProfile(resolvedUser.Username, password))
        {
            throw new AuthenticationException("Invalid username or password.");
        }

        return Task.FromResult(new ProviderAuthenticationResult { Username = resolvedUser.Username });
    }

    public bool HasPassword(User user) => IsConfiguredProfile(user.Username);

    public Task ChangePassword(User user, string newPassword)
    {
        throw new NotSupportedException("Profile passwords are managed by the master account in this PoC.");
    }

    private bool TryAuthenticateProfile(string profileUsername, string password)
    {
        var account = Plugin.Instance?.Configuration.Accounts.FirstOrDefault(item =>
            item.JellyfinUsernames.Contains(profileUsername, StringComparer.OrdinalIgnoreCase));

        if (account is null)
        {
            return false;
        }

        return IsValidFamilySession(account.Username, password)
            || TryAuthenticateMaster(account.Username, password, out _);
    }

    private bool IsValidFamilySession(string masterUsername, string token)
    {
        return TryGetFamilySessionAccount(token, out var account)
            && account is not null
            && string.Equals(account.Username, masterUsername, StringComparison.OrdinalIgnoreCase);
    }

    private bool TryGetFamilySessionAccount(string token, out MasterAccountConfiguration? account)
    {
        account = null;
        var plugin = Plugin.Instance;
        if (plugin is null || string.IsNullOrEmpty(token))
        {
            return false;
        }

        var tokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        lock (_familySessionLock)
        {
            foreach (var session in plugin.Configuration.FamilySessions)
            {
                if (!TokenHashMatches(session.TokenHash, tokenHash))
                {
                    continue;
                }

                account = plugin.Configuration.Accounts.FirstOrDefault(item =>
                    string.Equals(item.Username, session.MasterUsername, StringComparison.OrdinalIgnoreCase));
                return account is not null;
            }
        }

        return false;
    }

    private static bool TokenHashMatches(string configuredHash, byte[] tokenHash)
    {
        try
        {
            var expectedHash = Convert.FromBase64String(configuredHash);
            return expectedHash.Length == tokenHash.Length
                && CryptographicOperations.FixedTimeEquals(expectedHash, tokenHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}