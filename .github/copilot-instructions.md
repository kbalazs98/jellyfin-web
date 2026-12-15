# Copilot instructions

## Project context

This repository is a personal fork of the official Jellyfin Web project.
The goal is to evolve the existing Jellyfin web client into a customized
client with a master-account and profile-selection experience.

This is an incremental customization of Jellyfin Web, not a rewrite of
the media client and not a fork of the Jellyfin server.

Read these project documents before making substantial changes:

-   `docs/PRODUCT_SPEC.md` --- product goals and functional
    requirements.
-   `docs/ARCHITECTURE.md` --- proposed architecture, boundaries, and
    unresolved decisions.

## Critical working rules

1.  **Inspect before changing.** Before proposing or editing code,
    inspect the relevant existing implementation, package scripts,
    types, API calls, authentication flow, and tests. Do not assume the
    repository's framework, directory structure, or implementation
    details.
2.  **Preserve Jellyfin functionality.** Avoid regressions in playback,
    libraries, search, subtitles, user settings, device behavior, and
    other existing Jellyfin Web features.
3.  **Make small, reviewable changes.** Prefer focused changes that can
    be tested independently. Explain the files to be changed and the
    reason before broad or cross-cutting changes.
4.  **Do not invent backend contracts.** The account service, database
    schema, endpoints, token exchange, and session model are proposals
    until explicitly designed and approved. Do not implement them based
    only on assumptions.
5.  **Keep production safe.** Development and testing must not overwrite
    or disrupt the user's running Jellyfin installation, production
    frontend, media, or existing Docker services.
6.  **Protect credentials.** Never commit passwords, API keys, access
    tokens, private keys, `.env` files containing secrets, or real user
    data. Do not print secrets in logs. Prefer documented
    secret-management patterns.
7.  **Use existing project conventions.** Follow the repository's
    formatting, linting, naming, state-management, API, and test
    conventions after inspecting them. Avoid adding dependencies unless
    justified.
8.  **Verify changes.** Run the narrowest relevant tests and checks
    available. Report exactly what was and was not run; do not claim
    tests passed if they were not run.
9.  **Ask when a decision changes architecture or security.** In
    particular, ask before changing authentication, authorization,
    account ownership, token storage, database design, network exposure,
    deployment, or production configuration.
10. **Document decisions.** When an approved decision changes product
    behavior or architecture, update the relevant document in `docs/` in
    the same change.

## Development workflow

For each task:

1.  Restate the intended outcome briefly.
2.  Inspect the current code and identify the existing implementation
    points.
3.  Describe the proposed minimal change and any risks.
4.  Implement only the agreed scope.
5.  Run relevant checks and summarize results.
6.  List remaining questions or follow-up work.

Do not perform a large refactor as a side effect of a small feature
request.

## Product invariants

-   A master account can own multiple mini profiles.
-   A master account is the credential-bearing account; mini profiles do
    not independently require passwords in the intended user experience.
-   Different master accounts must remain isolated from one another.
-   The active mini profile is selected per device/session. Switching
    profiles on one device must not silently switch another device.
-   Each mini profile must have isolated playback state and history.
-   The existing Jellyfin server remains responsible for media serving
    and playback-related functionality.
-   The intended mapping is one mini profile to one Jellyfin user,
    subject to validation of Jellyfin's current APIs and security model.

## Current status and uncertainty

The repository has been cloned from the user's GitHub fork:

-   `origin`: `https://github.com/kbalazs98/jellyfin-web.git`
-   `upstream`: `https://github.com/jellyfin/jellyfin-web.git`

The repository's `.nvmrc` specifies Node.js `24`. A
`.devcontainer/devcontainer.json` exists and uses
`mcr.microsoft.com/devcontainers/javascript-node:24-bookworm`.

The codebase has not yet been fully inspected for this customization.
Treat the architecture in `docs/ARCHITECTURE.md` as a proposal, not as
an already implemented system. Confirm current repository behavior and
Jellyfin API capabilities before relying on them.

## Response expectations

Be precise and technically explicit. Distinguish: - facts verified in
the repository, - assumptions, - recommendations, - decisions that
require the user's approval.

When there are multiple viable approaches, compare the trade-offs and
recommend one rather than silently choosing a high-impact design.
