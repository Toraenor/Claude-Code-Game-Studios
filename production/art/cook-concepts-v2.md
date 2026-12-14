# Cook character concepts, Round 2 (Story 013)

Author: art-director. Date: 2026-12-13. Status: PROPOSED, waiting for the person's pick.

**Round 2 note.** Round 1 (`production/art/cook-concepts.md`: Gnocchi dumpling, Mama Mozza grandmother, Pip skinny line cook) was rejected as too human. Direction: "try something else, it can be another thing than a human, with a look like a food." Round 1 file is untouched. Round 2 is three living foods that happen to be the cook. Sheets: `production/art/concepts/v2/` (overview: `cook-concepts-v2-overview.html`).

## Shared constraints (all three)

- Style: low-poly, flat colour, no UVs, 1 unit = 1 m, built in Blender from primitives. Height about 1.8 m so the 1.8 m by 0.5 m radius capsule collider stays valid (E and F are wider; see risks).
- Colour: no tomato red, no cream or white bodies. The kitchen is cream and the truck is tomato, so the cook uses green, violet-and-sand, or brown. The only off-white is the eye white (small).
- Not Overcooked (no tall toque, no moustache) and not Cuphead (no pie eyes, no white gloves, no ink look). Hands are coloured mitts.
- Every design has two hands, two legs, an `HandAnchor_R` socket on the right hand, and one spring part for secondary motion.
- Shared animation set: idle, waddle, reach, carry, jolt lean, stumble, airborne, oops drop (box leaves the hands), with the specific read per character below.

The three differ in silhouette on purpose: a tall comma (D), a T or umbrella (E), a sphere (F).

---

## Concept D: "Jala" the Jalapeno

**Idea**: a hot-headed jalapeno with a curly stem hat. He is always about to overheat.

**Silhouette**: a tall curved capsule (comma) with a stem on top, thin legs, noodle-thin arms. Top-down: green capsule with a brown stem dot at the front.

**Colours**: body `#4E9A3E`, shade and legs `#2F6B2E`, stem hat `#6B4F2A`, hands `#E8C03A`, shoes and mouth `#3B2A20`, sweat drop `#6EC1E4`. Eyes: `#FFF3DC` with `#2B2024` pupils.

**Comic traits**
1. Stem hat: curly stem that lags and whips on every start, stop and jolt (spring chain).
2. Hot head: sweat drops when rushed; steam puffs from both sides on a crash.
3. Comma spine: the body bends like a pepper, leans hard into corners and snaps back.

**Parts**: `Body`, `Stem` (secondary), `Head`, `Eyes`, `Mouth`, `Arm_L`/`Arm_R` (3 seg), `Hand_L`/`Hand_R`, `Leg_L`/`Leg_R`, `Foot_L`/`Foot_R`, `SweatDrop`, `HandAnchor_R`. Primitives: capsule body, cone stem, spheres.

**Animation**
- Idle: fans his face with a hand; sweats.
- Waddle: quick tippy-toe run, body sways like a reed.
- Reach: spine arcs toward the target, arm stretches, stem trails.
- Carry: box held low at the belly, spine curls back, head clear of the box.
- Jolt lean: whole body bends opposite the push, stem whips.
- Stumble: pitches forward, one leg kicks up, arms windmill.
- Airborne: body straight, stem flat back, eyes wide.
- Oops: box drops, he slaps his cheeks, steam puffs.

**Strengths**: best silhouette contrast with the kitchen, thin so it fits the aisles. **Risks**: thin shape looks small from above; keep the stem and mitts oversized.

---

## Concept E: "Shroomi" the Mushroom

**Idea**: a nervous mushroom wearing a cap that is far too big. Tiny pale body, huge scared eyes.

**Silhouette**: T or umbrella: a wide dome over a short stem on thin legs. Top-down: a large violet disc with mustard spots; mitts and shoes stick out past the rim.

**Colours**: cap `#7C5C9E`, gills and shade `#5A3E73`, spots and mitts `#E3A72F`, stem and limbs `#D9B98C` (sand, not cream), shoes `#3E2A55`, spore puff `#9B7FBF`.

**Comic traits**
1. Heavy cap: a wobbly umbrella that lags and tips on every turn (spring).
2. Spore puffs: bursts of purple dust on bumps, landings and sneezes.
3. Wide-eyed stem: small pale body, huge scared eyes, mouth shapes O at every hazard.

**Parts**: `Body` (stem), `Cap` (secondary, spring), `CapSpots`, `Eyes`, `Mouth`, `Arm_L`/`Arm_R` (2 seg), `Hand_L`/`Hand_R`, `Leg_L`/`Leg_R`, `Foot_L`/`Foot_R`, `SporeEmitter`, `HandAnchor_R`. Primitives: hemisphere cap, cylinder stem.

**Animation**
- Idle: sways like a spore on the wind, sneezes now and then.
- Waddle: fast tiny steps, cap rocks side to side.
- Reach: stands on tiptoe, cap tips back.
- Carry: box at the stem, cap tipped back like a roof.
- Jolt lean: stem bends, cap lags and swings the other way.
- Stumble: cap spins off axis, spore burst.
- Airborne: cap flips inside out upward like an umbrella.
- Oops: cap drops over the eyes.

**Strengths**: funniest face and the best secondary motion. **Risks**: cap diameter about 1.4 m hides the body and the box from above, and may clip walls; needs the cap collider decided by technical-artist (likely keep the 0.5 m capsule and let the cap overlap). Tip the cap back so the face shows.

---

## Concept F: "Polpo" the Meatball

**Idea**: a plump meatball with noodle arms and spaghetti hair. A food that calmly cooks other food.

**Silhouette**: a sphere on stubby legs with a small basil leaf and noodle crest. Top-down: a brown disc with a green leaf, teal mitts to the sides, shoe toes in front.

**Colours**: body `#8A5233`, highlight `#A86B45`, basil leaf `#4F9A3E`, noodle hair and arms `#E6B84A`, oven mitts `#2E7D8C`, shoes `#2E4A5A`, herb flecks `#4F7A3A`, tongue `#E58FA0`.

**Comic traits**
1. Basil leaf and noodle hair: a wobbly crest that flops over the eyes on a stop.
2. Eyebrow drama: huge brows swing from calm to panic, telling the player a hazard is near.
3. Ball physics: rolls and bounces on stumble and landing; squashes flat, then pops back.

**Parts**: `Body` (sphere), `Basil` (secondary), `NoodleHair` (3 seg), `Brow_L`/`Brow_R`, `Eyes`, `Mouth`, `Arm_L`/`Arm_R` (4 to 6 seg noodle), `Mitt_L`/`Mitt_R`, `Leg_L`/`Leg_R`, `Foot_L`/`Foot_R`, `HandAnchor_R`. Primitives: sphere, capsules.

**Animation**
- Idle: bounces slightly and sweats.
- Waddle: hop-roll, the body bobs and squashes with each step.
- Reach: noodle arm stretches 1.5 to 2 times.
- Carry: noodle arms hug the box, which rests on the belly.
- Jolt lean: ball tilts and slides, crest flops.
- Stumble: trips, then rolls forward like a ball; arms flail.
- Airborne: stretches tall, noodles streaming down.
- Oops: box bounces off the belly and falls; he stares at it.

**Strengths**: simplest build, clearest read at small size, strongest fit with crash chaos (a ball that rolls). Brown sits between the cream kitchen and the red truck without matching either. **Risks**: closest to a plain blob; the brows, crest and mitts carry the personality, so keep them large. The belly can hide a low box, so the hand anchor is on the side mitt.

---

## Comparison

| | D Jala | E Shroomi | F Polpo |
|---|---|---|---|
| Silhouette | tall comma | T / umbrella | sphere |
| Top-down read | capsule, stem dot | huge disc (risk) | disc with leaf |
| Build effort | medium | medium (cap spring) | low |
| Funniest asset | stem hat, steam | cap, spores | brows, rolling |
| Main risk | looks small | cap hides body | plain blob |

## Recommendation

**F, Polpo the Meatball.** It is the cheapest to build, reads best from the chase camera, and the stumble (rolling like a ball) pays off the crash-chaos pillar directly. Runner-up D for silhouette contrast. E is the funniest on paper, but the cap hides the body and the box from above; pick it only if the cap fix (tip back, cap collider) is accepted.

Next: the person picks one. Then Blender block-out and a silhouette check (story 013 step two).
