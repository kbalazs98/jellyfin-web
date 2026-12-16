# Jellyfin Family Profiles Authentication PoC

This is an isolated Jellyfin Server plugin prototype for Jellyfin `10.11.5`.
It is not production-ready and must only be installed on a disposable test
server. The deployment procedure below documents the intended rollout after
the prototype has passed security and compatibility review; it is not approval
to install the current PoC on a production server. The plugin does not create
Jellyfin users or modify user policies automatically.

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
- Jellyfin user deletion removes the user's family mapping. Deleting the final
  profile removes that family and its family sessions; deleting another profile
  leaves the family's other sessions unchanged. Existing missing usernames are
  reconciled when a family signs in or requests its profile list.
- The PoC maps usernames, not stable user IDs. Do not rename configured users
  or recreate deleted usernames before reconciliation; either action can cause
  incorrect mappings. Jellyfin's deletion and playback-data behavior must be
  validated on an isolated test server.

## Build

Build the modified web client from the repository root in the Dev Container:

```sh
npm run build:production
```

The plugin targets Jellyfin `10.11.5`. `Dockerfile.familyprofiles` extends
the matching LinuxServer image and replaces its bundled web client with the
repository's `dist/`. The matching web directory in that image is
`/usr/share/jellyfin/web`.

The Dev Container does not include the .NET SDK. Publish the plugin on the
Docker host using a temporary .NET 9 SDK container. Run from the shared repo
checkout so the output is written into `publish/` on the host:

```sh
cd /home/koko/projects/jellyfin-web
docker run --rm \
  -v "$PWD:/src" \
  -w /src \
  mcr.microsoft.com/dotnet/sdk:9.0 \
  dotnet publish prototypes/jellyfin-family-profiles/Jellyfin.FamilyProfiles.csproj \
    -c Release \
    -o prototypes/jellyfin-family-profiles/publish
```

Then build the local Jellyfin image on the Docker host:

```sh
cd /home/koko/projects/jellyfin-web
docker build -f Dockerfile.familyprofiles -t jellyfin-familyprofiles:10.11.5 .
```

The repository includes `docker-compose.familyprofiles.yml`, a Compose
override for the existing stack. It changes only the Jellyfin image, gives it
a fresh `/config`, and mounts the published plugin. All other Jellyfin mounts
and services remain exactly as defined by the old Compose file:

```yaml
services:
  jellyfin:
    image: jellyfin-familyprofiles:10.11.5
    volumes:
      - /mnt/storage/jellyfin-family/config:/config
      - /home/koko/projects/jellyfin-web/prototypes/jellyfin-family-profiles/publish:/config/data/plugins/FamilyProfilesPoC:ro
```

Keep the original file as `~/docker/docker-compose-old.yml`. The override
preserves its existing environment, hardware devices, ports, media and other
service mounts. The separate `/mnt/storage/jellyfin-family/config` gives
Jellyfin a fresh configuration while leaving `/mnt/storage/jellyfin/config`
untouched. The media folders are reused. The override does not contain or
copy the Cloudflared tunnel token.

Validate the merged Compose configuration, then start the full existing stack
with the Jellyfin override. Run these commands on the Docker host:

```sh
cd ~/docker
docker compose \
  -f docker-compose-old.yml \
  -f /home/koko/projects/jellyfin-web/docker-compose.familyprofiles.yml \
  config --quiet
docker compose \
  -f docker-compose-old.yml \
  -f /home/koko/projects/jellyfin-web/docker-compose.familyprofiles.yml \
  up -d
docker compose ps
```

Rebuild the image after changing the web client. Republish the plugin after
changing its source. The old file is still the fallback; do not run a separate
copy of both stacks at once because the service names and ports are shared.
For rollback, run `docker compose -f docker-compose-old.yml up -d`; Compose
will restore the old image and `/config` mount. Do not add `-v`.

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

For each Jellyfin user that will be used as a family profile, use Jellyfin's administrator-only
`POST /Users/{userId}/Policy` endpoint to set `AuthenticationProviderId` to:

```text
Jellyfin.FamilyProfiles.FamilyProfilesAuthenticationProvider
```

Read and preserve the existing user policy before changing that field. A
profile assigned to this provider no longer authenticates with its previous
password provider; the family master account is used to resume profile access.
Do not apply this to users on a shared or production server while this remains
a PoC.

## Deploy once ready

The intended deployment keeps the original Compose file and its
`/mnt/storage/jellyfin/...` configuration as a rollback. The Family Profiles
instance uses a separate, initially empty config directory and the same media
folders. This means its users, libraries, settings, and watch history start
fresh; the media files themselves are not copied or changed.

1. Keep the existing Compose file as `docker-compose-old.yml`. The new
  `docker-compose.familyprofiles.yml` override changes only Jellyfin. Do not
  start a second independent stack; it would use the same host ports and
  container names.
2. In the Dev Container, run `npm run build:production`. On the Docker host,
  run the .NET SDK container publish command and image build command from
  [Build](#build). The plugin output directory mounted by Compose is
  `prototypes/jellyfin-family-profiles/publish`.
3. On the Docker host, ensure the new config directories exist and are
  writable by UID/GID `1000`:

  ```sh
  mkdir -p /mnt/storage/jellyfin-family/{config,cache,data,metadata}
  ```

4. Build the image on the Docker host using the shared repository checkout:

  ```sh
  cd /home/koko/projects/jellyfin-web
  docker build -f Dockerfile.familyprofiles -t jellyfin-familyprofiles:10.11.5 .
  ```

5. Validate the merged configuration, then start the full stack with the
  override. Compose will recreate Jellyfin using the Family config and leave
  the other existing services as configured:

  ```sh
  cd ~/docker
  docker compose -f docker-compose-old.yml -f /home/koko/projects/jellyfin-web/docker-compose.familyprofiles.yml config --quiet
  docker compose -f docker-compose-old.yml -f /home/koko/projects/jellyfin-web/docker-compose.familyprofiles.yml up -d
  docker compose ps
  ```

6. Open Jellyfin at `http://<server-lan-ip>:8096`, complete its first-run
  setup, create non-administrator Jellyfin users for the profiles, install
  the family provider on those users, and configure master accounts in the
  plugin settings. Do not reuse the original server's config directory.

To roll back, stop the new stack and start the saved original file:

```sh
cd ~/docker
docker compose -f docker-compose-old.yml up -d
```

The old bind-mounted config remains at `/mnt/storage/jellyfin/config` and is
not used by the new service. The new server does not require the separate
Nginx test container because the custom image serves the modified web client
itself.

When the web client changes, rebuild the image from the Docker host after
rebuilding `dist/` in the Dev Container. When the plugin changes, publish it
again before restarting Jellyfin. A normal server reboot only needs Docker's
restart policy or `docker compose up -d`; it does not rebuild the software.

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
8. On a disposable test server, delete one of two family profiles through the
  administrator Users page. Confirm it disappears from the family profile list
  and that another device's family session can still select the remaining
  profile. Also verify the deleted user's playback data is removed.
9. Delete the final profile and confirm the family can no longer sign in and
  its previously issued family tokens are rejected. Verify other families are
  unaffected. Repeat deletion through Jellyfin's admin API.

Run the focused configuration tests with .NET 9:

```sh
dotnet test prototypes/jellyfin-family-profiles.tests/Jellyfin.FamilyProfiles.Tests.csproj
```

## Isolated deletion test server

The existing `jellyfin-auth-test.yml` does not mount this plugin. To test
deletion without changing that server or the production stack, create a new
test container with its own empty configuration and a separate plugin
publish directory. Run these commands on the Docker host. First confirm that
the name and volume do not already belong to another test:

```sh
docker ps -a --filter name='^/jellyfin-family-delete-test$'
docker volume ls --filter name='^jellyfin-family-delete-test-config$'
```

If either exists, choose different names below. Ensure host port `8098` is
available. Publish to a new directory without changing the existing plugin
publish directory:

```sh
cd /home/koko/projects/jellyfin-web
mkdir -p "$HOME/family-profiles-delete-test/publish"
docker run --rm \
  -v "$PWD:/src:ro" \
  -v "$HOME/family-profiles-delete-test/publish:/out" \
  -w /src \
  mcr.microsoft.com/dotnet/sdk:9.0 \
  dotnet publish prototypes/jellyfin-family-profiles/Jellyfin.FamilyProfiles.csproj \
    -c Release -o /out \
    -p:BaseIntermediateOutputPath=/tmp/family-obj/ \
    -p:BaseOutputPath=/tmp/family-bin/ \
    '-p:DefaultItemExcludes=**/obj/**'
```

Start the separate test server, binding the port only to the host's loopback:

```sh
docker run -d --name jellyfin-family-delete-test \
  -p 127.0.0.1:8098:8096 \
  -v jellyfin-family-delete-test-config:/config \
  -v "$HOME/family-profiles-delete-test/publish:/config/data/plugins/FamilyProfilesPoC:ro" \
  lscr.io/linuxserver/jellyfin:10.11.5
```

From local PowerShell, keep this tunnel open:

```powershell
ssh -N -L 8098:127.0.0.1:8098 koko@jellyfin
```

Use the development frontend at `http://127.0.0.1:8080` and connect it to
`http://127.0.0.1:8098`. Complete first-run setup, create dedicated test users,
and configure test families as described above. Use test credentials only.
Run the deletion checks in the smoke test. Verifying playback data additionally
requires a disposable test media library; this server mounts no media by default.

Stop only this container when finished with `docker stop
jellyfin-family-delete-test`. The named configuration volume remains intact.

The family-session endpoints are intentionally unauthenticated at the
Jellyfin session layer and rely on a high-entropy bearer token. Anyone who
obtains that token can authenticate as any profile in its family until it is
revoked. The frontend stores it persistently in browser storage, like the
existing Jellyfin login token. Do not expose this PoC to an untrusted network.
It has no production-grade rate limiting, account recovery, audit trail,
device-session management UI, or high-availability storage. Use HTTPS for any
non-loopback test traffic.