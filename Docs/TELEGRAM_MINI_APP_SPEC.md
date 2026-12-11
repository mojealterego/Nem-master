# New Master — Telegram Mini App Product and API Specification

Status: specification baseline for roadmap item NM-TG-02. This document defines the first playable vertical slice and its contracts; implementation status is tracked separately in `TELEGRAM_MINI_APP_ROADMAP.md`.

## 1. Product boundary

- Product: New Master.
- Client: Telegram Mini App only; no separate native mobile client is part of this delivery.
- Launch: bot profile Main Mini App and menu button; deep links may carry a validated referral/invite code.
- Languages: Polish and English initially; choose Telegram language when supported, otherwise English; allow an in-app override.
- Account identity: Telegram numeric user ID, stored as a signed 64-bit integer. Never use a client-supplied user ID as proof of identity.
- Game value: virtual non-cash currency and progression. No cash-out or real-money wagering.

## 2. First playable screen map

### A. Boot / authentication
- Read Telegram WebApp bridge and raw `initData`.
- Display a clear loading state while the server validates the signed launch data.
- If opened outside Telegram, show a development-only preview only when explicitly enabled by the deployment environment; production rejects unauthenticated browser sessions.
- Handle expired, malformed or replayed launch data with a recoverable error and a reopen-in-Telegram action.

### B. Home / village
- Player name/avatar supplied by the authenticated server profile.
- Current world and village progress.
- Coin balance and energy balance from server snapshot.
- Primary actions: Spin, Village, Raids, Collection, Social, Events.
- Last action result and pending sync state.
- No fake balances or locally invented reward outcomes.

### C. Spin
- Show available energy and the cost of one spin before action.
- Disable the action while a request is pending or energy is insufficient.
- Submit a spin command with a client-generated idempotency key.
- Animate only after the server accepts/resolves the command; render the returned outcome.
- On timeout, retry with the same idempotency key or fetch command status; never create a second spin because the first response was lost.

### D. Village
- Show server-owned building levels, upgrade costs and repair state.
- Preview exact cost and resulting level before confirmation.
- Upgrade/repair commands use idempotency keys and server-side precondition checks.

### E. Raids
- Show eligible targets and protection state supplied by the API.
- Confirm target and expected cost before sending.
- Server resolves target eligibility, shields, damage, loot and counter-attack state.
- Never expose another player's private profile or allow the client to choose loot.

### F. Collection
- Show owned cards, pets and artifacts, set completion and claimable rewards.
- Claim each reward once; duplicate submissions return the original result.

### G. Social / events
- Friends, guild/co-op contributions, leaderboard snapshots, missions and active UTC event windows.
- Respect blocks, privacy settings and notification consent.
- Leaderboard and guild contributions are projections of server-validated events, not client-reported scores.

### H. Settings / account
- Language, sound/haptics preferences where supported, notification opt-in, session reminders and play-time controls.
- Explain account support and data handling.
- Provide a visible path to stop notifications and close the app.

## 3. UI state contract

Every screen that performs asynchronous work must represent:
- `Idle`: ready for input.
- `Loading`: request in flight; prevent duplicate submission.
- `Success`: render server-confirmed result.
- `Empty`: valid response with no available content.
- `Error`: actionable message, retry only when safe, preserve idempotency key for retriable commands.

Global app states:
- `Bootstrapping`
- `Authenticated`
- `ReauthenticationRequired`
- `Offline`
- `Maintenance`

The client may cache read-only snapshots for quick rendering. It must not grant rewards or mutate authoritative balances offline. Pending commands are retried only with their original idempotency keys.

## 4. API conventions

- Base path: `/api/v1`.
- Transport: HTTPS only; JSON request/response.
- Authentication: `Authorization: tma <raw-init-data>` for session exchange; subsequent requests use a short-lived server-issued access token in a secure in-memory client store.
- Server validates Telegram HMAC signature and `auth_date` freshness; reject invalid signatures and stale payloads. Do not accept `initDataUnsafe` as authentication.
- All state-changing requests require `Idempotency-Key` (UUIDv7 or cryptographically random UUID).
- All requests have correlation IDs; logs redact auth headers, bot tokens, raw init data and personal data.
- Error envelope: `{ code, message, correlationId, retryable }`. Never return stack traces or internal exception text.
- Currency and counters are integer values; no floating-point arithmetic for balances.
- Server responses include a monotonically increasing player-state version.

## 5. Initial endpoints

| Method | Path | Purpose |
|---|---|---|
| POST | `/api/v1/auth/telegram` | Validate raw Telegram init data and exchange it for an app session |
| POST | `/api/v1/auth/refresh` | Rotate/refresh a valid app session |
| GET | `/api/v1/me` | Authenticated player profile and state version |
| GET | `/api/v1/game/snapshot` | Authoritative balance, energy, world, village, collection and event snapshot |
| POST | `/api/v1/game/spins` | Execute one server-authoritative spin |
| GET | `/api/v1/commands/{idempotencyKey}` | Retrieve the result of a command after timeout/reconnect |
| GET | `/api/v1/worlds/current` | Current world definition and unlock requirements |
| POST | `/api/v1/village/buildings/{buildingId}/upgrade` | Upgrade a building |
| POST | `/api/v1/village/buildings/{buildingId}/repair` | Repair a damaged building |
| GET | `/api/v1/raids/targets` | Return eligible raid targets |
| POST | `/api/v1/raids` | Resolve a raid on the server |
| GET | `/api/v1/collections` | Return collection inventory and set state |
| POST | `/api/v1/collections/{setId}/claim` | Claim a completed set reward once |
| GET | `/api/v1/events/active` | Return active events and missions |
| POST | `/api/v1/events/{eventId}/missions/{missionId}/claim` | Claim an eligible mission reward once |
| GET | `/api/v1/social/leaderboard` | Return a bounded, privacy-safe leaderboard |
| GET/PATCH | `/api/v1/settings` | Read/update language, reminders and notification preferences |

## 6. Command envelope

Example spin request:

```json
{
  "expectedStateVersion": 12,
  "clientRequestTime": "2026-12-11T12:00:00Z"
}
```

Headers:
- `Authorization: Bearer <app-session-token>`
- `Idempotency-Key: <unique-command-id>`
- `X-Correlation-ID: <request-id>`

The player identity is derived exclusively from the validated session. The client must not submit a balance, reward, energy-after-spin, RNG seed, slot symbols or outcome type.

Successful response contains:
- command ID and idempotency key;
- accepted/resolved timestamp;
- outcome type and server-generated presentation payload;
- resulting balance and energy;
- resulting state version;
- any progression/event deltas.

## 7. Persistence model (initial logical schema)

- `players`: internal player ID, unique Telegram user ID, locale, created/updated timestamps, account status.
- `player_state`: player ID, state version, world ID, village level, energy, timestamps.
- `wallets`: player ID, currency code, available balance, version.
- `economy_ledger`: immutable transaction ID, player ID, command ID, transaction type, signed delta, balance-after, metadata, created timestamp.
- `game_commands`: player ID, idempotency key, command type, request hash, status, result payload, created/completed timestamps; unique(player_id, idempotency_key).
- `spins`: command ID, player ID, server-selected outcome, reward breakdown, RNG audit reference, created timestamp.
- `villages`, `buildings`, `collections`, `collection_items`: normalized progression/inventory state.
- `events`, `missions`, `mission_progress`, `reward_claims`: UTC windows and one-time claims.
- `friends`, `blocks`, `guilds`, `guild_members`, `guild_contributions`: social relationships and server-recorded contributions.
- `outbox_messages`: transactional events for bot notifications and downstream processing.
- `audit_events`: security-relevant actions with redacted metadata.

## 8. Transaction and idempotency rules

For a state-changing command:
1. Authenticate and authorize the player.
2. Validate payload shape, bounds, rate limit and state preconditions.
3. Insert or lock the idempotency record. If the key already exists with the same request hash, return its stored result. If the same key is reused with a different request hash, return a conflict.
4. Lock/version-check the player's relevant state.
5. Apply domain rules and append ledger entries in one database transaction.
6. Persist command result and outbox event in the same transaction.
7. Commit, then return the stored result.

Never perform external network calls inside the economy transaction. Outbox consumers must be idempotent.

## 9. Security and abuse controls

- Validate Telegram init data on the server using the documented HMAC scheme and a strict maximum age.
- Constant-time signature comparison; reject duplicate or malformed query parameters.
- Rate-limit authentication, spins, claims, raids, referrals and social mutations by player and network signal.
- Enforce server-side ownership and authorization on every object identifier.
- Bound payload sizes and string lengths; parameterize SQL; encode user-generated text on output.
- Use CSRF-safe session strategy, strict CORS allowlist, CSP, secure headers and HTTPS.
- Bot token and database credentials are deployment secrets; never commit them.
- Redact raw Telegram init data, access tokens, bot tokens and sensitive personal fields from logs.
- Protect against replay, duplicate claims, race conditions, multi-device command races and leaderboard manipulation.

## 10. Offline and failure behavior

- Cache last successful read-only snapshot with its server version and fetched timestamp.
- Offline mode is read-only. Disable spin, purchase, raid and reward-claim actions.
- Retry safe reads with bounded exponential backoff and jitter.
- Retry commands only using the same idempotency key; query command status after ambiguous timeouts.
- Resolve stale state by fetching a new snapshot; do not merge client-side currency values.
- Test API timeout, 429, 5xx, expired session, duplicate command, concurrent command, database rollback and outbox retry.

## 11. Acceptance criteria for NM-TG-02

- Screen map and core user flows are defined.
- Authentication and trust boundary are explicit.
- API endpoints and command envelopes are defined.
- Database ownership, ledger, idempotency and concurrency rules are defined.
- Offline/failure states and abuse controls are defined.
- Virtual-currency and player-safety invariants are explicit.
- No production code is claimed by this specification alone.
