# Architecture proposal

## 1. Status

**Status: architecture proposal with an approved test-only family-session
decision.** The broader account-service architecture remains proposed.

This document captures the current architectural direction. The test-only
family-session path below is implemented against the inspected Jellyfin Web
and Server `10.11.5` plugin APIs; production account-service architecture
remains unapproved.

### Approved test-only family session

- Master authentication issues a cryptographically random family-session
    bearer token. The plugin persists only its SHA-256 hash, scoped to the
    owning master account.
- Jellyfin Web stores the token in persistent browser storage, separately
    from the active Jellyfin profile token. It is scoped by server and is
    retained across app restarts.
- The token is accepted only for Jellyfin users mapped to its family, via
    the normal `Users/AuthenticateByName` provider flow. It is not a master
    password or administrator credential.
- Profile switching retains the family token. Full logout attempts server
    revocation and clears local storage. Updating family configuration
    revokes all family tokens. There is no separate token expiry.
- Deleting a Jellyfin user removes its profile mapping through the server's
    user-deleted event. The last profile removal also removes its family
    and family sessions; other profile removals retain those sessions.
    Family authentication and profile listing also reconcile missing users
    that were deleted before the event handler was installed.
- The current PoC matches profile usernames, not stable user IDs. Renaming a
    mapped Jellyfin user can therefore be interpreted as a deletion during
    reconciliation; recreating a missing username before reconciliation can
    also preserve an obsolete mapping. Stable IDs remain future work.
- This is a test-only trust decision: anyone who steals the browser token
    can switch among all profiles in that family until revocation. The
    production threat model, session cleanup, auditing, and recovery remain
    open.

## 2. High-level concept

Keep the official Jellyfin server as the media backend and customize the
Jellyfin Web client. Add a separate account service to manage master
accounts, mini profiles, and device-specific profile selection.

Conceptual components:

1.  **Customized Jellyfin Web frontend** --- a fork of
    `jellyfin/jellyfin-web`, responsible for the user interface and
    normal media-client functionality.
2.  **Custom account API** --- responsible for master-account
    authentication, profile ownership, profile listing, and
    device-session/profile association.
3.  **PostgreSQL** --- proposed persistent storage for master accounts,
    profile metadata, and device/session records.
4.  **Existing Jellyfin server** --- continues to manage media
    libraries, playback, user-specific playback state, and Jellyfin
    authorization.

This is a conceptual separation, not a finalized deployment design.

## 3. Conceptual data model

The following entities are proposed. They are not final database tables.

### MasterAccount

Possible fields: - `id` - `email` or username - password hash (never
plaintext) - account status - created and updated timestamps

### MiniProfile

Possible fields: - `id` - `master_account_id` - display name - avatar
reference - associated Jellyfin user identifier - status - created and
updated timestamps

### DeviceSession

Possible fields: - `id` - `master_account_id` - device identifier or
device registration reference - active mini-profile identifier -
session/token metadata - created, last-used, and expiry timestamps

Do not store raw passwords. The approved test-only family-session token is
a separate bearer capability, not a Jellyfin access token; the browser
stores it persistently and the plugin stores only its hash. Do not extend
this design to production without reviewing encryption, token rotation,
device revocation, session cleanup, and audit requirements.

## 4. Authentication and request flow (to be validated)

Intended user experience:

1.  The client authenticates the user against the custom account API
    using the master account.
2.  The account API verifies the master account and returns the profiles
    that belong to it.
3.  The user selects a mini profile on that device.
4.  The system resolves the selected mini profile to its associated
    Jellyfin user.
5.  The client obtains or uses an appropriately scoped Jellyfin
    authentication session for that Jellyfin user.
6.  The client uses Jellyfin APIs and existing Jellyfin Web
    functionality under that user identity.

**Critical design issue:** the exact mechanism for obtaining, storing,
refreshing, and revoking Jellyfin credentials/tokens is not decided. Do
not implement a token broker, credential vault, shared administrator
token, or server-side impersonation flow without validating Jellyfin's
supported APIs and reviewing the security implications.

## 5. Device isolation

The active mini profile must be device-specific.

The selected profile must not be stored as a single mutable field on the
master account if doing so would cause one device to change another
device's active profile.

Possible approaches include: - Store the active profile in a
device-scoped account-service session. - Store a device-local selection
and validate it against the authenticated master account on the server.

The final approach should consider device identity, session revocation,
shared TVs, browser storage, and concurrent sessions.

## 6. Jellyfin user mapping

The current product direction is one mini profile per Jellyfin user.

Potential benefits: - Native separation of playback progress and watched
state. - Existing Jellyfin user permissions can be applied per
profile. - Less need to recreate playback-history functionality in a
custom database.

Before adopting this model, verify: - How Jellyfin users are created and
managed. - Which authentication endpoints are supported. - How user IDs
and access tokens are returned and used. - Whether the intended account
service can safely provision or associate Jellyfin users. - How
permissions and library access are configured. - How token revocation
and account deletion should work.

Do not assume that the frontend can safely authenticate as another
Jellyfin user merely by changing a client-side user ID.

## 7. Repository and service boundaries

Proposed repository responsibilities:

### This repository: `jellyfin-web`

-   Maintain the customized Jellyfin Web frontend.
-   Add the master-account sign-in and profile-selection experience.
-   Integrate with the account API through a documented contract.
-   Continue using the existing Jellyfin APIs for media functionality.

### Future account-service repository

A separate service may be created after the design is validated. It
would own: - Master-account lifecycle. - Mini-profile ownership and
metadata. - Device-scoped profile selection/session records. - Any
carefully designed integration with Jellyfin user provisioning.

The technology choice for this service is open. NestJS was discussed as
one possible option, not a final decision.

### Database

PostgreSQL was discussed as a likely option, but the schema and hosting
approach are not approved or implemented.

## 8. Development and deployment safety

-   Develop in the user's separate project workspace and Dev Container.
-   Do not overwrite the production Jellyfin Web files during
    development.
-   Do not change the running Jellyfin container, media mounts, or
    production routing as part of frontend-only tasks.
-   Use a separate development build and test endpoint/port.
-   Keep secrets out of Git and out of frontend source code.
-   Do not expose the account API publicly until authentication,
    authorization, TLS, rate limiting, logging, and operational
    requirements are reviewed.
-   Use Git branches and small commits for isolated changes.

## 9. Technical discovery checklist

Before implementation, inspect and document:

1.  Repository framework, build tooling, package scripts, and supported
    Node version.
2.  Application entry points and routing/navigation structure.
3.  Existing login and server-selection flows.
4.  Jellyfin API client and authentication request implementation.
5.  Where user identity and access tokens are stored.
6.  How user-specific state is loaded, cached, and cleared.
7.  Existing profile/user switching support, if any.
8.  Playback progress and watched-state API usage.
9.  Relevant automated tests and local development commands.
10. Current Jellyfin server API capabilities and security constraints.

The `.nvmrc` in the checked-out repository specifies Node.js `24`. The
current `.devcontainer/devcontainer.json` selects
`mcr.microsoft.com/devcontainers/javascript-node:24-bookworm`. Treat
these as repository-provided environment configuration and verify the
actual container setup before relying on it.

## 10. Key architecture decisions still open

-   Custom account API framework and deployment location.
-   Master-account authentication method and password recovery.
-   Whether account registration is admin-only or self-service.
-   Jellyfin user provisioning and linking strategy.
-   Jellyfin token acquisition, storage, refresh, and revocation.
-   Device identity and session lifecycle.
-   Database schema, migrations, backup, and recovery.
-   Authorization boundaries between account API and Jellyfin.
-   How profile switching resets frontend caches and user-specific
    state.
-   Production hosting and public exposure model.

## 11. Recommended next step

Perform a read-only technical audit of the existing Jellyfin Web
repository. Produce a concise report describing the current
authentication and user-state implementation, with exact file paths and
relevant functions.

Do not modify code during this audit. Use the findings to revise this
proposal and agree on the authentication/token architecture before
implementation begins.
