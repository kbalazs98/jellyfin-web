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
-   Only a Jellyfin administrator can create a master account from the
    administrator dashboard.
-   Data and profile ownership must be isolated between master accounts.
-   A master account must have at least one mini profile.
-   A master account can have at most five mini profiles, including its
    initial profile.

### 3.2 Mini profiles

-   A master account can own multiple mini profiles.
-   Mini profiles do not need individual passwords in the intended user
    experience.
-   Creating a master account automatically creates its first mini
    profile with the same display name.
-   After signing in, a master account can create additional profiles
    in its own family by providing a display name only, up to five
    profiles total.
-   A master account cannot view, select, or create profiles belonging
    to another master account.
-   After master-account authentication, the user can choose a mini
    profile.
-   Each mini profile should have its own viewing identity and
    independent playback state.
-   An administrator can delete a profile through Jellyfin user management.
    Deleting the final profile also deletes its master account and revokes
    that family's sessions. Other family sessions remain active when a
    non-final profile is deleted.
-   Deleting a profile deletes its Jellyfin user and associated playback
    history. The data deletion behavior must be verified on the test server.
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
    restarts using a device-local family session.
-   Switching profiles within a family must not require the master
    password again.
-   A full logout revokes and removes the device's family session. The
    next family sign-in requires that family's master password.
-   Family sessions do not expire unless revoked by full logout or a
    family configuration update.

## 4. Core user journeys

### 4.1 First-time setup

1.  A Jellyfin administrator creates a master account from the
    administrator dashboard.
2.  The system creates the first mini profile with the same display
    name as the master account.
3.  A family member signs in with the master-account credentials.
4.  The family member selects the initial profile or creates another
    profile using only a display name, up to five profiles total.
5.  The client enters the normal Jellyfin Web experience using the
    selected profile's Jellyfin identity.

How profiles are provisioned and linked to Jellyfin users, and how the
master-account password is initially set and recovered, remain to be
designed.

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
-   Master passwords and administrator credentials must never be stored
    in browser storage or logs. The approved test-only design stores a
    high-entropy, opaque family-session bearer token in persistent browser
    storage; the plugin stores only a token hash.
-   A stolen family-session token grants access to every profile in that
    family until revocation. Shared devices must use full logout.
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

1.  Who can rename or reorder mini profiles?
2.  Should a device remember the last selected profile, and for how
    long?
3.  What should happen when a profile is deleted while a device is using
    it?
4.  Should profile avatars and display names be managed by the custom
    service, Jellyfin, or both?
5.  Are there profile restrictions such as age limits or parental
    controls?
6.  What should happen if the custom account service is temporarily
    unavailable?
7.  How should master-account password setup, reset, and recovery work?
8.  Should ordinary Jellyfin clients continue to sign in directly with
    Jellyfin credentials?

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
@@-   A small proof of concept only after the design is reviewed and
    approved.
