# Testcontainers only: no Docker Compose and no Aspire

The planning brief planned a root `docker-compose.yml` for Postgres and RabbitMQ, with .NET Aspire to be revisited later. At the kick-off (2026-12-02) we decided that the repo has **no shared local-run setup**. A demo is run through its proof tests, and each container demo starts its own Postgres or RabbitMQ with **Testcontainers**, both on the dev machine and in CI. Only 6 of the 20 demos need containers (#6, #13, #15, #16, #17, #19). A root compose file would add the only thing all demos share (see [ADR 0001](0001-standalone-demos-instead-of-one-app.md)) and would help only hand-exploration.

## Considered Options

- **Root Docker Compose** (the brief's plan): useful for poking a running Minimal API with `.http` files against a real database, but the proof tests already show that, and it is one more shared file to keep in sync.
- **Aspire 17 AppHost**: orchestrates running services, while these demos are mostly libraries plus tests. Aspire 17 changed its AppHost model and supports only its latest release, which means ongoing upkeep for about 3 hours a week, and it teaches Aspire rather than the 20 patterns. It belongs to the architect track.

## Consequences

- The prerequisites are the .NET 11 SDK and Docker Desktop running Linux containers.
- CI runs on `ubuntu-*` runners. Windows-hosted runners cannot run Linux containers.
- A demo may add its own `compose.yaml` inside its demo folder only when its issue says why. There is never one at the root.
- The Testcontainers version is pinned when the first container demo is built, not in M0.
