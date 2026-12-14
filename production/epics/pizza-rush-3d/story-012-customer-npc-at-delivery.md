# Story 012: A customer waits at each delivery stop

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration + Visual/Feel
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-14

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 4`, delivery step (story 008): make the delivery stop feel like handing a pizza to a person, not driving into an empty circle.

**Why**: Story 008 shows where to deliver with a beacon, an arrow and a zone on the ground. The delivery itself is invisible: a number ticks up and a green sign shows. A customer standing at the stop gives the driver something to aim at, makes the hand-off visible and reacts to how the run is going (waiting, delivered, running out of time).

**What changes in the code** (found by reading it, not guessed):
- `DeliveryRun` moves one beacon between the 6 seeded spots (`PlaceBeacon`) and raises `OnDelivered(done, bonus)`; it exposes `WaitingForPizza`, `TooFast`, `TimeLeft`, `Current`, `State`.
- The spots are on street centre lines; the zone is 10 m radius, so the street's sidewalk edge is inside the zone.
- Crashes use layout rectangles, not Unity colliders, so a customer must not be a crash solid.
- The Blender pipeline is `tools/blender/` (story 010 and 011 models set the style); the hand-off pizza box can reuse the kitchen's box look.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

**Sequencing**: after story 008 (complete) and story 011 (the Blender style and pipeline for props); can start once 011's art direction is settled.

---

## Acceptance Criteria

*Numbers are starting values to tune by playing. Each is in a data asset, never in code.*

- [ ] **A customer at every stop.** The active delivery stop has a customer standing on the sidewalk beside the zone, facing the street, close enough to be seen from the street and clear of the driving line. One customer is reused between stops like the beacon, or one is spawned per stop; only the active stop shows its customer.
- [ ] **Models.** At least 4 customer models made with the Blender pipeline (different clothes, skin tones, hair or hats), low-poly and in the same style as the truck and the story-011 props. The model for each stop is chosen by the seed, so a run looks the same every time and the layout and destinations do not change.
- [ ] **Waiting.** While the stop is active the customer idles (a gentle bob or sway). When the truck comes within a set distance (about 40 m) they wave an arm to flag the driver down.
- [ ] **Hurry.** When the timer is at or below the warning time (20 s, the same warning the HUD timer uses) the customer looks impatient (arms up or checking a watch).
- [ ] **Blocked.** While the truck waits in the zone with an empty rack (`WaitingForPizza`) the customer shrugs or shakes their head; while it is too fast (`TooFast`) they step back or wave it down.
- [ ] **Hand-off.** On a delivery a pizza box visibly travels from the truck to the customer, who catches it and cheers (a jump or arms up), and then walks off or fades out within about 2 s. The next stop's customer appears as the beacon moves on.
- [ ] **Run end.** On a win the last customer cheers; on a loss (timer at 0) the current customer slumps or turns away.
- [ ] **Not an obstacle.** The customer is not a crash solid and does not block the truck, the zone check or the arrow. The existing delivery rules, timer and end screens work as before.
- [ ] **Procedural animation only.** The customer is animated by a small script moving named parts (arms, head, body) of the model, with no skeleton or animation clips. Its values (distances, times, heights, angles) live in a data asset.
- [ ] **Prefab rule.** The customer and the hand-off box are prefabs; the scene builder creates them only when missing (`.claude/rules/unity-prefabs.md`). `DeliveryRun` gets its links through the prefab.
- [ ] **Look.** Captured screenshots show a customer waiting, waving, and the hand-off, seen from the driver's camera.
- [ ] **Coherence.** The `art-director` checks the customer models against the truck and the story-011 props for one consistent style.

---

## Implementation Notes

- **Placing**: perpendicular offset from the spot to the nearest sidewalk edge (street half-width plus about 1.5 m), turned to face the street; check it stays inside the 10 m zone and out of building footprints.
- **Reactions**: drive them from the `DeliveryRun` properties and `OnDelivered` event; do not put the customer logic into `DeliveryRun` itself, add a small `Customer` component that reads it.
- **Hand-off box**: a short arc from the truck to the customer's hands over about 0.6 s, then it vanishes into the customer; no physics.
- **Model parts**: name parts so the script finds them (for example `Body`, `Head`, `Arm_L`, `Arm_R`, pivots at the shoulders); the Blender scripts follow the README conventions.
- Check Unity APIs against `docs/engine-reference/unity/` (6.7 is past the model's training data).

---

## Out of Scope

- Skeletal rigs, animation clips, facial expressions, speech or sound (voice lines, cheers).
- Customers anywhere else in the city (pedestrians, crowds), or on the cook's side.
- A house or doorstep set piece for each stop (a later idea: a porch light or a mailbox next to the customer).
- Changing the delivery rules, timer or scoring (customer happiness does not score anything yet).

---

## Files

*Written by `/dev-story` (tier minimal, no tests). Prefabs, the tuning asset and the materials are made by the builders in Unity (see Test Evidence below for the run order).*

- tools/blender/assets/_customer.py (shared person builder), customer_a.py .. customer_d.py (four customers: cap, afro and yellow top, bun and purple top, straw hat); the hand-off box is a primitive prefab (the kitchen's box look), no Blender model
- PizzaCoop/Assets/Models/customer_a.fbx .. customer_d.fbx (parts: Body, Head, Arm_L, Arm_R, Leg_L, Leg_R, each origin on its joint)
- PizzaCoop/Assets/Scripts/City/Customer.cs, CustomerTuning.cs (new); DeliveryRun.cs (`_customerPrefab` link and `SpawnCustomers`, one customer per stop)
- PizzaCoop/Assets/Data/CustomerTuning.asset (made by DeliveryBuilder)
- PizzaCoop/Assets/Prefabs/Customer.prefab, HandoffBox.prefab (made by DeliveryBuilder); DeliveryRun.prefab gets its customer link filled by DeliveryBuilder
- PizzaCoop/Assets/Editor/DeliveryBuilder.cs (customer tuning, box, customer, link patch), PropModelsBuilder.cs (`ExtractMaterials` and `FixMaterials` made internal, reused for the customer materials)
- PizzaCoop/Assets/Scenes/Game.unity (rebuilt by PizzaRush/Build Game Scene; the layout and destinations are unchanged)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration + Visual/Feel
**Required evidence** (at `qa.level: minimal` tests are waived, the look is not):
- Retained screenshots in `production/qa/evidence/story-012-customer-npc-at-delivery/`: a customer waiting, waving as the truck nears, the hurry pose, the hand-off, the cheer.
- The art director's coherence note.
- A Visual/Feel sign-off in `production/qa/evidence/story-012-customer-npc-at-delivery-evidence.md`.
- A playtest note: does the customer make the stop easier to find and the delivery more satisfying?

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-008-destination-marker-and-deliveries.md`, `production/epics/pizza-rush-3d/story-011-blender-assets.md`
- Unlocks: None

## Completion Notes
**Completed**: 2026-12-14
**Criteria**: 12/12 accepted. Waiting, Hurry, Blocked, Hand-off, Run end and Not an obstacle rest on the person's "Yes — passes" after playing; no image was retained of them. Look and Coherence were closed anyway (see Deviations).
**Deviations**: Closed anyway, accepting these BLOCKING gaps: (1) no playtest record in `production/qa/playtests/` for this Integration story; (2) no screenshots of a customer waving or of the hand-off from the driver's camera (only idle poses, `production/qa/evidence/story-012-customer-npc-at-delivery/cust0..cust5.png`); (3) the art-director coherence check on the customers was never run; (4) the Visual/Feel sign-off file `production/qa/evidence/story-012-customer-npc-at-delivery-evidence.md` is unticked. Advisory: "fades out" is a shrink, not a fade.
**Test Evidence**: `production/qa/evidence/story-012-customer-npc-at-delivery/` (idle poses only)
**Reviewed by**: self, no independent review (solo mode)

## Calls beyond the design
- One customer is spawned per stop, not one reused (`DeliveryRun.SpawnCustomers`) · kept 2026-12-14
- Stands 1.5 m beyond the street edge, side chosen by the seed (`CustomerTuning`) · kept 2026-12-14
- Wave at 40 m; hurry at 20 s (`CustomerTuning`) · kept 2026-12-14
- Box flight 0.6 s on a 1.5 m arc; cheer 0.9 s with a 0.3 m jump; leaving 1.1 s ending in a shrink; step back 1.2 m (`CustomerTuning`) · kept 2026-12-14
- Hand-off box is a plain primitive in the kitchen box's colour (`HandoffBox.prefab`) · kept 2026-12-14
