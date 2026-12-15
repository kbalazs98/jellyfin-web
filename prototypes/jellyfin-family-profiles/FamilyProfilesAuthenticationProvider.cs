using System.Security.Cryptography;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Authentication;
using MediaBrowser.Model.Users;

namespace Jellyfin.FamilyProfiles;

public sealed class FamilyProfilesAuthenticationProvider : IAuthenticationProvider, IRequiresResolvedUser
{
    public const int PasswordHashIterations = 600_000;

    private static readonly byte[] DummySalt = RandomNumberGenerator.GetBytes(16);
    private static readonly byte[] DummyHash = new byte[32];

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
        var account = Plugin.Instance?.Configuration.Accounts.FirstOrDefault(item =>
            string.Equals(item.Username, username, StringComparison.OrdinalIgnoreCase));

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

        profiles = account.JellyfinUsernames;
        return true;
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

        return TryAuthenticateMaster(account.Username, password, out _);
    }
}