# Jellyfin Family Profiles Authentication PoC

This is an isolated Jellyfin Server plugin prototype for Jellyfin `10.11.5`.
It is not production-ready and must only be installed on a disposable test
server. It does not create Jellyfin users or modify user policies
automatically.

## Behavior

- An administrator configures master accounts and maps each one to one to five
  existing, non-administrator Jellyfin users.
- The plugin hashes each master password with PBKDF2-HMAC-SHA256 and a random
  per-account salt. Plaintext master passwords are not written to plugin
  configuration.
- `POST /FamilyProfiles/Authenticate` accepts a master username and password
  and returns that account's configured Jellyfin usernames plus a random
  family-session token. The plugin stores only a hash of the token.
- The frontend stores the token per server in persistent browser storage. It is
  a bearer capability for profiles in that family, not the master password.
- `POST /FamilyProfiles/Profiles` validates the token and returns the current
  family's profiles. `POST /FamilyProfiles/Logout` revokes the token.
- The normal `POST /Users/AuthenticateByName` endpoint can authenticate a
  selected profile using the family-session token, provided that profile's
  `AuthenticationProviderId` is set to this plugin provider.
- The plugin validates the selected Jellyfin user against the configured
  family mapping. Jellyfin's normal session creation and user policy checks
  remain in the login path.
- Profile switching preserves the family-session token. Full logout attempts
  to revoke it and always clears it from the device. Updating the plugin family
  configuration revokes all family sessions. Tokens do not expire otherwise.

## Build

Install the .NET 9 SDK, then run:

```sh
dotnet build prototypes/jellyfin-family-profiles/Jellyfin.FamilyProfiles.csproj -c Release
```

The project references Jellyfin `10.11.5` packages. The build output contains
the plugin DLL and `meta.json`. Copy both into a dedicated folder such as
`/config/data/plugins/FamilyProfilesPoC/` inside the LinuxServer Jellyfin
container, then restart only the isolated `10.11.5` test server. Confirm the
resolved `/config` mount before copying anything; do not use a production
container or configuration directory.

## Configure test families

In the Jellyfin administrator dashboard, open the plugin configuration page.
Submit JSON shaped like this, replacing the names and password with test-only
values:

```json
[
  {
    "masterUsername": "family-a",
    "masterPassword": "a-long-test-password",
    "jellyfinUsernames": ["test-alice", "test-bob"]
  },
  {
    "masterUsername": "family-b",
    "masterPassword": "another-long-test-password",
    "jellyfinUsernames": ["test-charlie"]
  }
]
```

For each dedicated test profile user, use Jellyfin's administrator-only
`POST /Users/{userId}/Policy` endpoint to set `AuthenticationProviderId` to:

```text
Jellyfin.FamilyProfiles.FamilyProfilesAuthenticationProvider
```

Read and preserve the existing user policy before changing that field, and
restore the original provider IDs after the test. Do not apply this to users
on a shared or production server: a profile assigned to this provider no
longer authenticates with its previous password provider.

## Smoke test

1. `POST /FamilyProfiles/Authenticate` with `family-a` returns only its
  configured profiles and a `SessionToken`.
2. Authenticate as `test-alice` through `/Users/AuthenticateByName` using the
  session token, then confirm `/Users/Me` identifies `test-alice`.
3. Use `POST /FamilyProfiles/Profiles` with the token and confirm it returns
  only `family-a` profiles.
4. Try `family-a`'s token with `test-charlie`; authentication must fail.
5. Authenticate with `family-b`'s master password, then confirm its token can
  authenticate `test-charlie`.
6. Revoke the `family-a` token through `/FamilyProfiles/Logout`; profile
  authentication and profile listing with that token must then fail.
7. Confirm a full Web logout revokes the token, while profile switching keeps
  it available on that device.

The family-session endpoints are intentionally unauthenticated at the
Jellyfin session layer and rely on a high-entropy bearer token. Anyone who
obtains that token can authenticate as any profile in its family until it is
revoked. The frontend stores it persistently in browser storage, like the
existing Jellyfin login token. Do not expose this PoC to an untrusted network.
It has no production-grade rate limiting, account recovery, audit trail,
device-session management UI, or high-availability storage. Use HTTPS for any
non-loopback test traffic.