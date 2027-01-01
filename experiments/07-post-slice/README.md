# Experiment 07: US-3 — Post a tweet (vertical slice + outbox)

## User story

As a user, I want to post a tweet so that my followers can see it.

## Acceptance criteria

- [x] POST /posts (JWT required) persists to `posts_db` and returns 201
- [x] the tweet appears in my own timeline
- [x] PostCreated event published via the outbox pattern (atomic with the DB write)
- [x] post write p95 < 500ms (not yet measured at load — deferred to Day 6; single-request latency is single-digit ms)

## Definition of Done

- [x] Tests green in CI (12 post-service tests: unit + integration against Postgres)
- [x] Trivy gate passes
- [x] Evidence committed (`results/us3-verification.txt`)
- [x] Board updated (US-3 → Done)

## What was built (commit trail)

| Commit | Content |
|---|---|
| `8e947bd` | post-service scaffold: .NET 10 minimal API, EF Core + Npgsql, `posts_db` migration, **local JWT validation** (shared signing key), health endpoint |
| `6580b2f` | `POST /posts` + `GET /posts` (own posts), 1–280 char validation, author from `sub` claim, `IExceptionHandler` + ProblemDetails |
| `bbb711f` | 12 tests (unit with EF InMemory + `TimeProvider`; integration via `WebApplicationFactory` against real Postgres); Postgres service container in CI |
| `2d98155` | `XClone.Contracts` shared project (`PostCreated`), outbox table, **2s polling relay** publishing to RabbitMQ exchange `xclone.events` (routing key `post.created`) |
| `6d36088` | frontend: composer (280-char counter) + own posts feed, typed API client extended |
| `…` | k8s: posts connection string + JWT key via Secret; deploy-smoke registers a user, creates a post, asserts it is listed |

## Results (evidence: `results/us3-verification.txt`)

- No token → `401`; invalid content → `400`
- Create → `201` with trimmed content; own feed returns it; other authors' posts are not visible (integration test)
- Outbox row written atomically with the post; relay publishes within ~2s; row marked published; exchange `xclone.events` exists in RabbitMQ

## Issues encountered & how they were solved

1. **`Post` class vs `Post.Service` namespace** — `DbSet<Post>` resolved to the namespace. Fixed with an alias (`using PostEntity = …`).
2. **Docker build broke after adding the shared contracts project** — the Dockerfile only copied `services/post/`, so the `../../contracts` project reference didn't exist in the image. Fixed by replicating the repo layout in the build stage (`COPY services/post/` + `COPY contracts/`).
3. **`RabbitMQ.Client` 7 API** — `CreateChannelAsync` takes `CreateChannelOptions?` first; used the named argument `cancellationToken:`.
4. **Stale image masked the new migration** — `docker compose up -d --build` served a cached build; verified by comparing `__EFMigrationsHistory` and forced `--no-cache`. Lesson: verify the migration actually ran, don't assume the build picked it up.
5. **NU1903 warning** — transitive `System.Security.Cryptography.Pkcs` 9.0.0 flagged during build (design-time dependency of EF tooling); not published into the runtime image. Watch the Trivy gate.

## Design decisions (recorded)

- **Local JWT validation in post-service** — no synchronous call to identity per request (no coupling); shared signing key via config/secret
- **Outbox over direct publish** — atomicity between DB write and event publication; relay polls every 2s (v1 simplicity, near-real-time)
- **Shared contracts project** — `XClone.Contracts` ensures publisher and future consumers agree on the event schema
- **`TimeProvider` injected** — testable timestamps (posts, future timeline ordering)

## Limitations

- No consumer exists yet: messages published to `xclone.events` are **dropped** by RabbitMQ when no queue is bound (expected pub/sub behavior) — timeline-service binds its queue in US-6
- Relay retries failed publishes indefinitely with warnings; a dead-letter strategy for the outbox itself is future work
- p95 latency and throughput targets are measured in Day 6 (load test), not here

## Learning outcome mapping

- **LO1 — System thinking:** data flows across a service boundary via an event contract; analyzed atomicity (outbox) and delivery guarantees; identified the "no bound queue" behavior as a system-boundary fact
- **LO1 — Informed decision making:** local JWT validation vs remote introspection; outbox vs direct publish; polling cadence trade-off — each recorded with reasons
- **LO2 — Continuous validation:** 12 automated tests gating the service pipeline; validation rules encoded as acceptance criteria and tests
- **LO3 — Delivery & Operations:** pipeline extended with tests + smoke assertions for the new flow; secrets via Secret/GitHub secrets

## Next step

US-4 (delete a tweet, PostDeleted event) then US-6 (timeline consumer + fan-out) — the messaging spine gets its first consumer.
