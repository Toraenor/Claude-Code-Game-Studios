# Story 034: Keep the truck moving (rival gang, police)

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Logic + Integration + Visual/Feel
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-19

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **Which pressure, or which mix?** The ideas below are listed from the most direct to the most spectacular. The guess: a rival gang as the headline, with hot pizzas as the quiet rule underneath.
2. **What does getting caught cost?** Points, a stolen order, a crash that shakes the kitchen, or time stopped by the police. It must hurt, but never end the shift.
3. **In every shift, or as a city's twist?** A rival gang could belong to one city (for example New York), police to another.
4. ~~What does the cook do about it?~~ **Answered 2026-12-19: the cook throws things out of the back window at chasers.** Still open: what can be thrown (anything loose, or only ruined food), whether a throw costs the kitchen something, and how aiming works.
5. **Does stopping to deliver count as waiting?** It must not: a short stop in a customer's zone is always safe.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Something in the city pushes the driver to keep driving, instead of parking until the cook has boxed every pizza and then delivering them all in one trip.

**Why**: Parking and batching is safe twice over: no bumps wreck the kitchen, and one trip serves three customers. If it is the best strategy, the driver spends the shift waiting, and the game's core (the road shaking the kitchen) disappears. Story 018 already pushes against it: customers wait 120 s and points fall while they wait. This story adds a pressure the driver can see and react to on the road, so that driving while the cook works is both the fun choice and the right one.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM (chaser cars need simple steering on the city streets)
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

**A. Hot pizzas** (cheap, quiet, always on)
- A boxed pizza cools in the rack. Its delivery points fall with the time since it was boxed, on top of the customer's wait.
- A steam puff over the rack and a colour on the board show which boxes are getting cold.
- Batching three pizzas then costs points: the first boxed is cold by the time the last is ready.

**B. Rival pizza gang** (the user's "mafia" idea, the headline)
- A rival van drives toward one of the waiting customers. If it reaches them first, it steals the order: the order is lost, as when a customer gives up.
- The rival's target is marked: the customer's beacon gets the rival's colour stripe, and an arrow on the HUD shows the van.
- A parked truck makes the gang bolder: after a few seconds without moving, a rival van comes to ram it, which shakes the kitchen like a crash.
- The driver can block the van or get there first.

**The cook fights back** (decided 2026-12-19)
- A chaser behind the truck shows in the cook's view, through the back window.
- The cook carries something loose to the back window and throws it out; a hit slows or spins the chaser for a few seconds.
- First guess at the price: burnt or ruined food is free ammunition; throwing good ingredients costs the cook a trip to the bins. A miss lands on the road like lost food (story 033).
- It works against rival vans; against the police a hit could make things worse (a longer chase), to be decided with question 1.

**C. Police** (a twist for some cities)
- A truck stopped outside a customer's zone for too long gets a parking warden: a short countdown, then a ticket that costs points.
- Speeding past a police car starts a short chase. Being caught stops the truck for a few seconds. This pushes against reckless driving, not against waiting, so it pairs with A or B rather than replacing them.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] In a playtest, a pair that parks and batches scores clearly less than a pair that delivers as pizzas come out of the oven.
- [ ] The driver can see the threat coming on the road, with time to react, and not only by colour.
- [ ] Getting caught costs something, and the shift always goes on.
- [ ] A short stop in a customer's zone is never punished.
- [ ] Each pressure is a setting of a shift (on, off, how strong) in its tuning asset.
- [ ] The cook can throw something out of the back window at a chaser, and a hit visibly slows it.
- [ ] The cook's job stays the cook's: throwing is a short trip to the back window, never a reason to stop cooking for long.

## Implementation Notes

- The points rule of story 018 (`RunStats.DeliveryPoints`) can take the box's age as a second input for hot pizzas.
- Lost orders already exist (story 018): a stolen order can reuse `OrderList.Lose` and the "ORDER LOST!" banner with its own text.
- Rival vans can start from `TrafficCar` with a target instead of a lane loop; ramming reuses `TruckHit` and the crash rule of story 033.
- Customers already react per slot (`Customer`): a rival at their stop could get a new reaction.
- Throwing reuses the back-window exit of story 033 (`LostFood`, `KitchenPhysicsTuning.windowCentre`), with a new "Throw" action in `Kitchen.Plan` when the cook stands at the window holding something.

## Out of Scope

- Weapons, damage to the truck, game over by arrest.
- Online play rules for the chasers (story 015 decides who simulates them).

## Test Evidence

**Story Type**: Logic + Integration + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-034-keep-the-truck-moving/` and a playtest note comparing a parking pair with a driving pair. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-018-timed-shift-and-stars.md` (customers, expiry, points), `production/epics/pizza-rush-3d/story-033-lost-food-out-of-the-back-window.md` (the back window, the crash rule)
- Unlocks: a twist for cities (with story 019's level data)

## Calls beyond the design
- User, 2026-12-19: the cook throws things out of the back window at chasers
