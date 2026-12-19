# Story 034: Keep the truck moving (hot pizzas, rival gang)

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Feature
> **Type**: Logic + Integration + Visual/Feel
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-20

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Something in the city pushes the driver to keep driving, instead of parking until the cook has boxed every pizza and then delivering them all in one trip.

**Why**: Parking and batching is safe twice over: no bumps wreck the kitchen, and one trip serves three customers. If it is the best strategy, the driver spends the shift waiting, and the game's core (the road shaking the kitchen) disappears. Story 018 already pushes against it: customers wait 120 s and points fall while they wait. This story adds two pressures: hot pizzas punish boxing three and then delivering, and a rival gang the driver can see on the road races the truck to its customers and rams it when it parks.

**Answers (user, 2026-12-19)**: both hot pizzas and the rival gang; a rival who reaches a customer first steals the order, like an order that expires; a van comes to ram the truck after 6 s parked; the gang is on in today's shift, as a setting of each shift's tuning. The cook throwing things at chasers is story 035; the police are story 036.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM (rival vans steer along the city's streets)
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## Rules

*Numbers are starting values to tune by playing. Each is in `DeliveryTuning`, never in code.*

**Hot pizzas**
- A box remembers when it was boxed. It stays hot for 20 s (`hotSeconds`), then cools over 40 s (`coolingSeconds`).
- A delivery's points (story 018) are multiplied by `1 − coldLoss × cold`, where `cold` goes from 0 (hot) to 1 (cold) and `coldLoss` is 0.5: a cold pizza is worth half. Rounded to 5 as before.
- The rack hands over the oldest box of the customer's pizza first.
- A box in the rack turns from its colour toward a cold grey as it cools; the board writes COLD! instead of BOXED once a box of that order is more than half cold; the "+N" of a cold delivery says "COLD".

**Rival gang: thieves**
- From 10 s into the shift (`firstRivalSeconds`), then every 25 to 35 s (`rivalIntervalMin`/`Max`, seeded), a rival van sets off for one of the waiting customers: the one with the least time left that will still be waiting when the van gets there (wait left over `rivalStartDistance`/`rivalSpeed`), so it races the pair for the order they should deliver next, and never goes for the fresh order a theft leaves behind. If every order runs out before the trip, it goes for the one with the most wait left.
- It starts on the streets about 260 m of driving away from that customer (`rivalStartDistance`) and drives along the streets at 8 m/s (`rivalSpeed`). At most one thief at a time.
- If it reaches the customer's zone before the order is delivered, it steals it: the order is lost exactly as when it expires (−30 points, the customer walks off, a new customer appears, a box made for it stays in the rack), with "ORDER STOLEN!" instead of "ORDER LOST!".
- If the order is delivered, expires, or the shift ends first, the thief gives up and leaves.
- The rival van is a traffic car: the truck can block it or knock it aside, which costs both a crash.

**Rival gang: rammers**
- A truck slower than 1.5 m/s (`parkedSpeed`) for 6 s (`parkedSeconds`) outside every customer's zone draws a rammer: a van that starts about 70 m away (`rammerStartDistance`) and drives at the truck at 15 m/s (`rammerSpeed`). At most one rammer at a time.
- If the truck has moved off by more than 20 m (`rammerGiveUpDistance`) from where it parked, the rammer gives up and leaves. If it reaches the truck, it hits it like any car: a crash that shakes the kitchen (story 033's rule).
- Standing in a customer's zone never counts as parked.

**Seeing it coming**
- A rival van is painted in the gang's colour (`rivalColor`) and has its own HUD arrow with the word RIVAL and its distance, so it is not told by colour alone.
- When a thief sets off: "RIVAL AFTER A!" (the customer's letter), the target customer's arrow pill shows "!" and the board row says RIVAL!.
- When a rammer sets off: "RIVALS! DON'T PARK!".
- The gang is a setting of the shift (`rivalsOn`); with it off, nothing of the gang appears.

## Acceptance Criteria

- [x] A box cools: a delivery of a box older than `hotSeconds` earns fewer points, a fully cold one half; the board, the box and the "+N" show it.
- [x] The rack hands over the oldest matching box.
- [x] A thief sets off on schedule for the order with the least time left that outlasts its trip, drives along the streets, and steals the order if it gets there first ("ORDER STOLEN!", −30, new customer).
- [x] Delivering first, or the order expiring, makes the thief give up.
- [x] A truck parked 6 s outside every customer's zone draws a rammer that crashes into it; driving off makes it give up; a stop in a customer's zone never draws one.
- [x] Rival vans are traffic cars: the truck can hit them and they get knocked aside.
- [x] The driver sees each van coming (HUD arrow with RIVAL, banner), not only by colour.
- [x] With `rivalsOn` off, no van appears.
- [x] Tests pass: edit-mode for the cooling formula and the street routes; play-mode for a steal, a thief giving up, a rammer, and a cold delivery. The existing suites still pass.
- [x] Screenshots: a rival on its way, a stolen order, a rammer, a cold box on the board.
- [x] Playtest note: does a pair that parks and batches score clearly less than a pair that keeps driving?

## Implementation Notes

- The points rule of story 018 (`RunStats.DeliveryPoints`) gets a cooling factor from the box's age.
- Lost orders exist (story 018): a stolen order reuses `OrderList.Lose`.
- Rival vans are `TrafficCar`s on an open street path (a new `ICarRail`), added to and removed from `CityBuilder`'s cars so the existing crash code handles them.
- Routes follow the street grid: along one street to the crossing with the target's street, then along it.

## Out of Scope

- The cook throwing things at chasers (story 035), the police (story 036).
- Weapons, damage to the truck.
- Online play rules for the chasers (story 015 decides who simulates them).

## Test Evidence

**Story Type**: Logic + Integration + Visual/Feel
**Required evidence**: the tests above, and screenshots in `production/qa/evidence/story-034-keep-the-truck-moving/`. A playtest note comparing a parking pair with a driving pair.

**Status**: tests pass (2026-12-19): edit-mode 98/98 after the thief retarget (`StreetGridTests`, `RivalGangTests` for whom a thief goes after, the cooling cases in `RunStatsTests`, the tuning check), play-mode 45/45 with the 3 screenshot tests skipped in batch mode (`RivalTests`: a steal, a thief giving up on a delivery and on an expiry, a rammer crashing, a rammer giving up, no rammer in a customer's zone, the gang off, a cold delivery from the oldest box with its grey tint). `RivalTests.Screenshots` run in a window: 8 pictures in `production/qa/evidence/story-034-keep-the-truck-moving/`, all looked at. Playtest by the user, 2026-12-20: a pair that parks and batches scores clearly less.

**Code review** (unity-specialist, 2026-12-19, at the user's request): nothing blocking. Fixed: the rival arrows got a layer of their own (no reordering every frame); `Recipe.Matches` no longer allocates; a box is tinted only once it cools, and only when its shade moves a step; the thief's start slack and the "more than half cold" threshold moved into `DeliveryTuning` (one threshold for the HUD and the board); a van at the end of its way goes in the same step; boxes cool from the start of the shift, not the countdown. Kept: the honk's volume and pitch are literals like every sound in `RunAudio`. Tests and pictures re-run after the fixes: 93/93 and 45/45.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-018-timed-shift-and-stars.md` (customers, expiry, points), `production/epics/pizza-rush-3d/story-033-lost-food-out-of-the-back-window.md` (the crash rule)
- Unlocks: story 035 (the cook throws at chasers), story 036 (police), a twist for cities (with story 019's level data)

## Calls beyond the design
- User, 2026-12-19: the cook throws things out of the back window at chasers; then split into story 035, and the police into story 036
- User, 2026-12-19: hot pizzas and the rival gang both; a rival who arrives first steals the order; a rammer after 6 s parked; on in today's shift
- A thief goes for the order with the least time left that outlasts its trip (was: the most wait left, which sent the next thief after the fresh order a theft left behind; changed at the user's call) · 2026-12-19
- The rack hands over the oldest matching box (it is the coldest) · 2026-12-19
- The play-mode test fixture turns the gang and the cooling off unless a test turns them on, so older tests that park the truck are not rammed · 2026-12-19
- The burger grill prototype keeps its old rules: gang off, cooling free (`BurgerDeliveryTuning`) · 2026-12-19
- A van that gave up or did its job drives on, and is taken off the streets at the end of its way, once 90 m from the truck, or after 20 s; it can vanish in sight when it reaches the end of its way · 2026-12-19
- A thief starts at a crossing 195-325 m of streets from its customer and at least 60 m from the truck · 2026-12-19
- A rammer comes straight along the truck's street, from whichever side has room · 2026-12-19
- A rival honks low when it sets off (the horn sound, lower) · 2026-12-19
- Seen in the pictures, to watch in the playtest: a thief's way can pass a parked truck and hit it (a crash that throws the kitchen about); the how-to card in the first 9 s can hide a rammer coming from the front; the rack sits under the cab roof, so the cook cannot see the boxes turn grey (the board's COLD! is the cue; the tint is checked by a test) · 2026-12-19
- Numbers (20 s hot, 40 s cooling, half points cold; first thief at 10 s, then every 25-35 s (raised 2026-12-19 at the user's call, so a slow driver gains nothing), 260 m away at 8 m/s, so about 32 s on the way and the first steal near 42 s: a quick first delivery just beats it; rammer 70 m away at 15 m/s, gives up at 20 m) · to tune by playing · 2026-12-19

- Every call above kept by the user, including the gang's purple colour · 2026-12-20

## Completion Notes
**Completed**: 2026-12-20
**Criteria**: 11/11 passing (the playtest confirmed by the user, 2026-12-20)
**Deviations**: advisory: the playtest has no written numbers, only the user's yes
**Test Evidence**: production/qa/evidence/story-034-keep-the-truck-moving/ (8 pictures) and its sign-off production/qa/evidence/story-034-keep-the-truck-moving-evidence.md; StreetGridTests, RivalGangTests, RunStatsTests, RivalTests (waived at qa.level minimal, written anyway)
**Reviewed by**: self, no independent review (the unity-specialist reviewed the code during the build; its six findings are fixed)
