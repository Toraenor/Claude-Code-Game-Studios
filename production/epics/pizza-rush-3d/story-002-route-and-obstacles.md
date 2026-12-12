# Story 002: The route and its obstacles

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-12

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

- PizzaCoop/Assets/Scripts/Route/RouteTuning.cs (created) + PizzaCoop/Assets/Data/RouteTuning.asset
- PizzaCoop/Assets/Scripts/Route/RouteRandom.cs (created)
- PizzaCoop/Assets/Scripts/Route/RouteBuilder.cs (created)
- PizzaCoop/Assets/Scripts/Route/RouteRun.cs (created)
- PizzaCoop/Assets/Scripts/Route/TrafficCar.cs (created)
- PizzaCoop/Assets/Scripts/Route/Hazards/Hazard.cs, Pothole.cs, SpeedBump.cs, Cone.cs, OilSlick.cs, Ramp.cs (created)
- PizzaCoop/Assets/Scripts/UI/DriverHud.cs (created) + PizzaCoop/Assets/Data/HudPanelSettings.asset
- PizzaCoop/Assets/Scripts/Truck/IRoadSurface.cs, StraightRoadSurface.cs, TruckTuning.cs, TruckController.cs (modified)
- PizzaCoop/Assets/Editor/RouteSceneBuilder.cs, UrpSetup.cs (created); PizzaCoop/Assets/Editor/DrivingTestSceneBuilder.cs (modified)
- PizzaCoop/Assets/Prefabs/: Route, DriverHud, Pothole, SpeedBump, Cone, OilSlick, Ramp, Sedan, Van, Tractor, Tree, Bush, HayBale (created); PizzaCoop/Assets/Materials/ (created, URP Lit)
- PizzaCoop/Assets/Scenes/RouteTest.unity (created)
- URP switch (engine-check fix): PizzaCoop/Packages/manifest.json, PizzaCoop/Assets/Settings/PizzaRushURP.asset + PizzaRushURP_Renderer.asset, PizzaCoop/ProjectSettings/GraphicsSettings.asset, QualitySettings.asset
- PizzaCoop/ProjectSettings/EditorBuildSettings.asset (RouteTest added)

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

## Completion Notes
**Completed**: 2026-12-12
**Criteria**: 8/8 passing by the person's confirmation. AC-2 (same seed, same route) and the oil effect of AC-3 were answered "not tested yet" / "not seen" during the check, then the person stated everything passes; they were not checked individually. AC-6 is also OBSERVED in the retained screenshots.
**Deviations**: Out of scope for awareness only: the URP switch (Assets/Settings/, Assets/UI Toolkit/, URPProjectSettings, GraphicsSettings, QualitySettings, manifest.json), done to fix the engine check's findings. Crashes have no on-screen feedback (the story did not ask for any). Oil slicks (dark purple on a dark road) may be hard to see.
**Test Evidence**: waived at qa.level minimal; screenshots in production/qa/evidence/story-002-route-and-obstacles/ (01-route-start.png, 02-route-after-10s.png, 03-route-start-urp.png), stamp unchanged
**Reviewed by**: self, no independent review

## Calls beyond the design
- Lane-changing cars start at 45% of the route (`RouteTuning.asset`) · kept 2026-12-12
- Cars and hazards ignore the truck while its floor is 0.6 m or higher (`RouteBuilder.cs`) · kept 2026-12-12
- Run end: the truck brakes to a stop and ignores controls; the clock starts on the first physics step, no countdown (`RouteRun.cs`) · kept 2026-12-12
- HUD words and look: "N km/h" top left, "m:ss" top right red at 30 s or less, "FINISH!" and "TIME'S UP" centred, yellow progress fill with cyan ramp marks (`DriverHud.cs`) · kept 2026-12-12
- Hazard roll thresholds (bump 0.12, oil 0.22, pothole 0.45, cone 0.64), cars 11-17 m/s, tractors 7 m/s, hazards active 220 m ahead to 40 m behind (`RouteTuning.asset`) · kept 2026-12-12
- Primitive-shape placeholder models with chosen colours: yellow bump, orange cone, dark purple oil, red finish arch (`RouteSceneBuilder.cs`) · kept 2026-12-12
- Crashes are counted but show nothing on screen (`RouteBuilder.cs`) · kept 2026-12-12
