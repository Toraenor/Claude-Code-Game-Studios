# Story 002: The route and its obstacles

> **Epic**: Pizza Rush 3D
> **Status**: Ready
> **Layer**: Core
> **Type**: Integration
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: [set by /dev-story when implementation begins]

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 4` — One 3D route of about 3 minutes: potholes, speed bumps, traffic, cones, oil, bends, ramps, a finish line with a deadline

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From the brief's Feature 4, Challenge and Goal & fail state, with the reference build's values:*

- [ ] One route of about 3,200 m: three 3.6 m lanes, a gravel shoulder each side and fences beyond it; bends start gentle and grow tighter toward the finish.
- [ ] Hazards are placed from a seed, so the same seed gives the same route: potholes, cone lines and slow cars from the start; speed bumps from 30% of the route; oil slicks and lane-changing cars from 40–45%; 3 full-width ramps in the last third.
- [ ] Each hazard acts on the truck: potholes and speed bumps kick the suspension (harder at speed, each axle for a bump); cones are knocked away and slow the truck a little; oil cuts grip and adds a spin; ramps launch the truck airborne, harder at speed.
- [ ] Traffic (sedan, van, tractor, each its own model) drives along lanes; hitting a car's back or side pushes and slows the truck and counts as a crash. Hitting a fence bounces the truck back and counts as a crash.
- [ ] A finish line ends the run when crossed; a 200 s deadline counts down, and reaching 0 before the finish ends the run as a loss.
- [ ] The driver's HUD shows speed, time left, and progress along the route (with the ramps marked).
- [ ] The hazards' effects show in the truck's per-step velocity change (story 001), so story 005 can pass them to the kitchen.
- [ ] Route length, deadline, hazard spacing and kicks live in a data asset.

---

## Implementation Notes

- Reference: `generate()` and `roadCollisions()` in `prototypes/pizza-rush-2/index.html` (road centre curve, hazard mix by progress, kick sizes).
- Only hazards near the truck need to be active or visible; keep the decor pooled.

---

## Out of Scope

- Story 005: what the hazards do to the kitchen, and the win check (all orders boxed at the finish).
- Feature 7 (later slice): squash and stretch, sound effects and engine pitch.

---

## Files

- PizzaCoop/Assets/Scripts/Route/RouteBuilder.cs
- PizzaCoop/Assets/Scripts/Route/Hazards/*.cs (Pothole, SpeedBump, Cone, OilSlick, Ramp)
- PizzaCoop/Assets/Scripts/Route/TrafficCar.cs
- PizzaCoop/Assets/Scripts/Route/RouteTuning.cs (ScriptableObject) + PizzaCoop/Assets/Data/RouteTuning.asset
- PizzaCoop/Assets/Scripts/UI/DriverHud.cs

---

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: waived at `qa.level: minimal` (advisory); a playtest note is welcome.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-001-truck-driving-handling.md`
- Unlocks: `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`
