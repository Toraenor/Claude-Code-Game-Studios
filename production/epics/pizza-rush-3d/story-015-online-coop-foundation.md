# Story 015: Online co-op, first slice — host, join by code, play one run over Unity Relay

> **Epic**: Pizza Rush 3D
> **Status**: Ready
> **Layer**: Core
> **Type**: Integration
> **Estimate**: XL (a spike first; split the follow-ups into their own stories)
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Online play for the 2-player co-op (the brief builds local split-screen first; this is the next step). One player hosts, the other joins from another machine, through Unity Relay so nobody opens a router port.

**ADR Governing Implementation**: N/A (minimal — no ADRs). The architecture choice below is recorded in this story's "Calls beyond the design" instead.
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: Netcode for GameObjects, Unity Transport and the Multiplayer Services package (Relay + sessions) all post-date the model's training data. **Before writing code, read the current package docs for the versions that Unity 6.7 resolves** (`docs/engine-reference/unity/` has no networking page yet: add one from what you read). Do not trust remembered API names.

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## What the game looks like today (why this is hard)

- The truck is **not a Rigidbody**. `TruckController` simulates itself on the fixed step from its own state, and the kitchen (`KitchenPhysics`) has its own fixed-step physics for the cook and the food, **riding the truck's per-step velocity change** (story 005). The cook and the driver are two halves of one simulation, not two independent players.
- Seats are local: `SeatAssignment` maps input *devices* to the Driver and Cook seats; `JoinScreen` is the lobby; `GameRun` runs the countdown, timer, deliveries and end; each seat has its own camera and viewport in split screen.
- Everything is prefab-built and tuned from ScriptableObjects (`.claude/rules/unity-prefabs.md`); input is `InputActionReference` on prefabs.

## Direction (decided here, to be confirmed by the spike)

**Host-authoritative, input-forwarding.** The host runs the one and only simulation (truck, kitchen, orders, timer, hazards, traffic), exactly as the game runs today. The client sends **inputs only** and receives **state** to render. Why: the truck/kitchen coupling makes two independent simulations drift; one simulation cannot. The host also plays its own seat locally with no added latency.

- Transport: **Unity Relay** (host allocates, shares a **join code**, client joins by code). No dedicated server.
- Library: **Netcode for GameObjects** over Unity Transport, with the Multiplayer Services package (authentication, Relay, session/lobby), unless the docs read in the spike say otherwise.
- Each side owns a seat: whoever hosts picks Driver or Cook; the joiner gets the other. Local split-screen stays working and stays the default.
- Rendering on the client: **interpolate** the host's snapshots (truck transform and velocity, kitchen items, cook, orders, timer, score). Prediction for the client's own seat is a **later** story; the first slice accepts the input delay.

## Acceptance Criteria

*Slice 1 is "it works between two machines on a normal connection", not "it feels perfect".*

- [ ] **Services set-up documented.** The Unity project linked to a Unity Cloud project with Authentication, Relay (and sessions if used) enabled is a **prerequisite the person does** (it needs their Unity account; Claude does not create or link it). The steps and what was configured are written in `docs/online/setup.md`; no secrets are committed (the project id is not a secret, any keys are never in git).
- [ ] **Packages added** via `Packages/manifest.json` at the versions the 6.7 docs name; the project still compiles, and the EditMode and PlayMode suites still pass with local play unchanged.
- [ ] **Host flow.** From the main menu a "Play online" entry leads to Host or Join. Hosting signs in anonymously, creates a Relay allocation, and shows a short **join code** (copy button), plus "waiting for a player".
- [ ] **Join flow.** Join takes the code, connects, and shows a clear error for a wrong code, an expired code, a full session, no internet or a timeout (no hang, no exception). Cancel returns to the menu.
- [ ] **Online lobby.** Both players see each other connected, their seats (host chooses; swap allowed before start, same as local) and a Ready state; the host starts the run. A player leaving the lobby is shown and freed.
- [ ] **One run, both seats, two machines.** Host drives or cooks, the client takes the other seat; each machine shows **only its own seat's full-screen view** (no split screen online). The run plays end to end: countdown, driving, cooking, deliveries, timer, crashes, the end screen with the same result on both machines.
- [ ] **Authority.** Truck, kitchen, food, orders, hazards, traffic, timer and score are simulated on the host only; the client's copies are driven by received state and never run their own gameplay simulation. The client's inputs (driver: steer/throttle/brake/reset; cook: move/act/etc.) reach the host and drive the matching local controller there.
- [ ] **Smooth enough to play.** With the host and client on one machine through Relay (and, once, on two machines), the client's truck/kitchen motion is interpolated without visible snapping at normal frame rates; the kitchen still visibly rides the truck on the client. The measured round trip and the snapshot rate are recorded in the evidence.
- [ ] **Disconnects.** The client dropping mid-run pauses or ends the run with a message on the host (not a frozen game); the host dropping returns the client to the menu with a message. Neither side throws exceptions in the log.
- [ ] **Local play untouched.** Local split-screen, the pause menu, audio and the end screen behave as before when not online. Online-only code is behind the online entry point and an assembly of its own, so a build without the packages' services still runs local play.
- [ ] **Pause online.** Pause does not freeze the other player silently: either it is disabled online for the first slice, or it shows "<name> paused" and stops the host's sim for both. Pick one and record it.
- [ ] **Tests.** Edit-mode tests for what is pure logic (join-code validation/format, seat negotiation, the online lobby state machine, the input-message encode/decode). A PlayMode test that hosts and joins **in one process** (host + a second client instance over loopback or Relay, if the test framework allows) and runs a few seconds of a run.

---

## Implementation Notes

- **Start with a thin spike** (no UI polish): host and client in two Editor/player instances, a cube that the client steers over Relay. Only when that works, wire the real truck. Write what you learn into `docs/online/setup.md`.
- **Inputs, not devices.** The host needs each remote seat's input as data (a small struct per fixed step: steer, throttle, brake, reset / move, act, ...). Look at how `TruckController` and `CookController` read their `InputActionReference`s and add an "input source" seam (local actions or network struct); do not fork the controllers.
- **One sim, two views.** Cameras, HUD, audio and the end screen are presentation; they run on both machines from the replicated state. The client does not run `GameRun`'s logic, it mirrors its state (phase, countdown, timer, deliveries, score).
- **What to replicate**, smallest first: truck pose + speed + steering + airborne flag; cook pose + state; kitchen items (positions, types) and station state; the active order and delivery progress; run phase and timer; one-shot events (crash, delivery, drop, honk) as RPCs so the client's audio/VFX fire. Hazards and traffic are deterministic from the route seed, so send the **seed and the traffic phase**, not every car, if the docs and the game allow.
- **Snapshot rate and bandwidth**: start at 20 to 30 Hz for the truck and kitchen, quantise positions, keep an eye on the relay's limits.
- **Seats**: `SeatAssignment` maps device ids; online, map a **client id** to a seat. Keep `SeatMemory` working for local only.
- **Order of work**: packages and set-up, spike, transport/connect UI, lobby, input forwarding, truck replication, kitchen replication, orders/timer/events, disconnect handling, tests, evidence.
- The truck's fixed-step sim and `KitchenPhysics` must keep running identically on the host. Do not move them onto Netcode's tick without a reason recorded here.
- Never put a join code, player id or the user's account details in logs that ship, or anywhere in git.

---

## Out of Scope (for this story; each is a likely follow-up story)

- **Client-side prediction and reconciliation** for the driver (input lag compensation), rollback, lag compensation of hazards.
- **Matchmaking**, public lobbies, friend lists, a server browser, cross-play platform accounts, voice chat, text chat.
- **More than two players**, spectators, host migration (host leaving ends the session).
- **Dedicated servers**, anti-cheat, security hardening beyond Relay's own encryption (the host is trusted).
- **Reconnect** to a run in progress.
- **Online settings polish**: ping display, region choice, NAT diagnostics, bandwidth tuning, network emulation tools.
- Any change to gameplay rules, tuning or art.

---

## Files

*To come* (names are proposals; keep online code in its own assembly):
- PizzaCoop/Assets/Scripts/Online/ (OnlineSession, RelayHost/RelayJoin, OnlineLobby, InputForwarding, state replication components)
- PizzaCoop/Assets/Scripts/Menu/ (a "Play online" entry and the host/join screens, in the same UI Toolkit paper style via `UiTheme`)
- PizzaCoop/Assets/Prefabs/ (a NetworkManager prefab and the networked variants or components added to the truck, cook and kitchen prefabs)
- PizzaCoop/Packages/manifest.json
- PizzaCoop/Assets/Tests/EditMode/Online*Tests.cs, PizzaCoop/Assets/Tests/PlayMode/OnlineTests.cs
- docs/online/setup.md, docs/engine-reference/unity/networking.md

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: the automated tests above plus a documented two-machine playtest in `production/qa/evidence/story-015-online-coop-foundation-evidence.md`:
- host and client on two machines, a full run each way (host drives, host cooks); screenshots of the host screen, join screen, lobby and both in-run views;
- the measured round-trip time and snapshot rate; any visible snapping, desync or lag noted honestly;
- the disconnect cases (client drops, host drops, wrong/expired code) each tried once.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-004-two-players-split-screen.md`, `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`, `production/epics/pizza-rush-3d/story-008-destination-marker-and-deliveries.md`
- Requires from the person: a Unity account, a Unity Cloud project linked to this project, Relay and Authentication enabled (see the first criterion).
- Unlocks: follow-up stories for prediction, reconnect and polish (to write after the spike).

## Calls beyond the design
- Host-authoritative with input forwarding, because the truck and the kitchen are one coupled fixed-step simulation, not two players · to be confirmed by the spike · 2026-12-15
- No split screen online: each machine shows its own seat full screen · 2026-12-15
- Client prediction deferred to a later story; slice 1 accepts the input delay · 2026-12-15
