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
  and returns only that account's configured Jellyfin usernames.
- The normal `POST /Users/AuthenticateByName` endpoint can then authenticate
  the selected profile with the same master password, provided that profile's
  `AuthenticationProviderId` is set to this plugin provider.
- The plugin validates the selected Jellyfin user against the configured
  family mapping. Jellyfin's normal session creation and user policy checks
  remain in the login path.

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

1. `POST /FamilyProfiles/Authenticate` with `family-a` returns only
   `test-alice` and `test-bob`.
2. Authenticate as `test-alice` through `/Users/AuthenticateByName` using
   `family-a`'s master password.
3. Confirm `/Users/Me` identifies `test-alice`.
4. Try `family-a`'s password with `test-charlie`; authentication must fail.
5. Authenticate with `family-b`'s password and `test-charlie`; it must succeed.
6. Log out and confirm normal Jellyfin session behavior.

The profile-list endpoint is intentionally unauthenticated at the Jellyfin
session layer and relies on master-password verification. Do not expose this
PoC to an untrusted network. It has no production-grade rate limiting,
account recovery, audit trail, migration strategy, or high-availability
storage. Use HTTPS for any non-loopback test traffic.