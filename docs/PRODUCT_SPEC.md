# Product specification

## 1. Product overview

The project is a customized Jellyfin Web client that adds a
master-account and mini-profile experience while retaining the existing
Jellyfin Web media experience.

The intent is to make one shared Jellyfin installation usable by
multiple households or groups, where each master account manages its own
profiles. A user signs in with the master account on a device and then
chooses the profile to use on that device.

This document records the product intent discussed so far. It is not a
complete implementation specification.

## 2. Terminology

-   **Master account:** The top-level account used to authenticate a
    person or household. It has credentials, including a password.
-   **Mini profile:** A profile owned by a master account. It represents
    an individual viewer and does not require a separate password in the
    intended experience.
-   **Device session:** The authenticated state on one client device,
    including which mini profile is currently active.
-   **Jellyfin user:** A user account on the existing Jellyfin server.
    The current proposal is to associate each mini profile with a
    distinct Jellyfin user.

## 3. Account and profile requirements

### 3.1 Master accounts

-   The system must support multiple independent master accounts.
-   Each friend or household should be able to use its own master
    account and password.
-   Data and profile ownership must be isolated between master accounts.
-   A master account must have at least one mini profile.
-   The expected profile count is modest (approximately three to four
    per master account initially), but this is not a hard technical
    limit yet.

### 3.2 Mini profiles

-   A master account can own multiple mini profiles.
-   Mini profiles do not need individual passwords in the intended user
    experience.
-   After master-account authentication, the user can choose a mini
    profile.
-   Each mini profile should have its own viewing identity and
    independent playback state.
-   The current design intention is to map each mini profile to a
    separate Jellyfin user so Jellyfin can retain its native per-user
    playback data and permissions. This mapping must be validated
    against Jellyfin's supported API and authentication model before
    implementation.

### 3.3 Device-specific profile selection

-   The same master account may be used on multiple devices.
-   The active mini profile must be stored per device/session, not as a
    single global setting on the master account.
-   Changing the active profile on a TV must not change the active
    profile on a phone, browser, or another device.
-   A device should retain its selected profile across normal app
    restarts according to an agreed session policy.
-   Logout, expiration, and profile switching behavior still need
    detailed definition.

## 4. Core user journeys

### 4.1 First-time setup

1.  A user opens the customized Jellyfin Web client.
2.  The user authenticates with a master account.
3.  If no profile exists, the user is guided through creating the first
    mini profile.
4.  The user selects a mini profile.
5.  The client enters the normal Jellyfin Web experience using the
    selected profile's Jellyfin identity.

The exact onboarding, account provisioning, and administrative approval
process is not yet defined.

### 4.2 Returning user

1.  The user opens the client on a device.
2.  The client restores or requests the master-account session according
    to the agreed security policy.
3.  The user selects a mini profile, or the client restores the last
    profile selected on that device if this behavior is approved.
4.  The user sees the media experience and playback state associated
    with that profile.

### 4.3 Switching profiles

1.  The user opens the profile switcher on a device.
2.  The user selects another profile belonging to the same master
    account.
3.  The current device switches to the selected profile.
4.  Other devices remain on their own active profiles and sessions.

The client must ensure that switching profiles cannot accidentally reuse
stale data or expose one profile's private state to another.

## 5. Jellyfin integration requirements

-   The existing Jellyfin server remains the media backend.
-   Existing Jellyfin Web capabilities should be preserved wherever
    possible.
-   Each mini profile is intended to correspond to a Jellyfin user.
-   Playback progress, watched status, and other per-user state should
    remain separated through Jellyfin's user model.
-   The implementation must investigate the current Jellyfin Web
    authentication flow, API client, user permissions, and token
    handling before designing the integration.
-   The client must not bypass Jellyfin authorization or expose one
    profile's Jellyfin token to another profile.

## 6. Non-functional requirements

### Security and privacy

-   Master-account authentication must be secure.
-   Authorization must enforce master-account ownership of profiles.
-   Credentials and tokens must not be stored in plaintext or exposed to
    browser logs.
-   Device sessions must be isolated.
-   A profile switch must clear or reload user-specific client state
    where necessary.
-   Administrative and account-management endpoints must enforce
    server-side authorization.

### Reliability

-   Existing media playback and library browsing must continue to work.
-   Failure of the custom account service should have a defined and
    user-friendly behavior.
-   Session expiry and network interruptions should not cause
    cross-profile data leakage.

### Maintainability

-   Keep the customization as close to upstream Jellyfin Web as
    practical.
-   Prefer small, documented changes over invasive rewrites.
-   Keep custom account functionality clearly separated from existing
    Jellyfin functionality where feasible.

## 7. Out of scope for the initial milestone

Unless explicitly approved later, do not assume the first milestone
includes:

-   Replacing or forking the Jellyfin server.
-   Rewriting the Jellyfin Web player or media-library experience.
-   Native mobile or TV application development.
-   Complex parental controls or content-rating policies.
-   Billing, subscriptions, invitations, or public self-service
    registration.
-   Multi-server federation.
-   A production-grade administrative dashboard.

## 8. Open product questions

These require decisions before implementation:

1.  Who is allowed to create master accounts: only an administrator, or
    users themselves?
2.  Who can create, rename, delete, or reorder mini profiles?
3.  Can a master account have a maximum profile count?
4.  Should a device remember the last selected profile, and for how
    long?
5.  What should happen when a profile is deleted while a device is using
    it?
6.  Should profile avatars and display names be managed by the custom
    service, Jellyfin, or both?
7.  Are there profile restrictions such as age limits or parental
    controls?
8.  What should happen if the custom account service is temporarily
    unavailable?
9.  How should password resets and master-account recovery work?
10. Is an administrator account needed to manage all master accounts and
    linked Jellyfin users?

## 9. Initial milestone definition

The first milestone should be a technical discovery and architecture
validation phase, not immediate feature implementation.

Expected outputs:

-   A map of the existing Jellyfin Web startup and authentication flow.
-   A map of how the client stores the current user, server, and access
    token.
-   A review of relevant Jellyfin APIs for users, authentication,
    sessions, and playback state.
-   A recommended design for master accounts, profiles, and per-device
    sessions.
-   A small proof of concept only after the design is reviewed and
    approved.
