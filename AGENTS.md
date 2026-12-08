# terraform-backend-mongodb: agent context

Guidance for coding agents working in this repository.

## What this is

A REST API (ASP.NET Core, .NET 10) implementing the [Terraform HTTP backend protocol](https://developer.hashicorp.com/terraform/language/backend/http) with MongoDB as the storage layer.
Terraform/OpenTofu clients read, write, lock, and unlock state through `/{tenant}/state/{name}` endpoints.
Shipped as a container image (`devprofr/terraform-backend-mongodb`) and a Helm chart.

## The storage contract

**The Terraform state is stored as is, as a queryable BSON document in `tf_state`.**
That is the whole point of this project, not an implementation detail.
Other applications, `liveship` among them, read `tf_state` directly and query it by resource attribute.

Two collections hold it, and the division between them is part of the contract:

- **`tf_state` holds the latest version only**, one document per `{tenant, name}`, never a history of versions.
- **`tf_state_history` holds the computed change** between one version and the next.

The shape of both is a published contract, and it will not change.
The following are settled and are not to be reopened, proposed as options, or re-argued:

- No opaque storage: no GridFS, no compressed `BsonBinaryData`, no state kept as a raw JSON string.
- No restructuring: the `resources` array is not split across documents, and no field is renamed or nested differently.
- No new fields, no new collections, and no change to how a change is computed or stored.

`tf_state_history_queue` is the one internal collection the maintainer added beside them: it holds each replaced version until its change is computed, and it is not part of the published contract.

**The data model changes only when the maintainer specifically asks for it.**
A backlog item is not such a request: anything that would add a field, rename one, or introduce a collection needs explicit confirmation first, however well justified it looks.

The 16 MB BSON document limit is an accepted, permanent consequence of this design.
At the ceiling the work is to fail cleanly, with a `413` naming the limit, never to escape the ceiling.

Improvements belong in the .NET layer.
Whatever changes there, the bytes that land in MongoDB keep the same shape.

## Working rules

- **Every command runs in the foreground, and the agent waits for it.**
  No background command, no subagent, no fork, no parallel task, even for a long command, research or a read-only investigation.
  A server needed for a manual check is started, exercised and stopped within one foreground command, so nothing outlives the command that started it.
- **The machine is left as it was found, apart from the intended changes.**
  What a check creates, a container, a process, a worktree, a scratch file, is removed whether it passes or fails.
  The cleanup is part of the work, done without asking, and verified rather than assumed.
  The .NET SDK keeps MSBuild worker processes alive after a build, so every `dotnet` command an agent runs sets `MSBUILDDISABLENODEREUSE=1` on the command itself.
- Linters are never run by an agent, and never imitated by hand: no `markdownlint`, no `yamllint`, no rewrapping a paragraph so a tool is quieter.
  The pipeline runs them, and the owner decides about every finding.
  Test commands are not linters.
- `neatmd` is a formatter, not a linter.
  If installed, as the npm package or in `~/repos/neatmd` (`node ~/repos/neatmd/bin/cli.js`), it runs with `--check` on every changed Markdown file,
  and each change it proposes is read: a right one is kept, a wrong one is reported as a neatmd issue instead of applied.
- Preserve existing comments and formatting when editing a file.
- If installed, the IstarCI daemon runs the pipeline on every commit by itself, so an agent never starts a run.
  `istarci wait` waits for the run of `HEAD` and prints the log of each job that failed, and the `pre-push` hook gates a push on it.
  IstarCI is recommended but optional: the CI is the GitHub Actions pipeline, which IstarCI only runs locally first.
  `task ci:setup`, `task ci` and `task ci:logs` use the installed `@devpro/istarci` package, and a clone of IstarCI is for developing IstarCI only (`task ci:from-clone`).
- Test before code when applicable: a regression test is seen failing for the stated reason before the fix.
- Commit only when asked, and **never push**.
  A commit goes on the current branch, and a feature branch is created only when a commit is asked for and the checkout is on `main`.
  A commit never names the agent (Claude, for example), so it has no `Co-Authored-By` line for it.
  Its first line is short and sums up the change, then an empty line, then the details.
- Shell scripts are `snake_case` and committed with the executable bit (`git update-index --chmod=+x`).
- Headers stay: short documentation still has sections.
- Documentation is as short as possible.

## Hard rules

- **A third-party container image is never run on this workstation.**
  No `docker run` and no `docker pull` of an image not published by Docker or by GitHub, scanners, linters and helper images included.
  A tool is installed as a local binary, and a tool with no local install path is left unwired and reported, never run from an image as a workaround.
  The images the repository already names, in `.istarci.yml`, a compose file or a task, were chosen by the owner and are the only exception.
- **Only GitHub Actions published by `github` or `docker` are used in workflows.**
  The reusable workflows and actions of `devpro/github-workflow-parts` are also allowed.
- **A tool is downloaded from its official release, and its SHA256 checksum is verified.**
  This holds for a workflow, a pipeline, a script and a Dockerfile, for every tool that no package manager of the runner or the image provides.
  An action outside the catalog becomes such an explicit download.
- **The tooling is bash and Node.js only.**
  A helper or a script is never written in Python.

## Writing style

Applies to Markdown, code comments, commit messages, command output, input descriptions, error messages and prose in scripts.

- **Natural, simple English, in the style of ASD-STE100.**
  Short sentences in the active voice, with common words.
- **A comment says why, not what, and the why is timeless.**
  The code says what it does.
  A comment records only what cannot be read off it: the failure it prevents, the constraint that made the obvious shape wrong, the alternative rejected and why.
  Never "used to", never "this replaced": a comment is not a conversation log.
- **A code comment starts with a verb and lower case, without a full stop when it is a single sentence.**
  "sets X for Y", "uses X, because Y", "does X, so that Y".
  Not "Read by X as Y, the Z being W".
- **One thought per line.**
  Every sentence starts on its own line, and a long one breaks at a clause boundary (after a comma, before "and" or "so"), never mid-clause.
  Lines follow `.editorconfig`: at most 180 characters, and 240 in Markdown.
- **No em dash, no en dash, nor a spaced hyphen standing in for one.**
  A colon, a comma, or a full stop.
- **No second person.**
  "The working tree", not "your working tree"; `<token>`, not `<your-token>`.
- Conventions are the repository's: a report states what the repository does, not what the reader asked for.
- `ini` is the fence language for `.properties` blocks, and `>` marks UI navigation, for example **Settings > General**.

## Common commands

```bash
dotnet build                      # build the solution (TerraformBackend.slnx)
dotnet run --project src/WebApi   # run the API (http://localhost:5293, Scalar UI at /scalar)
dotnet test                       # run all tests (requires MongoDB, see below)
```

Tests use xunit v3 on the Microsoft Testing Platform (`UseMicrosoftTestingPlatformRunner=true`), so runner options go after `--`:

```bash
# single test method
dotnet test --project test/WebApi.IntegrationTests -- --filter-method "*StateResource_CreateFindDelete_IsSuccess*"
# only tests that don't write to the database
dotnet test --project test/WebApi.IntegrationTests -- --filter-trait "Mode=Readonly"
```

### Test prerequisites

The unit tests need nothing.
The integration tests need a MongoDB server on `localhost:27017`:

```bash
docker run --name mongodb -d -p 27017:27017 mongo:9.0
```

Nothing is seeded by hand.
The suite owns its database, `tfbackend_integrationtests`, and `TestDatabaseFixture` creates the indexes and the `admin`/`dummy` account it authenticates as,
then removes the account at the end of the run.
The `Scenarios/` tests additionally run the real `terraform` CLI (must be on PATH) against a Kestrel-hosted instance, applying the samples under `samples/`.

Full stack via containers: `docker compose up` (API on :9001), then `docker compose run --rm dbinit` to seed a user for manual use.

### Test database rules

The suite runs against a real, long-lived MongoDB rather than a throwaway one per test, so three rules hold.

- **The suite never writes to `tfbackend_dev`.**
  `IntegrationTestDatabase.Name` resolves `DatabaseSettings__DatabaseName`, defaulting to `tfbackend_integrationtests`, and `TestHostConfiguration` pushes it into the host through `UseSetting`.
  Pushing it is the load-bearing half: unset, the in-process host runs as `Development` and falls back to the maintainer's own database silently.
  `TestDatabaseGuard` then refuses any name containing `dev`, `prod`, `staging` or `preprod`.
- **Every test removes what it created, on success and on failure.**
  `DatabaseTestBase.TrackState` and `TrackCleanup` register the undo at the moment of creation, never in a `try`/`finally`, which cannot cover a fixture created before the `try` opened.
  Cleanups run in reverse order under `CancellationToken.None`, since the test's own token is cancelled exactly when a run times out and leftovers are most likely.
  This matters because `tf_state` and `tf_state_lock` are uniquely indexed on `{tenant, name}`, so a leftover breaks the next run.
  Deleting a state through the API does not remove its `tf_state_history` and `tf_state_history_queue` entries, so `TrackState` covers all four collections.
  The test hosts run without the history worker, and a test computes the history of its own state with `ProcessHistoryAsync`, so no worker writes after the cleanup.
- **The run proves it left the database as it found it.**
  `TestDatabaseFixture` counts every collection before seeding and again at the end, and fails naming the collection that grew.
  A delete filter that matches nothing reports success, so a passing suite is not evidence on its own.
  It reports rather than deletes: removing documents the run did not create would hide the leak.

## Architecture

Three projects with one-way dependencies: `WebApi` > `Infrastructure.MongoDb` > `Domain`.

- **`src/Domain`**: repository interfaces (`IStateRepository`, `IStateLockRepository`, `IUserRepository`, `ILockoutRepository`) and models.
  No logic, no infrastructure references.
- **`src/Infrastructure.MongoDb`**: repository implementations.
  Collections:
  `tf_state` (current state, stored as a raw `BsonDocument` with no C# model, since its shape is whatever Terraform wrote),
  `tf_state_lock` (one per `{tenant, name}`, the lock ID in `lock_id` rather than `_id`), `user` (BCrypt password hashes), `auth_lockout` (failed-attempt counters, TTL-expired).
  `tf_state_history` holds JSON-diff patches computed with `SystemTextJson.JsonDiffPatch` on every state update,
  after the write returns: the write queues the replaced version in `tf_state_history_queue` (in one transaction on a replica set), and `StateHistoryProcessor` computes it.
- **`src/WebApi`**: `StateController` (all protocol logic including lock checking), Basic authentication against the `user` collection,
  `TenantAuthorizationFilter` matching the route `{tenant}` against the user's tenant claim, and `ThrottledCredentialAuthenticator` enforcing the failed-attempt lockout through `auth_lockout`.
  `StateHistoryWorker` drains the history queue in the background.
  DI wiring lives in `WebApi/DependencyInjection/`.

### Protocol constraints

`StateController` implements the Terraform HTTP backend contract.
Do not change the following without checking the spec:

- Lock ID comes as query param `ID` (uppercase) on state POST/DELETE, and as JSON body (`StateLockModel`, `ID` property) on lock endpoints.
- Locked state means HTTP 423; a lock held by someone else means HTTP 409 with the existing lock as body.
- GET state returns the raw state JSON as `text/plain`.
- POST state is an upsert (create *and* update).

### Configuration

`ApplicationConfiguration` wraps `IConfiguration`, and every setting with its default is listed in [docs/setup.md](docs/setup.md#configuration).
Override via env vars with `__` separators, for example `DatabaseSettings__ConnectionString`.

## Conventions

### Build and code

- NuGet versions are managed centrally in `Directory.Packages.props`: `PackageReference` entries in csproj files have no `Version` attribute.
- Release version is `VersionPrefix` in `Directory.Build.props`.
- MongoDB field names are camelCase via a global `ConventionPack` (registered in `InfrastructureServiceCollectionExtensions`),
  except multi-word fields, which `[BsonElement]` or the raw `BsonDocument` writes in snake_case: `created_at`, `lock_id`, `password_hash`, `remote_address`, `expires_at`.
- Markdown and YAML are linted in CI (`.markdownlint-cli2.yaml`, `.yamllint.yaml`); C# style is enforced by `.editorconfig`.

### Documentation

Docs site is MkDocs Material (`docs/`, `mkdocs.yml`), deployed by the Pages workflow.
The root `README.md` stays as short as possible.
Shared content lives in `docs/` and is linked, never copied.
Contributor-facing material lives in `CONTRIBUTING.md` at the repository root.
Each sample README is self-sufficient for that sample and links out for anything generic.

The pages in the `mkdocs.yml` nav are the public website, written by the maintainer.
A change there fixes what is wrong or does what was asked, keeps the existing wording and structure, and anything else is proposed instead.
No Markdown file references `AGENTS.md`: a doc that needs one of its facts states it, or links to the doc that owns it.

The current assessment of the code is in [docs/code-review.md](docs/code-review.md), and what remains to be done is in [docs/backlog.md](docs/backlog.md).
Both are kept up to date rather than re-derived.

### Target platform

Target platform is Linux with Docker, including WSL2, and `bash`.
