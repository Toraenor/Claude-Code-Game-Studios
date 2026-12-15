# Story 018: Timed shift, endless orders, stars by deliveries

> **Epic**: Pizza Rush 3D
> **Status**: Ready
> **Layer**: Core
> **Type**: Logic + Integration + UI
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: A run becomes a shift: a fixed clock, orders that never stop, and 1 to 3 stars for how many pizzas were delivered. It is the first thing the expansion needs, because every city and every shift is scored this way.

**Why**: Today a run ends after 6 deliveries and the only question is "did we make it?". With a fixed clock and endless orders, a good team does more, so there is always a score to beat.

**What changes in the code** (found by reading it):
- `DeliveryRun` picks 6 spots up front (`PickSpots`), starts the timer with the first trip's allowance, adds time on each delivery, and ends at `Delivered >= deliveries`.
- `OrderList` draws a fixed list once. Boxes point at an order by its index, so orders may be added at the end but never removed or re-ordered.
- `RunStats.Stars()` gives 1 star for winning, 1 for at most 3 crashes, 1 for 20 s left.
- `DeliveryHud` draws one pip per delivery (`RebuildPips`), and `OnDelivered(done, bonus)` shows the seconds gained. `OrderBoard` builds its rows once in `Start`.
- `DeliveryRun` spawns one `Customer` per stop, in `SpawnCustomers`.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: LOW
**Engine Notes**: plain C# and UI Toolkit already in use; no new package.

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

**Sequencing**: can start now.

---

## Acceptance Criteria

*Numbers are starting values to tune by playing. Each is in a data asset, never in code.*

- [ ] **Fixed clock.** A shift lasts 300 s (`shiftSeconds`). Deliveries add no time. When the clock reaches 0 the shift ends at once; a delivery made on the last step still counts, as today.
- [ ] **Endless deliveries.** After each delivery the next destination appears, for as long as the shift lasts. The next destination is always known one ahead, so the "NEXT" hint keeps working. The same seed gives the same list of destinations.
- [ ] **Endless orders.** 4 orders are open at any time (`openOrders`). When one is delivered it leaves the board and a new one takes its place. At most 2 open orders are the same recipe (with a single-recipe menu this rule is ignored). The same seed gives the same orders.
- [ ] **Any boxed pizza can be delivered**, as today. Orders do not expire.
- [ ] **Stars by deliveries.** 4 deliveries give 1 star, 6 give 2, 8 give 3 (`starDeliveries`, three rising numbers). Crashes, drops and top speed stay on the end screen as statistics and give no star.
- [ ] **Win or fail.** With 1 star or more the end screen shows the win look; with 0 stars, the "time's up" look. Both show the deliveries made and how many the next star needed.
- [ ] **Driver's HUD.** The delivered chip shows the count and three star marks with their targets (for example 5, and the next star at 6). Earning a star during the shift gives a short celebration (star fills, sound) that hides nothing the driver needs.
- [ ] **Clock warning.** The existing warning still shows from 20 s; the last 10 s tick audibly.
- [ ] **Order board.** It shows only the open orders with their state (to do, boxed, on the floor). A new order is visibly new for about 1 s. The board never grows past its 4 rows.
- [ ] **Customers.** The current and the next stop have a customer; customers are reused, so a long shift does not keep adding objects to the scene.
- [ ] **Texts.** No text in the game still promises 6 pizzas or added time (join screen, How to Play cards, in-run hint). The lobby's "blue beacon" and the in-run hint's "pink beacon" are made to say the same colour as the beacon.
- [ ] **Brief updated.** The "Goal & fail state" section of `design/game-brief.md` describes the shift and its stars.
- [ ] **Tests pass.** Edit-mode: star thresholds (below, on and above each one), open orders always 4, the same-recipe limit, same seed gives same orders, a box keeps pointing at its own order after many refills. Play-mode: a shift with a short clock delivers, refills and ends. The existing suites still pass.
- [ ] **Look.** Screenshots of the HUD, the order board and both end screens.

---

## Implementation Notes

- **Where the 4 / 6 / 8 come from**: a trip is at least 160 m in a straight line. At the current allowance (distance x 1.3 / 14 m/s + 8 s) a typical 250 m trip is worth about 31 s, so 300 s holds about 9 trips at the pace today's timer asks for. Check them by playing before anything else is tuned.
- Keep `OrderList` append-only and let the board filter it; it stays plain C# with a seeded `Random`.
- Draw destinations from the same seeded `RouteRandom`, one ahead, instead of a fixed count. `deliveries`, `averageSpeed`, `pathFactor` and `marginSeconds` leave `DeliveryTuning`; remove them rather than keep unused values.
- Make the star rule take its thresholds as a parameter so it stays testable without Unity.
- The old route scene (`RouteRun`) keeps its own win rule and is not part of shifts.
- The grill prototype uses copies of `DeliveryTuning` and `KitchenTuning`. If its playtest has not happened yet, keep it working; if it has a verdict, it can break.

---

## Out of Scope

- City select, saved stars, several shifts (story 019).
- Orders that expire, tips, angry customers, combos.
- Endless mode and leaderboards.
- Final star numbers for every shift (story 032).

---

## Files

*Expected, to confirm while building:*
- PizzaCoop/Assets/Scripts/City/DeliveryRun.cs, DeliveryTuning.cs, Customer.cs
- PizzaCoop/Assets/Scripts/Kitchen/Orders.cs, KitchenTuning.cs, Kitchen.cs
- PizzaCoop/Assets/Scripts/Players/RunStats.cs, GameRun.cs, JoinScreen.cs
- PizzaCoop/Assets/Scripts/UI/DeliveryHud.cs, OrderBoard.cs, EndScreen.cs
- PizzaCoop/Assets/Scripts/Menu/MainMenuScreen.cs (How to Play texts)
- PizzaCoop/Assets/Data/DeliveryTuning.asset, KitchenTuning.asset; JoinScreen, DeliveryHud and OrderBoard prefabs
- PizzaCoop/Assets/Tests/EditMode/RunStatsTests.cs, OrderListTests.cs (new); PlayMode/FlowTests.cs
- design/game-brief.md

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Logic + Integration + UI
**Required evidence**: the tests above, and in `production/qa/evidence/story-018-timed-shift-and-stars/`: screenshots of the HUD mid-shift, a star being earned, the board after several refills, the 0-star and the 3-star end screens. A playtest note: how many deliveries did a first-time pair and a practised pair make?

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-008-destination-marker-and-deliveries.md` (complete)
- Unlocks: 019 (levels are lists of shifts), 029, 032

## Calls beyond the design
- Shift length 300 s, 4 open orders, stars at 4 / 6 / 8 · to tune by playing · 2026-12-15
- Crashes no longer cost a star: bad driving already costs time and pizzas · 2026-12-15
- 0 stars counts as a failed shift · 2026-12-15
