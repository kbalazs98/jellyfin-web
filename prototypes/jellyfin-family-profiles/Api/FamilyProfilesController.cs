using System.ComponentModel.DataAnnotations;
using Jellyfin.Data;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Common.Api;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.FamilyProfiles.Api;

[ApiController]
[Route("FamilyProfiles")]
public sealed class FamilyProfilesController : ControllerBase
{
    private readonly FamilyProfilesAuthenticationProvider _authenticationProvider;
    private readonly IUserManager _userManager;

    public FamilyProfilesController(
        FamilyProfilesAuthenticationProvider authenticationProvider,
        IUserManager userManager)
    {
        _authenticationProvider = authenticationProvider;
        _userManager = userManager;
    }

    [AllowAnonymous]
    [HttpPost("Authenticate")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<ProfilesResponse> Authenticate([FromBody] MasterAuthenticationRequest request)
    {
        _authenticationProvider.ReconcileProfiles(_userManager.Users.Select(user => user.Username));

        if (string.IsNullOrWhiteSpace(request.Username)
            || string.IsNullOrEmpty(request.Password)
            || !_authenticationProvider.TryAuthenticateMaster(request.Username, request.Password, out _))
        {
            return Unauthorized();
        }

        var sessionToken = _authenticationProvider.CreateFamilySession(request.Username);
        if (sessionToken is null
            || !_authenticationProvider.TryGetFamilySessionProfiles(sessionToken, out var profiles))
        {
            return Unauthorized();
        }

        return Ok(new ProfilesResponse { Profiles = profiles, SessionToken = sessionToken });
    }

    [AllowAnonymous]
    [HttpPost("Profiles")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<ProfilesResponse> GetProfiles([FromBody] FamilySessionRequest request)
    {
        _authenticationProvider.ReconcileProfiles(_userManager.Users.Select(user => user.Username));

        if (!_authenticationProvider.TryGetFamilySessionProfiles(request.SessionToken, out var profiles))
        {
            return Unauthorized();
        }

        return Ok(new ProfilesResponse { Profiles = profiles });
    }

    [AllowAnonymous]
    [HttpPost("Logout")]
    public IActionResult Logout([FromBody] FamilySessionRequest request)
    {
        _authenticationProvider.RevokeFamilySession(request.SessionToken);
        return NoContent();
    }

    [Authorize(Policy = Policies.RequiresElevation)]
    [HttpPost("Configure")]
    public IActionResult Configure([FromBody] ConfigureFamiliesRequest request)
    {
        if (request.Accounts.Count == 0)
        {
            return BadRequest("Configure at least one family.");
        }

        var accountNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var allProfileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var configuredAccounts = new List<MasterAccountConfiguration>();

        foreach (var account in request.Accounts)
        {
            if (string.IsNullOrWhiteSpace(account.MasterUsername)
                || account.MasterPassword.Length < 12
                || !accountNames.Add(account.MasterUsername.Trim()))
            {
                return BadRequest("Each family needs a unique username and a master password of at least 12 characters.");
            }

            var profileNames = account.JellyfinUsernames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (profileNames.Count is < 1 or > 5
                || profileNames.Any(name => !allProfileNames.Add(name)))
            {
                return BadRequest("Each family must map one to five unique Jellyfin users, with no user shared between families.");
            }

            foreach (var profileName in profileNames)
            {
                var user = _userManager.GetUserByName(profileName);
                if (user is null || user.HasPermission(PermissionKind.IsAdministrator))
                {
                    return BadRequest($"'{profileName}' must be an existing, non-administrator Jellyfin user.");
                }
            }

            configuredAccounts.Add(FamilyProfilesAuthenticationProvider.CreateAccount(
                account.MasterUsername,
                account.MasterPassword,
                profileNames));
        }

        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        plugin.Configuration.Accounts = configuredAccounts;
        _authenticationProvider.RevokeAllFamilySessions();
        plugin.SaveConfiguration();

        return NoContent();
    }
}

public sealed class MasterAuthenticationRequest
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed class ConfigureFamiliesRequest
{
    [Required]
    public List<FamilyAccountInput> Accounts { get; set; } = [];
}

public sealed class FamilySessionRequest
{
    [Required]
    public string SessionToken { get; set; } = string.Empty;
}

public sealed class FamilyAccountInput
{
    [Required]
    public string MasterUsername { get; set; } = string.Empty;

    [Required]
    public string MasterPassword { get; set; } = string.Empty;

    [Required]
    public List<string> JellyfinUsernames { get; set; } = [];
}

public sealed class ProfilesResponse
{
    public IReadOnlyList<string> Profiles { get; set; } = Array.Empty<string>();

    public string? SessionToken { get; set; }
}