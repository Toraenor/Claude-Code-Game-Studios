# Story 016: Steam friends on the main menu — invite a friend into your party

> **Epic**: Pizza Rush 3D
> **Status**: Blocked (needs story 015 Complete)
> **Layer**: Presentation
> **Type**: Integration + UI
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Online co-op without typing a join code: the main menu shows the player's Steam friends, and one click invites a friend into your party; the friend accepts from Steam and lands in your lobby.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: Steamworks has no official Unity package. The usual wrappers are Steamworks.NET and Facepunch.Steamworks; **pick one in the first task and check that it loads and runs on Unity 6.7** (the editor may use a CoreCLR/Mono transition, see `docs/engine-reference/unity/VERSION.md`). Native Steam DLLs, `steam_appid.txt` and the wrapper's initialisation order are the usual pitfalls. Read the wrapper's current docs and Steamworks' ISteamFriends / ISteamMatchmaking / rich presence pages before coding; do not rely on remembered API names.

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Dependency (hard)

**Story 015 must be Complete first.** This story adds a *front door* to the online session; it does not build the session. It needs, from 015: hosting a Relay session and getting its join code, joining by code, the online lobby, and seat negotiation. Do not start the code until a host and a client can play a run over Relay.

## Direction

**Steam is the social layer, Relay stays the transport.** Steam provides identity, the friend list, presence and invites; the game traffic still goes over Unity Relay from story 015. The bridge is the Relay **join code**, carried through Steam:

1. Host starts an online lobby (015) and gets a join code.
2. Host publishes the code in **Steam rich presence** (a `connect` value) and/or a Steam lobby's metadata, so a friend's accept action carries it.
3. Host clicks a friend in the menu; the game opens Steam's invite (an overlay invite dialog or a direct invite). The friend accepts in Steam, the game starts (or is already open) and receives the connect data; it joins by that code through the same path as a typed code.

If the docs show a simpler reliable path (for example a Steam lobby as the party object that holds the code), take it and record it under "Calls beyond the design".

## Acceptance Criteria

- [ ] **Steam set-up documented.** A Steam App ID is needed. During development use the shared test id (480, "Spacewar") through `steam_appid.txt`; the **real App ID, a Steamworks partner account and a store page are the person's to create** (Claude does not). The steps and what each id is used for are in `docs/online/steam-setup.md`. `steam_appid.txt` is for development only and never ships in a release build; no keys or secrets are committed.
- [ ] **Wrapper chosen and initialised.** The chosen Steamworks wrapper is added and justified in the story's "Calls beyond the design". Steam initialises once at start, runs its callbacks every frame, shuts down on quit and **fails soft**: with Steam closed, offline or not installed, the game still runs, local play works, the friends panel says "Steam not running" and nothing throws.
- [ ] **Friends panel on the main menu.** A "Friends" panel (or button opening one) in the paper-UI style lists the player's Steam friends with name and avatar, sorted: playing this game first, then online, then away, then offline. It refreshes when a friend's state changes. It is fully usable with keyboard and gamepad through `UiNav` (no mouse-only controls), respects text-size and reduce-effects settings, and stays readable at 1280x720.
- [ ] **Invite.** Each online friend has an "Invite" action. It is available once the player is in an online lobby (hosting). If the player is not yet hosting, choosing Invite **creates the party** (opens the online lobby from 015) and then invites. A clear state is shown per friend: invite sent, accepted, declined or timed out, already in your party, not playing / offline (the game may still send a Steam invite where Steam allows it).
- [ ] **Accepting.** A friend who accepts an invite joins the host's lobby: if the game is running, from the menu or from an unrelated screen, it goes to the lobby (asking first if they are in a run); if the game is not running, Steam starts it and it joins on boot. Seat negotiation then works as in 015. A full, expired or stale invite shows a clear message, not a hang.
- [ ] **Join a friend.** A friend who is hosting shows "Join" in the panel, using their rich presence, with the same outcome as accepting an invite.
- [ ] **Rich presence.** The player's Steam status reads accurately ("In the menu", "In a lobby 1/2", "Delivering pizzas") through the localisation-ready strings, and the `connect` data is only set while there is a joinable lobby and cleared when it closes.
- [ ] **Overlay.** The Steam overlay opens over the game (Shift+Tab) without breaking input or pause; the invite dialog works from the party screen. The Steam overlay is not required: the in-game friends panel alone is enough to invite.
- [ ] **Privacy.** Only what is needed is shown (display names and avatars, as Steam allows); the friend list is never logged, stored on disk or sent anywhere but Steam. Join codes are not shown to anyone who is not invited unless the host chooses to copy one.
- [ ] **Local and manual join intact.** Without Steam, typing a join code (015) still works and local split-screen is unaffected. All Steam code is in its own assembly and behind a scripting define, so the game builds and runs with the Steam wrapper removed.
- [ ] **Tests.** Edit-mode tests with a fake Steam service (an interface with a fake implementation) cover: friend sorting and filtering, the invite state machine, building and parsing the connect string, fail-soft when Steam is unavailable, and refusing a stale or malformed invite. The real Steam calls are not unit-tested; they are covered by the playtest evidence.

---

## Implementation Notes

- **Seam first**: define `IFriendsService` / `IPartyInvites` in the game assembly, a Steam implementation in the Steam assembly, and a fake for tests and for machines with no Steam. The menu talks to the interface only.
- **Where the code travels**: rich presence `connect` (a short string such as the Relay join code, plus a version tag so an old build refuses a new code) and, if used, Steam lobby data. Keep the string small and validated; treat everything received from Steam as untrusted input.
- **Launch arguments**: a friend who accepts while the game is closed starts it with the connect data on the command line (or via the Steam launch API); handle both the "game already running" callback and the "game started by invite" path. These are different code paths and both need a test run.
- **Avatars**: Steam returns raw image data; convert once per friend and cache it as a `Texture2D`/`Background` for UI Toolkit, with a placeholder while it loads.
- **Panel**: reuse the paper chips and `UiNav` focus ring from the alpha; do not offset the focus outline (see alpha polish). Keep the list virtualised if the friend list is long.
- **Testing needs two Steam accounts** on two machines (or one machine plus a second account on a VM / a friend). Spacewar (480) works for both during development; friends must be on each other's list.
- Never ship `steam_appid.txt`, the test id, or developer-only debug menus.

---

## Out of Scope

- Steam achievements, stats, leaderboards, cloud saves, workshop, trading cards, store-page assets and the Steam build/depot pipeline (a release story).
- Cross-platform friends (Epic, consoles) and cross-play accounts.
- Steam-based transport (Steam Networking Sockets, P2P); Relay stays the transport.
- Voice chat, text chat, parties larger than two, matchmaking and public lobbies, "recent players", blocking and reporting.
- Steam Deck verification work and Steam Input glyph support (separate polish stories).

---

## Files

*To come* (proposals):
- PizzaCoop/Assets/Scripts/Online/ (`IFriendsService`, `IPartyInvites`, invite state machine, connect-string codec)
- PizzaCoop/Assets/Scripts/Online/Steam/ (own assembly, behind a scripting define: Steam init and callbacks, friends, rich presence, invite handling)
- PizzaCoop/Assets/Scripts/Menu/ (the friends panel and its row, in the paper style; a button on the main menu)
- PizzaCoop/Packages or Assets/Plugins (the chosen Steamworks wrapper and native libraries)
- PizzaCoop/Assets/Tests/EditMode/Friends*Tests.cs
- docs/online/steam-setup.md

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration + UI
**Required evidence**: the edit-mode tests, plus in `production/qa/evidence/story-016-steam-friends-and-invites-evidence.md`:
- a **two-account, two-machine** run: host invites from the panel, friend accepts in Steam, both land in the lobby and play to the end screen; and the reverse (friend uses "Join");
- the closed-game case (friend accepts while the game is not running) and the stale-invite case;
- Steam closed / offline: the panel's message, and the game still working;
- retained screenshots of the main menu, the friends panel (several friends, with an empty list and with Steam unavailable) and the invite states, with keyboard and gamepad focus visible.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-015-online-coop-foundation.md` (**must be Complete**).
- Requires from the person: a Steam account (two for testing), and later a Steamworks partner account and a real App ID for release (see the first criterion).
- Unlocks: a Steam release pipeline story, achievements, richer parties.

## Calls beyond the design
- Steam is only the social layer; Relay from story 015 stays the transport, and the Relay join code travels through Steam rich presence · 2026-12-15
- Development uses the shared test App ID 480; the real App ID is the person's to create · 2026-12-15
- Steam code sits behind an interface and a scripting define so the game still runs without Steam · 2026-12-15
