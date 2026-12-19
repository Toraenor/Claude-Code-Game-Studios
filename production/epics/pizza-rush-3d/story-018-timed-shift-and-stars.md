# Story 018: Timed shift, customers who wait, stars by points

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic + Integration + UI
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-20

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: A run becomes a shift: a fixed clock, customers who keep ordering, and 1 to 3 stars for the points the team scores. Every order belongs to a real customer waiting at a stop, and a customer who waits too long leaves. It is the first thing the expansion needs, because every city and every shift is scored this way.

**Why**: Today a run ends after 6 deliveries and the only question is "did we make it?". With a fixed clock and customers who keep coming, a good team does more, so there is always a score to beat. Tying each order to a customer makes the board mean something to the driver (whom do we serve next?) and gives the cook a reason to hurry (that customer is getting impatient).

**History**: built first (2026-12-15) with one destination at a time, any boxed pizza deliverable, 4 open orders that never expire and stars at 4 / 6 / 8 deliveries. The user changed the rules on 2026-12-19: orders are tied to customers, several customers wait at once, orders expire, and stars come from points.

**What changes in the code** (found by reading it):
- `DeliveryRun` has one active destination and one beacon; `TryDeliverFromRack` hands over the last box whatever it is.
- `OrderList` keeps a status per order, set by boxing, spilling and throwing away; boxes point at an order by index.
- `RunStats.StarsFor` counts deliveries.
- `DeliveryHud` has one arrow and a "NEXT" hint; `OrderBoard` numbers its rows; `Customer` follows `OnDelivered` stop numbers.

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

**Clock**
- [x] **Fixed clock.** A shift lasts 300 s (`shiftSeconds`). Deliveries add no time. When the clock reaches 0 the shift ends at once; a delivery made on the last step still counts.
- [x] **Clock warning.** The warning shows from 20 s; the last 10 s tick audibly.

**Customers and orders**
- [x] **Three customers wait at once** (`openOrders` = 3), each at their own stop in the city with one pizza ordered. The board shows exactly their 3 orders, one row per customer.
- [x] **Telling them apart.** Each customer has a letter and a colour: A pink, B teal, C orange (`customerColors`, `customerLetters`). Their beacon's beam has that colour; their HUD arrow and their board row show the letter, so it does not rely on colour alone.
- [x] **The driver chooses** whom to serve. In a customer's zone, slower than `slowSpeed`, the rack hands over a box with that customer's pizza, from whichever slot it stands in.
- [x] **Wrong pizza.** In a customer's zone with only other pizzas in the rack, nothing is handed over: the driver sees "NOT THEIR PIZZA!" and the customer shrugs. With an empty rack it stays "NO PIZZA IN THE RACK!".
- [x] **Ready arrows.** The arrow of a customer whose pizza stands boxed in the rack is full and bright; the others are faded. There is no "NEXT" hint any more.
- [x] **Boxes follow the pizza, not the order.** A box counts for any open order of the same pizza. The board shows an order BOXED when a box of its pizza is in the rack or the cook's hands, FLOOR! when it lies on the floor, TO DO otherwise.
- [x] **New customers.** After a delivery or an expiry a new customer appears with a new order, at a stop at least `minLegDistance` from the truck and `minCustomerGap` from the other customers. At most 2 of the 3 orders are the same pizza. The same seed and the same play give the same game.
- [x] **Customers are reused**, so a long shift does not keep adding objects to the scene.

**Expiry**
- [x] **A customer waits 120 s** (`patienceSeconds`) from the moment their order appears. Their board row has a bar that shrinks with the wait; their beacon blinks in the last 20 s (`blinkSeconds`, steady with reduced effects).
- [x] **When the wait runs out** the order is lost: "ORDER LOST!", the customer walks off, a new customer appears elsewhere.
- [x] **A pizza boxed for a lost order stays in the rack** and serves any customer who ordered the same pizza.

**Points and stars**
- [x] **Points per delivery**: `points = minPoints + (maxPoints − minPoints) × (wait left ÷ patienceSeconds)`, rounded to the nearest 5. With 100 and 40: 100 at once, 70 after 60 s, 40 in the last second.
- [x] **A lost order costs `lostOrderPoints`** (30). The score never goes below 0.
- [x] **Stars by points**: 300, 450 and 600 points give 1, 2 and 3 stars (`starPoints`, three rising numbers, per level). Crashes, drops and top speed stay on the end screen as statistics and give no star.
- [x] **Win or fail.** With 1 star or more the end screen shows the win look; with 0 stars, the "time's up" look. Both show the points, the deliveries, the lost orders and how many points the next star needed.

**Screens and texts**
- [x] **Driver's HUD.** The score chip shows the points and three star marks with their targets. Each delivery pops "+N" and each lost order "−N". Earning a star gives a short celebration (star swells, sound) that hides nothing the driver needs.
- [x] **Order board.** One row per customer: letter, pizza, toppings, state (TO DO, BOXED, FLOOR!, NEW!) and the wait bar. A new order is visibly new for about 1 s. The board also shows the score and the time left.
- [x] **Texts.** The join screen, the How to Play cards and the in-run hint say to follow the arrows to the customers' beacons, and none promises a fixed number of pizzas.
- [x] **Brief updated.** The "Goal & fail state" section of `design/game-brief.md` describes the shift, the customers, expiry and points.

**Checks**
- [x] **Tests pass.** Edit-mode: the points formula (at once, half way, last second, rounding), star thresholds (below, on and above each), the lost-order penalty never going below 0, open orders always 3, the same-recipe limit, same seed gives same orders, box matching by pizza (a spare box covers a new order of the same pizza). Play-mode: a shift with a short clock delivers to a chosen customer, refuses the wrong pizza, expires an order, scores and ends. The existing suites still pass.
- [x] **Look.** Screenshots of the HUD with three arrows, a wrong-pizza stop, an order about to expire, the board, and both end screens.

---

## Implementation Notes

- **Where the numbers come from**: the old stars asked for 4 / 6 / 8 deliveries in 300 s. A delivery made in about a minute is worth about 75 points, so 300 / 450 / 600 ask for about the same. A customer waits 120 s: with 3 waiting and a delivery every 40 to 60 s, the third one waits about 2 deliveries, so a team that dawdles or detours loses one. Check them by playing before anything else is tuned.
- `OrderList` stays plain C# with a seeded `Random`. Order states BOXED and FLOOR! are worked out from where the boxes are (the kitchen tells it after every change), so throwing away, spilling or a lost order never leaves a stale state.
- The points rule and the star rule take their numbers as parameters so they stay testable without Unity.
- The old route scene (`RouteRun`) keeps its own win rule and is not part of shifts.
- The grill prototype uses copies of `DeliveryTuning` and `KitchenTuning`: keep it working.

---

## Out of Scope

- City select, saved stars, several shifts (story 019).
- Tips, angry customers, combos, a different wait per customer.
- Endless mode and leaderboards.
- Final numbers for every shift (story 032).

---

## Files

- PizzaCoop/Assets/Scripts/City/DeliveryRun.cs, DeliveryTuning.cs, Customer.cs
- PizzaCoop/Assets/Scripts/Kitchen/Orders.cs, KitchenTuning.cs, Kitchen.cs
- PizzaCoop/Assets/Scripts/Players/RunStats.cs, GameRun.cs, JoinScreen.cs
- PizzaCoop/Assets/Scripts/UI/DeliveryHud.cs, OrderBoard.cs, EndScreen.cs
- PizzaCoop/Assets/Scripts/Audio/RunAudio.cs
- PizzaCoop/Assets/Scripts/Menu/MainMenuScreen.cs (How to Play texts)
- PizzaCoop/Assets/Data/DeliveryTuning.asset, KitchenTuning.asset; JoinScreen, DeliveryHud and OrderBoard prefabs; the grill prototype's tuning copies
- PizzaCoop/Assets/Tests/EditMode/RunStatsTests.cs, OrderListTests.cs; PlayMode/ShiftTests.cs, RunFixture.cs
- design/game-brief.md, design/ux/alpha-player-flow.md

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Logic + Integration + UI
**Required evidence**: the tests above, and in `production/qa/evidence/story-018-timed-shift-and-stars/`: screenshots of the HUD mid-shift with three arrows, a wrong pizza, an order about to expire, the board, a star being earned, the 0-star and the 3-star end screens. A playtest note.

**Status**: tests pass 2026-12-19: edit-mode 65/65 (`RunStatsTests`, `OrderListTests`), play-mode 36/36 (`ShiftTests` 10, screenshot runs windowed). 12 screenshots in the evidence folder (01 to 11); the 2026-12-15 pictures of the old rules were removed. Playtest note missing.

**Playtest**: not done yet. To note: points scored by a first-time pair and by a practised pair; whether 300 / 450 / 600 and the 120 s wait feel right; whether the driver understands which customer is ready.

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-008-destination-marker-and-deliveries.md` (complete)
- Unlocks: 019 (levels are lists of shifts), 029, 032

## Calls beyond the design
- Shift length 300 s · to tune by playing · 2026-12-15
- Crashes no longer cost a star: bad driving already costs time and pizzas · 2026-12-15
- 0 stars counts as a failed shift · 2026-12-15
- "ON THE FLOOR" became "FLOOR!": it ran over the pizza's name on the split-screen board · 2026-12-15
- Stars are drawn as five-pointed stars; the old shape read as a flower at HUD size · 2026-12-15
- The banners sit right under the score chip, which they used to overlap · 2026-12-15
- User, 2026-12-19: an order belongs to a customer; 3 customers wait at once and the driver chooses; with only wrong pizzas in the rack the customer waits; orders expire after 120 s; a box made for a lost order stays in the rack; stars come from points that fall with the wait, set per level, and a lost order costs points
- Points 100 down to 40, lost order −30, stars at 300 / 450 / 600, rounded to 5 · to tune by playing · 2026-12-19
- New customers keep at least `minLegDistance` from the truck, so a stop is never a free hop; the truck's position makes the stops depend on how the team drives, so "same seed, same game" holds for the same play only · 2026-12-19
- The clock and the first customers' waits start when the countdown ends (the first physics step of the run), not when the scene loads · 2026-12-19
- A lost order can take a star back: stars follow the score at every moment · 2026-12-19
- 6 customers are spawned for the shift; should every one be busy (waiting, cheering, walking off), one more is spawned instead of leaving a stop empty · 2026-12-19
- With the stops in the same direction, the arrows and their distance pills overlap at the screen's edge (picture 11), and an arrow at the left edge can slip behind the Rush panel (picture 04). Watch it in the playtest · 2026-12-19

- Every call above kept by the user · 2026-12-20

## Completion Notes
**Completed**: 2026-12-20
**Criteria**: 23/23 passing (behaviour confirmed by the user's play, 2026-12-20)
**Deviations**: advisory: the playtest note's numbers (points of a first-time and a practised pair) were not written down; the arrows and distance pills overlap when stops lie the same way, and an arrow can slip behind the Rush panel (pictures 04 and 11), to watch
**Test Evidence**: production/qa/evidence/story-018-timed-shift-and-stars/ (12 pictures); tests RunStatsTests, OrderListTests, ShiftTests (waived at qa.level minimal, written anyway)
**Reviewed by**: self, no independent review
