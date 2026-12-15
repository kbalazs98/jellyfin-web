# Implementation plan

## 1. Purpose

This plan turns the product goal in `PRODUCT_SPEC.md` and the proposal in
`ARCHITECTURE.md` into small, verifiable milestones. It does not approve a
specific backend design. In particular, the mechanism for issuing a
Jellyfin session to a selected profile must be proven before implementation.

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
- Do not put Jellyfin administrator credentials, profile passwords, or
  long-lived Jellyfin tokens in frontend code, browser storage, logs, or Git.
- Do not implement server-side impersonation, a token broker, or a credential
  vault until its trust boundaries and revocation behavior are reviewed.
- Do not fork Jellyfin Server unless a supported plugin or separate service
  cannot meet the requirements.
- Preserve existing Jellyfin Web login, playback, and user-state behavior.

## 4. Milestones

### Milestone 0: Confirm product and security decisions

Record answers to these questions before designing the account contract:

- Who creates master accounts and links Jellyfin users to profiles?
- Can a profile belong to more than one master account? Default: no.
- Should a device remember its last selected profile? For how long?
- Must ordinary Jellyfin clients continue to sign in directly with Jellyfin
  credentials? Default: yes.
- Is the master account a separate account from Jellyfin's administrator and
  profile users? Default: yes.

**Exit criteria:** approved answers are recorded in the product specification.

### Milestone 1: Prove profile-session feasibility

Use the isolated test server, never production:

1. Create two test families and at least two Jellyfin users per family.
2. Verify normal Jellyfin login and confirm that `Users/Me` identifies the
   authenticated profile.
3. Evaluate the supported Jellyfin API, plugin extension points, and a
   separate account service as ways to issue a session for an authorized
   profile without asking that profile for its password.
4. Test that a family cannot obtain a session for another family's profile.
5. Test how session logout, profile switching, revocation, and server restart
   behave for the chosen proof of concept.

Do not treat passwordless Jellyfin users as a secure solution by themselves:
they can bypass the master-account boundary if users can reach Jellyfin
directly.

**Exit criteria:** a documented proof shows whether the required profile
session can be issued without exposing administrator credentials, profile
passwords, or a shared administrator token to the browser. If it cannot, stop
and compare a Jellyfin plugin with a separate account service. Consider a
server fork only if neither extension approach is adequate.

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
- Keep account/profile provisioning restricted to the approved administrator
  workflow.

**Exit criteria:** automated tests prove that valid family/profile choices
succeed and cross-family choices fail; no privileged credential is exposed to
the frontend.

### Milestone 4: Add the Jellyfin Web experience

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