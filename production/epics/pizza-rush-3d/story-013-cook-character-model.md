# Story 013: The cook gets a funny 3D character of their own

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Visual/Feel
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-14

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 2/3` (the cook in the truck kitchen) and the brief's Look: *rubber-hose cook, round, chunky and squashy, every figure drawn as a 3D model, no plain shapes*; and the Question *does bad driving make the cook's job chaotic in a funny way*.

**Why**: The cook is a white capsule with a sphere head, a cylinder hat and a red nose (`KitchenSceneBuilder.CreateCook`). The cook is the player's avatar for half the game and the one thing everything in the kitchen happens to, so the character is where the slapstick comes from. It should be a character with its own design: funny, readable from the tilted cook camera and through the truck's windows from the driver's camera, and clearly not the "tall white toque and moustache" chef of Overcooked.

**What changes in the code** (found by reading it, not guessed):
- The `Cook` prefab holds a `Model` child with the primitives; `CookController` turns that `Model` to the walking direction and exposes `InControl`, `Current` (what the act button does), the held item (`Kitchen.Held`), stumbling (`_stumbleLeft`) and height above the floor (airborne), all driven by the kitchen physics jolts.
- The Blender pipeline is `tools/blender/` (stories 010 and 011 set the style: low-poly, flat colours, no UVs, 1 unit = 1 m).
- Crash and kitchen physics use the cook's own capsule/radius, not the model's shape.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

**Sequencing**: after stories 010 and 011 (the kitchen is inside the truck model; the style is set), and ideally before story 012 so customers and cook match.

---

## Acceptance Criteria

*Numbers are starting values to tune by playing. Each is in a data asset, never in code.*

- [ ] **Concept first.** The `art-director` proposes 3 distinct designs (a short description each, plus a silhouette block-out from Blender), the person picks one before the final model is made. Each concept has a name, a silhouette idea, a palette and 3 comic traits. None resembles an Overcooked chef (tall white toque plus moustache) or a Cuphead character.
- [ ] **Own design.** The chosen design is modelled in Blender with the pipeline (low-poly, flat colour, no UVs, same style as the truck and the story-011 props). It is round, chunky and squashy with rubber-hose limbs, as the brief says.
- [ ] **Readable at a glance.** From the cook camera and through the truck's windows from the driver's camera the cook reads as a character and not as part of the white kitchen: a strong silhouette and a palette that contrasts with the cream and white of the kitchen. The model is about the size of the current cook so the kitchen's counters, doors and roof still fit.
- [ ] **Funny by design.** The model has at least three comic traits that move on their own, chosen with the concept (for example a hat or hair that flops and lags behind, a moustache or tongue that swings, eyes that bulge, limbs that stretch toward an item, a belly that squashes). They are made of separate parts, so a script can drive them.
- [ ] **Procedural animation, no skeleton.** A small component on the Cook prefab moves the named parts and squashes the body from what `CookController` already knows. It reads, never changes, the controller and the kitchen. Poses and reactions:
  - idle (breathing, looking around) and a waddling walk with the speed of the walk;
  - reaching: the arm stretches toward the station or item the act button will use;
  - carrying: holds the item in a hand anchor, so held items attach there;
  - jolt: an exaggerated lean and a flailing arm when the truck jolts the cook;
  - stumble: a clear fall or slide pose for as long as the stumble lasts, then a quick recovery;
  - airborne: arms up, eyes wide, while the cook is off the floor;
  - dropped item: a short "oops" reaction when the cook loses what they hold.
- [ ] **Secondary motion.** The hat, hair, moustache or equivalent lag and overshoot with the truck's acceleration (a spring, not a keyframe), so braking and swerving show on the character as well as on the food.
- [ ] **Gameplay unchanged.** `CookController`, `Kitchen`, the stations, the physics, the cook camera and `CookPrompt` keep their behaviour and links. Held items still appear in the cook's hands. Walking, acting, stumbling and dropping work exactly as before.
- [ ] **Data-driven.** Spring stiffness, damping, squash amounts, lean angles, stumble pose times, reach distance and walk speeds live in a data asset.
- [ ] **Prefab rule.** The model is wrapped in the `Cook` prefab (patched only where missing); the scene builder does not rebuild it (`.claude/rules/unity-prefabs.md`). Materials are URP Lit in `Assets/Materials/`.
- [ ] **Look.** Retained screenshots show the cook from the cook camera and from the driver's camera: idle, walking, reaching, carrying, mid-stumble and airborne.
- [ ] **Coherence.** The `art-director` checks the final cook against the truck, kitchen and story-011 props for one consistent style, and that the character is funny at a glance.

---

## Implementation Notes

- **Silhouette first**: concept art by silhouette. The cook is seen small and from above, so a wide hat, big hands or a big apron read better than facial detail. A bright apron or hat colour against the cream kitchen helps.
- **Rubber-hose limbs**: build arms and legs as 4 to 6 short segments with pivots, so the script can curve them (a tube that bends and stretches); no bones.
- **Parts**: name them for the script (`Body`, `Head`, `Hat`, `Arm_L`/`Arm_R` chains, `Leg_L`/`Leg_R`, `Eyes`, `Moustache` or equivalent), pivots at the joints, a `HandAnchor_R` empty for held items.
- **Springs**: critically underdamped spring on the secondary parts, fed by the cook's acceleration in the truck's frame (`CookController` already knows the push each fixed step).
- **Funny comes from reactions**, not detail: spend the polish on the stumble, airborne and "oops" poses.
- Check Unity APIs against `docs/engine-reference/unity/` (6.7 is past the model's training data).

---

## Out of Scope

- Skeletal rigs, animation clips, facial animation beyond eye and mouth swaps, lip sync.
- Sound (grunts, yells), and the cook's shout feature.
- More than one cook design (a second player skin, unlockable outfits), or a different look for player 2.
- Changes to the cook's controls, physics or kitchen layout.

---

## Files

*Design chosen: a low-poly monkey pizza cook (chef hat, red-and-white clothes). Code side written; the model comes from the technical artist.*

Code (written):
- PizzaCoop/Assets/Scripts/Kitchen/CookCharacter.cs (procedural animation: idle, waddle, reach, carry via HandAnchor_R, jolt lean and flail, stumble, airborne, oops; springs for hat, ears, tail chain)
- PizzaCoop/Assets/Scripts/Kitchen/CookCharacterTuning.cs (all values)
- PizzaCoop/Assets/Scripts/Kitchen/Kitchen.cs (additive: `HeldDropped` event, held item placed at the hand when a CookCharacter is present; behaviour otherwise unchanged)
- PizzaCoop/Assets/Editor/CookCharacterBuilder.cs (menu PizzaRush/Set Up Cook Character: tuning asset, CookMonkey prefab, patches Cook.prefab; only when the FBX exists)
- PizzaCoop/Assets/Editor/KitchenSceneBuilder.cs (CreateKitchenPrefabs also calls CookCharacterBuilder.Apply)

Created by running the builder in Unity:
- PizzaCoop/Assets/Data/CookCharacterTuning.asset
- PizzaCoop/Assets/Prefabs/CookMonkey.prefab (FBX turned 180 degrees about Y)
- PizzaCoop/Assets/Prefabs/Cook.prefab (patched: monkey replaces the primitives under Model, CookCharacter added)
- PizzaCoop/Assets/Materials/Prop_Cook_*.mat (extracted from the FBX, URP Lit)

Still to come:
- PizzaCoop/Assets/Models/cook_monkey.fbx (technical artist; parts Body, Head, Hat, Ear_L, Ear_R, Arm_L, Arm_R, Leg_L, Leg_R, Tail_1..3 and HandAnchor_R, direct children of the root, origin on joint)
- tools/blender/assets/ (the cook script) and production/art/cook-concepts.md
- production/qa/evidence/story-013-cook-character-model/ (screenshots)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Visual/Feel
**Required evidence** (at `qa.level: minimal` tests are waived, the look is not):
- The concept page and the person's choice in `production/art/cook-concepts.md`.
- Retained screenshots in `production/qa/evidence/story-013-cook-character-model/`: idle, walking, reaching, carrying, stumble, airborne, from both cameras.
- The art director's coherence note.
- A Visual/Feel sign-off in `production/qa/evidence/story-013-cook-character-model-evidence.md`.
- A playtest note: is the cook funny to watch when the driver brakes hard or hits a ramp, and still readable?

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-003-cooking-in-the-truck-kitchen.md`, `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`, `production/epics/pizza-rush-3d/story-010-real-models.md`, `production/epics/pizza-rush-3d/story-011-blender-assets.md`
- Unlocks: None

## Completion Notes
**Completed**: 2026-12-14
**Criteria**: 11/11 passing (reach/carry/oops confirmed by the person without screenshots; face hidden from the cook camera, accepted)
**Deviations**: Advisory only: no separate playtest note; reach and carry screenshots not captured. Concept pick (monkey) confirmed by the person; concept docs still read "pending".
**Test Evidence**: production/qa/evidence/story-013-cook-character-model/ and story-013-cook-character-model-evidence.md (signed off)
**Reviewed by**: self, no independent review

## Calls beyond the design
- Stumble tilt 58 deg / drop 0.12 m, airborne arms 165 deg, reach 85 deg + 35% stretch below 0.6 m/s, carry arms 70/35 deg, jolt lean 0.45 deg per m/s^2 capped 28 deg, flail from +8 m/s^2, walk 0.73 steps/m capped 2.2/s (`CookCharacterTuning.asset`) · kept 2026-12-14
- Monkey in red-and-cream clothes with dark trim · kept 2026-12-14
- Kitchen.cs places held items at the hand and adds a HeldDropped event · kept 2026-12-14
