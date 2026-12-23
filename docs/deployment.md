# Releases and deployment

BitFinance has four independently released apps: **backend**, **mcp-server**, **frontend** and **cli**. Each app has its own version and its own release tags (`backend/v1.12.4`, `mcp-server/v0.5.1`, `frontend/v2.1.3`, `cli/v0.1.0`). The first three deploy to the same production server; the CLI is published as binaries on its GitHub release.

## Overview

```mermaid
flowchart LR
    PR[Pull request] -->|Main Validation| Main[main]
    Main -->|Run Release workflow| Prepare[prepare: resolve version]
    Prepare --> Validate[validate: build and test]
    Validate --> Tag[release: commit bump + tag]
    Tag --> Publish[publish: build from tag + deploy]
    Publish --> Server[(Production server)]
```

1. Pull requests are validated by **Main Validation**. They never change app versions.
2. When an app is ready to ship, someone runs the **Release** workflow for that app on `main`.
3. Release bumps the version, validates the app, commits the bump, tags it, creates a GitHub release titled `BitFinance <App> vX.Y.Z` and calls the app's publish workflow.
4. The publish workflow builds from the tag and deploys it to production, or attaches the binaries to the release for the CLI.

## Workflows

| Workflow | File | Trigger | Purpose |
|---|---|---|---|
| Main Validation | `main-validation.yml` | Pull requests and pushes to `main` | Validates the apps whose files changed |
| Validate | `validate.yml` | Called by Main Validation and Release | Build, test and lint steps for one app |
| Observability | `observability.yml` | Pull requests and pushes to `main` that change the backend or MCP server | Dashboard and alert checks and the end-to-end telemetry smoke test. See [observability.md](observability.md) |
| Release | `release.yml` | Manual (`workflow_dispatch`) | The only way to release a new version |
| Backend Publish | `backend-docker-publish.yml` | Called by Release, or manual to republish | Docker image, database migrations and API deploy |
| MCP Server Publish | `mcp-docker-publish.yml` | Called by Release, or manual to republish | Docker image and MCP server deploy |
| Frontend Publish | `frontend-deploy.yml` | Called by Release, or manual to republish | Static build and atomic deploy |
| CLI Publish | `cli-publish.yml` | Called by Release, or manual to republish | Linux x64 and ARM64 binaries on the GitHub release |

## Releasing an app

Run **Actions → Release → Run workflow** on `main`:

- **app**: `backend`, `frontend`, `mcp-server` or `cli`
- **version**: `patch`, `minor`, `major`, or an exact version such as `1.13.0` or `2.0.0-beta.1`

The workflow then runs these jobs:

1. **prepare** resolves the next version with `scripts/bump-version.mjs` and fails if the tag `<app>/vX.Y.Z` already exists.
2. **validate** runs the same checks as pull requests for that app.
3. **release** commits `chore(release): prepare <app> vX.Y.Z` to `main` as `github-actions[bot]`, creates the tag, and pushes both with `git push --atomic`. If `main` received a new commit during the run, the push is rejected and nothing changes, so run the release again.
4. **publish** calls the app's publish workflow with the new version.

Nothing is committed or tagged until validation passes. A failed `prepare` or `validate` leaves the repository untouched.

Only one release runs at a time, across all apps, because every release commits to `main`.

An exact version equal to the current one, for example releasing `0.5.1` when the project already declares `0.5.1`, creates the tag without a bump commit.

### Where versions live

| App | File |
|---|---|
| backend | `<Version>` in `apps/backend/src/BitFinance.API/BitFinance.API.csproj` |
| mcp-server | `<Version>` in `apps/mcp-server/src/BitFinance.MCP.csproj` |
| frontend | `version` in `apps/frontend/package.json` |
| cli | `<Version>` in `apps/cli/src/BitFinance.Cli.csproj` |

`AssemblyVersion` and `FileVersion` are derived from `<Version>` by the .NET SDK. Do not add them back to the csproj files.

Do not change versions in pull requests. To check or bump a version locally:

```bash
node scripts/bump-version.mjs backend         # prints the current version
node scripts/bump-version.mjs backend patch   # writes and prints the next version
```

## What each publish workflow deploys

All publish workflows build from the release tag (`<app>/v<version>`) and first check that the project file declares that same version. Except for the CLI, they run in the `production` GitHub environment and reach the server through Tailscale and SSH.

### Backend

1. Builds `gustmrg/bitfinance-backend` for `linux/amd64` and `linux/arm64` and pushes it to Docker Hub as `<version>` and `latest`.
2. Uploads `apps/backend/docker-compose.yml`, `docker-compose.prod.yml` and `observability/alloy/config.alloy` from the release tag to `DEPLOY_PATH`, checks them with `docker compose config` against the server's `.env`, and only then puts them in place of the current files, which are kept as `*.prev`. The deploy stops before touching anything if the check fails or reports a variable that is not set.
3. On the server, in `DEPLOY_PATH`, it uses those compose files to:
   - pull the `bitfinance-api` image with `IMAGE_TAG=<version>`;
   - apply database migrations with `docker compose run --rm --no-deps bitfinance-api --migrate`;
   - recreate the `bitfinance-api` container from the new image and wait for its health check (`/health/ready`: PostgreSQL and, when enabled, Redis);
   - record the version as `IMAGE_TAG` in the server's `.env`;
   - when the `observability` compose profile is enabled, update and start the `bitfinance-alloy` collector. A collector failure is reported as a warning and does not fail the deploy. See [observability.md](observability.md).

The deploy prints the service status. Container logs are intentionally omitted from GitHub Actions output because this repository is public; inspect logs directly on the server or in Grafana Cloud. The output of the last database migration is in `DEPLOY_PATH/migration.log`.

### MCP server

1. Builds `gustmrg/bitfinance-mcp-server` for `linux/amd64` and `linux/arm64` and pushes it to Docker Hub as `<version>` and `latest`.
2. Uploads `apps/mcp-server/docker-compose.yml` from the release tag to `DEPLOY_PATH/mcp-server`, checks it with `docker compose config` against that directory's `.env`, and only then puts it in place of the current file, which is kept as `docker-compose.yml.prev`. The deploy stops before touching anything if the check fails or reports a variable that is not set.
3. On the server, in `DEPLOY_PATH/mcp-server`, with `MCP_IMAGE_TAG=<version>`:
   - pulls the new `bitfinance-mcp-server` image;
   - recreates the `bitfinance-mcp-server` container from it and waits for its health check (`/health/ready`, which requires the API to be ready);
   - records the version as `MCP_IMAGE_TAG` in that directory's `.env`.

### Backend and MCP server compose projects

The backend and the MCP server are separate compose projects, so each one deploys, and rolls back, without the other:

| App | Compose files | Directory on the server | Project |
|---|---|---|---|
| backend | `apps/backend/docker-compose.yml`, `docker-compose.prod.yml` | `DEPLOY_PATH` | `bitfinance` |
| mcp-server | `apps/mcp-server/docker-compose.yml` | `DEPLOY_PATH/mcp-server` | `bitfinance-mcp` |

Each deploy only replaces its own compose files, taken from its own release tag, and each directory has its own `.env`. A change to a compose file reaches production with the next release of that app.

The MCP server reaches the API at `http://bitfinance-api:8080` over the backend's Docker network, `bitfinance_bitfinance-network`, which it joins as an external network. The backend stack must therefore be running, and the network keeps that fixed name. The backend deploy only recreates `bitfinance-api`; changes to the database or cache services apply when those containers are next recreated.

### Frontend

1. In an isolated `build` job (without production secrets), builds the app with `.env.production.example`, writes `dist/version.json` (version, commit, tag, build time), and uploads the archive as a workflow artifact kept for 90 days.
2. In the `deploy` job (`production` environment), downloads the artifact, copies it to the server over Tailscale/SSH, and extracts it to `/var/www/bitfinance/releases/<version>`.
3. Switches the `/var/www/bitfinance/current` symlink to that release atomically (`mv -T`). The web server serves `current`.

Release directories are immutable. Deploying a version that already exists on the server reuses its files and only switches `current`.

### CLI

1. Builds self-contained `linux-x64` and `linux-arm64` executables on native runners and checks that each one runs and reports the released version.
2. Attaches the archives and `checksums.txt` to the `cli/v<version>` GitHub release. It uses no production secrets and does not touch the server.

## Rolling back or republishing

To put an earlier release back in production, run that app's publish workflow manually (**Backend Publish**, **MCP Server Publish** or **Frontend Publish**) with the version to deploy. It builds from the existing `<app>/vX.Y.Z` tag. The version on `main` does not change.

Things to know:

- **Backend migrations are not reverted.** A rollback runs the older image's migrations, which only applies missing ones. If the newer release changed the schema in a way the older code cannot handle, revert the schema with a new migration instead of rolling back.
- **`latest` moves with every publish, including a republish.** The deploys never use it: they set the image tag explicitly and, once the new container runs, record it as `IMAGE_TAG` / `MCP_IMAGE_TAG` in the server's `.env`. A `docker compose` command run by hand on the server therefore keeps the deployed versions.
- **Pushing a tag by hand deploys nothing.** Publishing only happens through Release or a manual run of a publish workflow.

## Configuration

GitHub secrets used by the publish workflows:

| Secret | Scope | Used by | Purpose |
|---|---|---|---|
| `DOCKERHUB_USERNAME`, `DOCKERHUB_TOKEN` | Repository | Backend, MCP server | Push images to Docker Hub |
| `TS_OAUTH_CLIENT_ID`, `TS_OAUTH_SECRET` | `production` environment | All | Join the Tailscale network as `tag:ci` |
| `TAILSCALE_HOST` | `production` environment | All | Required. Server address on Tailscale |
| `SSH_USERNAME`, `SSH_KEY` | `production` environment | All | SSH login |
| `SSH_KNOWN_HOSTS` | `production` environment | All | Recommended. Pinned `ssh-keyscan` host key entry (falls back to `ssh-keyscan` over Tailscale with a warning if unset) |
| `SSH_PORT` | `production` environment | All | Optional, defaults to `22` |
| `DEPLOY_PATH` | `production` environment | Backend, MCP server | Required. Directory with the backend's compose files and `.env` on the server; the MCP server uses its `mcp-server` subdirectory |

Keep the deploy secrets only in the `production` environment, and limit that environment to the `main` branch. A repository secret with the same name also works, but every workflow can read it, which defeats the isolation.

Server-side requirements:

- `DEPLOY_PATH` contains `.env`, created from `apps/backend/.env.prod.example`, and `DEPLOY_PATH/mcp-server` contains `.env`, created from `apps/mcp-server/.env.prod.example`. The deploys write the compose files; the `.env` files are the only files kept by hand. Add any variable a release needs to its app's `.env` before releasing it, or the deploy stops at the compose check.
- To send telemetry to Grafana Cloud, the server's `.env` files set the variables listed in [observability.md](observability.md). Without them, observability stays off.
- The server's `.env` sets the S3 storage variables (`S3_BUCKET_NAME`, `S3_REGION`, `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`). See "File storage" in `apps/backend/README.md`.
- The external Postgres volume (`POSTGRES_DATA_VOLUME`, default `bitfinance_postgres-data`) exists. See `apps/backend/README.md`.
- The SSH user can run `docker compose` and can write to `/var/www/bitfinance` without `sudo`.

`main` is not branch-protected. If it becomes protected, allow `github-actions[bot]` to bypass the rules, or the release job cannot push the bump commit and the tag.
