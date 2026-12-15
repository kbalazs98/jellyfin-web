# Implementation plan

## 1. Purpose

This plan turns the product goal in `PRODUCT_SPEC.md` and the proposal in
`ARCHITECTURE.md` into small, verifiable milestones. The plugin-based
test-only profile authentication and persistent family-session behavior are
approved; production account-service and deployment decisions remain open.

## 2. Target experience

- A person signs in to a master account with its password.
- The master account represents one family and only its linked profiles are
  shown.
- A person selects a profile without entering a second password.
- Each profile maps to a distinct Jellyfin user. Jellyfin remains responsible
  for that user's playback progress, watched status, permissions, and media
  access.
- Profile selection is local to the device. Playback state belongs to the
  Jellyfin profile and is shared when that profile is used on another device.
- One family's master account cannot select or access another family's
  profiles. This must be enforced server-side, not only by hiding UI options.
- Existing Jellyfin clients and normal Jellyfin authentication should keep
  working unless a separately approved decision changes that behavior.

## 3. Guardrails

- Use only an isolated test Jellyfin instance during discovery and development.
- Do not put Jellyfin administrator credentials or master passwords in
  frontend code, browser storage, logs, or Git. The approved test-only design
  stores a family-scoped bearer token in persistent browser storage and only
  its hash in plugin configuration.
- Do not implement server-side impersonation, a token broker, or a credential
  vault until its trust boundaries and revocation behavior are reviewed.
- Do not fork Jellyfin Server unless a supported plugin or separate service
  cannot meet the requirements.
- Preserve existing Jellyfin Web login, playback, and user-state behavior.

## 4. Milestones

### Milestone 0: Confirm product and security decisions

The following product behavior is agreed:

- Only a Jellyfin administrator creates master accounts from the admin
  dashboard.
- Creating a master account creates an initial profile with the same
  display name.
- The master account can create additional profiles using a display
  name only, up to five profiles total, including the initial profile.
- Each profile belongs to one master account and maps to its own
  Jellyfin user.
- The master account is separate from the Jellyfin administrator and
  profile users.

Resolve the remaining questions below before designing the account contract:

- Who can rename, delete, or reorder profiles?
- How are master-account passwords initially set, reset, and recovered?
- How is each profile provisioned as, and linked to, its Jellyfin user?
- Should a device remember its last selected profile? For how long?
- Must ordinary Jellyfin clients continue to sign in directly with Jellyfin
  credentials? Default: yes.

**Exit criteria:** approved answers are recorded in the product specification.

### Milestone 1: Prove profile-session feasibility

Use the isolated test server, never production:

1. Target Jellyfin Server `10.11.5`, matching the isolated test instance.
2. Prototype a plugin authentication provider implementing
  `IAuthenticationProvider` and `IRequiresResolvedUser` for test profile
  users. The provider must validate the master credential and confirm that
  the resolved Jellyfin user belongs to that master account.
3. Add narrowly scoped plugin endpoints that authenticate a master account,
  return only its profiles, and issue a random family-session token whose
  hash is stored by the plugin.
4. On profile selection, use Jellyfin's normal `Users/AuthenticateByName`
  flow with the selected profile username and family-session token. Confirm
  the provider accepts the token only for profiles mapped to its family and
  Jellyfin returns a token scoped to that profile.
5. Verify `Users/Me`, family isolation, existing user policy checks, logout,
  revocation, and profile switching. Keep the master password in memory only
  for the sign-in flow and send it only over HTTPS.

Do not treat passwordless Jellyfin users as a secure solution by themselves:
they can bypass the master-account boundary if users can reach Jellyfin
directly.

Do not use `ISessionManager.AuthenticateDirect` for this proof. In 10.11.5 it
creates a session without the normal user-authentication checks; a plugin that
uses it would have to correctly reimplement those checks.

**Exit criteria:** a documented proof shows whether the plugin provider can
authenticate a selected profile through the normal Jellyfin session flow,
without exposing administrator credentials or profile passwords to the
browser, and can reject cross-family selection. If this plugin route fails,
compare a separate account service next. Consider a server fork only if
neither extension approach is adequate.

### Milestone 2: Approve the backend boundary and API contract

Compare only approaches supported by Milestone 1:

- A Jellyfin plugin, if its supported extension APIs can securely enforce
  family ownership and create the needed profile session.
- A separate account service, if it can do so without unsafe credential or
  administrator-token handling.
- A Jellyfin Server fork only as a last resort.

Document the selected approach, master-account authentication, profile
ownership, session/token lifecycle, provisioning, revocation, and failure
behavior before writing production authentication code.

**Exit criteria:** an architecture decision is approved and the API contract
is documented in `ARCHITECTURE.md`.

### Milestone 3: Implement the smallest backend slice

Implement only the approved contract:

- Authenticate a master account and return only its profiles.
- Enforce profile ownership on every profile-selection request.
- Establish a Jellyfin session for the selected profile through the proven
  mechanism.
- Support logout, session expiry, revocation, and profile removal.
- Keep master-account creation restricted to the administrator; allow a master
  to create profiles only within its own family and up to the five-profile
  limit.

**Exit criteria:** automated tests prove that valid family/profile choices
succeed and cross-family choices fail; no privileged credential is exposed to
the frontend.

### Milestone 4: Add the Jellyfin Web experience

The test-only profile switch signs out the active Jellyfin profile using the
existing logout flow, clears cached queries and views, and returns to that
family's profile list on the same server using the persistent family token.
It does not ask for the master password again. Full logout revokes the family
token and clears it from the device; a subsequent family sign-in requires the
master credentials.

- Add master sign-in and family-scoped profile selection.
- Switch the active Jellyfin identity using the approved backend flow.
- Clear or reload user-specific caches and settings on every profile switch.
- Keep TV remote focus, keyboard navigation, and existing server login paths
  functional.

**Exit criteria:** focused tests cover sign-in, profile switch, logout,
cross-family denial, and preservation of existing Jellyfin behavior.

### Milestone 5: Validate playback and client compatibility

- Play the same test media as two profiles and verify that each profile's
  progress and watched state remain independent.
- Verify that switching profiles does not show stale user data or playback
  state.
- Test the browser client and the installed webOS client against the isolated
  server. Confirm whether webOS loads the server-hosted modified web client.
- Confirm ordinary Jellyfin clients still work as required by Milestone 0.

**Exit criteria:** the documented acceptance checks pass on the target browser
and, if supported by its loading model, the LG webOS client.

### Milestone 6: Prepare deployment and rollback

- Deploy first to a separate test URL and test server.
- Back up server configuration and document rollback before production
  changes.
- Deploy the frontend and backend component(s) using the approved topology.
- Keep secrets outside the frontend build and source control.

**Exit criteria:** a tested rollback path exists and production changes have
been explicitly approved.

## 5. Immediate next action

Complete Milestone 0 decisions, then perform Milestone 1 on the isolated
Jellyfin server. Do not start account-service, plugin, or Jellyfin Server
implementation until the profile-session feasibility check has a result.