# New Master — Telegram Mini App Migration Roadmap

## Goal

Deliver New Master as a Telegram Mini App. Telegram is the only supported client surface for this product. Preserve the existing game's original worlds, village, spin, raid, collection, social and LiveOps concepts while replacing the Unity-only presentation/runtime entry point with a web client and a server-authoritative game API.

This is an adaptation of the existing New Master project, not a 1:1 Coin Master clone.

## Repository baseline audit

- Repository: `mojealterego/Nem-master`
- Working branch: `main`
- Current head at audit: `414f4e75bb4bf7c0f9a2a7bfd76af7ac952c5b35`
- Unity target: `6000.3.0f1`; current project is Android-first.
- Existing codebase: 329 tracked files, including 150 C# files.
- Test inventory: 99 paths under `Assets/Tests` (including Unity .meta files); deterministic EditMode tests already cover economy, spin rules, progression, raids, collections, LiveOps, social and migrations.
- Existing systems include typed game state, deterministic spin resolution, 365-world data/catalog foundations, village progression/defense, raid and counter-attack logic, collections/pets, guild/co-op primitives, LiveOps, monetization gateway contracts, analytics buffering and online gateway interfaces.
- Existing online layer is contract-only: authentication, authoritative commands, cloud save and matchmaking interfaces exist, but no production backend implementation was found in the repository tree.
- No Telegram bot, Telegram Mini App web client, HTTP API host, database migrations, or production server implementation was found in the repository tree.
- Existing Unity UI is uGUI/TMP and cannot be used as a native Telegram web interface without a separate client implementation.
- Repository validation workflow checks Unity repository structure; the Android workflow requires Unity licensing secrets and builds APK/AAB. Neither proves Telegram Mini App readiness.
- Unity Editor compilation, Play Mode, Android device tests and release builds are explicitly not claimed as executed.

## Architecture decision

Do not ship Unity WebGL as the primary Telegram client. The existing project is Android/Unity-specific and its UI depends on Unity components. A WebGL wrapper would retain a large runtime payload and would not solve server authority, Telegram authentication, persistence or mobile WebView performance.

Target architecture:

1. **Telegram Mini App client** — TypeScript + React + Vite; responsive mobile-first UI; Telegram Web Apps SDK; accessible states for Idle, Loading, Success, Empty and Error; localization EN/PL; safe-area and theme integration.
2. **Game API** — ASP.NET Core HTTP API. The browser client sends raw Telegram `initData`; the API validates its HMAC and freshness before creating a session. Never trust `initDataUnsafe` or client-provided balances, rewards, prices, raid outcomes or progression.
3. **Application/domain layer** — extract and port deterministic game rules from Unity-coupled orchestration into testable C# domain/application services. Keep Unity presentation and MonoBehaviour dependencies out of the server domain.
4. **Persistence** — PostgreSQL in production; migrations; transactional economy ledger; optimistic concurrency/version checks; unique idempotency keys for commands; durable outbox for notifications/events.
5. **Bot integration** — Telegram Bot API for menu/main Mini App launch, deep links/referrals and permitted user notifications. Bot token remains server-side.
6. **Operations** — structured redacted logs, health/readiness endpoints, metrics (p50/p95/p99 latency, errors, memory), backups and rollback-capable deployment.

## Economy and player-safety invariants

- Game coins and progression are virtual entertainment value; no cash-out, transfer-to-cash or real-money wagering.
- Do not implement paid random spins, opaque loot odds, deceptive scarcity, loss-framed streaks, forced notifications or mechanics designed to impair player control.
- Show reward rules and purchase contents before confirmation. Purchases, if introduced, are direct and transparent; spending controls and parental/platform requirements must be respected.
- Provide session reminders, optional play-time limits, notification opt-in, cooldowns and a clear account/data support path.
- Server is authoritative for balances, energy, spin results, purchases, raids, collections, leaderboard scores and event claims.
- Client requests express intent only. Every state-changing command is authenticated, validated, rate-limited, idempotent and recorded in the ledger.
- Random outcomes use a server-controlled, testable RNG policy; clients never choose or submit outcomes.

## Ordered roadmap

| ID | Scope | Acceptance criteria | Status |
|---|---|---|---|
| NM-TG-01 | Repository and product audit | Baseline, current systems, missing production components and platform constraints documented | Complete |
| NM-TG-02 | Telegram product/API specification | Screen map, user flows, API contracts, auth/session rules, domain ownership and threat model | Complete |
| NM-TG-03 | Domain extraction | Deterministic game rules independent of Unity; unit tests retained/ported | Implemented — awaiting .NET 8 runtime and Unity Editor validation |
| NM-TG-04 | Telegram Mini App client shell | React/TypeScript app, Telegram SDK bootstrap, theme/safe-area, EN/PL, UI state model | Not started |
| NM-TG-05 | Telegram bot and secure authentication | Bot launch/menu/deep links; server-side initData HMAC + freshness validation; replay protections | Not started |
| NM-TG-06 | API and persistence | ASP.NET Core API, PostgreSQL schema/migrations, ledger, idempotency, concurrency and outbox | Not started |
| NM-TG-07 | Core game vertical slice | Profile, balance, energy, spin, reward feedback and world progression end-to-end | Not started |
| NM-TG-08 | Village, raids and collections | Server-resolved upgrades, defense, raids, counter-attacks, card/pet collections | Not started |
| NM-TG-09 | Social and LiveOps | Friends, guild/co-op, leaderboards, missions, events and notification consent | Not started |
| NM-TG-10 | Monetization and compliance | Transparent direct purchases only; platform payment integration and safety controls; no cash-out | Not started |
| NM-TG-11 | Security, simulation and E2E | Unit/integration/E2E, offline/retry/conflict/failure simulation, abuse and concurrency tests | Not started |
| NM-TG-12 | Deployment and Telegram release | HTTPS hosting, bot configuration, monitoring, backups, rollback and production smoke tests | Not started |

## Implementation constraints

- Work only on the existing `main` branch.
- Do not create branches.
- Do not delete or overwrite unrelated existing files.
- Inspect existing content before editing it.
- Keep the Unity project and its Android pipeline intact unless a separately approved change requires otherwise.
- Add the Telegram implementation alongside the existing Unity project; do not make the Unity Android game disappear as a side effect.
- Mark a roadmap item complete only after its acceptance criteria and relevant tests have actually passed.

## Telegram integration security reference

Telegram's official Mini Apps documentation requires sending raw `Telegram.WebApp.initData` to the backend for validation. Parsed client-side `initDataUnsafe` is untrusted. The server must validate the signature before treating the Telegram user identity as authenticated.

Official documentation: https://core.telegram.org/bots/webapps
