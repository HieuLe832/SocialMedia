# SocialMedia contributor guide

These instructions apply across the repository. Treat changes as production code.
Keep each change focused and preserve the Vietnamese UI, including validation
messages and accessible labels.

## Start with a failing test

For every feature and bug fix, write a test for the requested behavior first.
Run it and confirm it fails for the expected reason. Make the smallest change
that passes, then refactor with the tests green. Before changing untested code
in a refactor, capture its current behavior in a test.

- Use xUnit in `backend/SocialMedia.Tests` for business rules and use cases.
  Use PostgreSQL integration tests for queries, migrations and API behavior.
- Use Vitest and React Testing Library for UI behavior. Use Playwright for
  critical flows that cross the browser and API.
- Test denied access and failure paths. For example, verify that a third user
  can neither fetch a private conversation nor receive its SignalR events.

## Preserve Clean Architecture

Follow the boundaries enforced by
[DependencyTests.cs](backend/SocialMedia.Tests/Architecture/DependencyTests.cs)
in the .NET 10 solution.

- **Domain** owns business rules and uses only the standard library.
- **Application** owns use cases and the interfaces they need. It depends only
  on Domain. Keep HTTP, Identity and persistence types out of both core layers.
- **Infrastructure** implements those interfaces using EF Core, PostgreSQL,
  Identity and storage adapters. Keep migrations here.
- **Api** handles HTTP and SignalR, maps requests to use cases and translates
  results. Wire Infrastructure in `Program.cs`. Keep controllers and hubs free
  of database access and business rules.

In the React and TypeScript frontend, keep feature code in
`frontend/src/features`, shared UI in `frontend/src/components` and API clients
in `frontend/src/api`. Use TanStack Query for server state. Keep client types,
cache updates and realtime handlers consistent with API changes.

## Share educational changes

When a change teaches a useful engineering lesson, add a Vietnamese entry to
**Nhật ký thay đổi** on `/system` in the same change. Explain the problem,
the design decision and what readers can observe or try. Link directly to the
relevant walkthrough or experiment when available. Keep routine maintenance
out of the learning journal.

## Keep the app unnamed

Do not introduce or restore a product name, logo, app icon or branded favicon.
Keep user-facing text, accessible labels and metadata free of branding. Use
descriptive Vietnamese titles such as `Mạng xã hội` or `Tin nhắn`. Keep
repository and component names internal. Functional icons for navigation,
actions and status are welcome.

## Use original UI icons

Reuse [MachIcon](frontend/src/components/MachIcon.tsx) first. For a missing icon,
prefer generating original artwork and adapting it into a small, optimized SVG
that matches the existing set. Check it at its actual display size. Give
icon-only controls an accessible name and hide decorative artwork from assistive
technology. Do not add icon packages or introduce new uses of `lucide-react`,
even though existing components still import it.

## Design avatars for mixing and matching

- Keep heads, hair, limbs and clothing rounded and expressive. Use Roblox as
  inspiration for playful textures and bold prints. Avoid boxy silhouettes.
- Favor absurd combinations, exaggerated reactions and deadpan humor over
  cuteness alone. Think of a very serious pigeon doctor, a hamster trying
  to hold back tears or a T-Rex sitting in a toilet.
- For trend requests, look beyond the examples. Browse Roblox and TikTok
  references when available. Image searches and stills work well for facial
  expressions. Turn the ideas into original, wearable items in the repo.
- For catalog expansions, aim for large, varied batches across skins, faces,
  hair and heads, shirts, bottoms and accessories. Keep pieces in the existing
  categories. A preset can show the joke, but users should be able to wear
  the pigeon's head with any shirt or the doctor's coat with any head.
- Preserve saved looks when adding parts. Check mixed outfits from several
  angles and at profile size. Share a gallery or before-and-after comparison
  so the user can judge the result.

## Protect users and data

- Enforce authorization on the server for each resource and realtime recipient.
  Validate uploads and other untrusted input. Never log tokens, credentials or
  private message content.
- Bound feed and message queries with pagination. Check query counts and indexes
  when changing hot paths.
- Include a reviewed EF Core migration for schema changes. Test upgrades against
  existing data and document recovery steps for changes that risk data loss.

## Declare dependencies

Declare each required runtime service in `compose.yaml` for local development
and `compose.demo.yaml` when the demo needs it. Reuse existing services first.
Specify image versions, health checks, configuration and persistent storage as
appropriate. Update `.env.example`, setup docs and CI when requirements change.
Keep real secrets out of Git.

Declare code libraries in the owning `.csproj` or `frontend/package.json`.
Commit `frontend/package-lock.json` with npm dependency changes.

## Verify the affected paths

Use [README.md](README.md) for setup and [the CI workflow](.github/workflows/test.yml)
for the full checks. Run focused tests while developing, then the affected suites.

- **Backend** — From the root, run `dotnet restore SocialMedia.slnx` and
  `dotnet test SocialMedia.slnx --no-restore --configuration Release`.
- **Frontend** — In `frontend/` with Node.js 22, run `npm ci`, `npm test` and
  `npm run build`.
- **Browser** — After frontend setup and .NET restore, run
  `npx playwright install --with-deps chromium` and `npm run test:e2e` in `frontend/`.
- **Deployment** — For demo changes, run the relevant smoke and restore checks
  from CI in an isolated Compose project.

Before integration or browser tests, set `SOCIALMEDIA_TEST_POSTGRES` to a
development or test PostgreSQL connection with permission to create databases.
The suites create and drop temporary databases. Never point them at production.

Report what passed, what failed and any checks you could not run.

## Commit and push identity

When the user confirms a push, default to pushing directly to `master`
without opening a PR unless they request a different workflow. Verify the
remote commit after pushing.

Use `Codex <codex@openai.com>` as both Git author and committer for every
commit you create. Do not add personal attribution or co-author trailers.
Before pushing, verify both fields on every outgoing commit with
`git log --format='%h %an <%ae> | %cn <%ce>' <remote-base>..HEAD`.
Stop if either identity differs. GitHub records the authenticated account
that pushes separately from these Git fields.
