# Cook character concepts (Story 013, step one)

Author: art-director. Date: 2026-12-13. Status: PROPOSED, waiting for the person's pick.

Inputs read: story-013 and the story-011 art review. The Blender silhouette block-outs are not made yet; they follow once a concept is picked.

## Shared constraints (all three concepts)

- Style: low-poly, flat colour, no UVs, 1 unit = 1 m, round and chunky, rubber-hose limbs in 4 to 6 segments (per story-013).
- Size: about the current cook (capsule about 1.8 m tall, 0.5 m radius). The 3 concepts differ in proportion, not in bounding box.
- Contrast: the kitchen and truck are cream and white with tomato red. The cook must not be cream, white or tomato. Reserve tomato red for the truck, so the cook never looks like part of it.
- Cool or deep body colours against the warm kitchen separate the cook at small size from the cook camera. Muted values stay inside the review's palette rule (only truck and hazards are high-chroma). The cook is the one other saturated accent, since it is the avatar.
- Required named parts for the script: `Body`, `Head`, `Arm_L`/`Arm_R` chains, `Leg_L`/`Leg_R`, `Eyes`, one secondary-motion part (hat, hair, tongue), `HandAnchor_R`.
- Not an Overcooked chef (tall white toque plus moustache) and not Cuphead (pie-cut eyes, white gloves, 1930s ink and black-dot eyes). So: no tall white toque, no white gloves, no pie eyes.

---

## Concept A: "Gnocchi"

**Idea**: a walking dumpling. Tiny head on a huge soft pear-shaped body; the dough is the character.

**Silhouette**: pear or potato. Wide low belly, small head sunk into the shoulders, a droopy sack-shaped floppy hat hanging to one side like a slack dough ball. Short bendy legs, long noodle arms that reach the floor. Reads from above as a big round blob with a tail (the hat) and two long arms.

**Colours**
- Body and apron (one piece, belly): dusty teal `#3F8F8B`
- Skin: warm peach `#F0B48A`
- Floppy hat: mustard `#E3A72F` with a darker band `#B97F1A`
- Hands, shoes: deep plum `#5B3A5E`
- Eyes: off-white `#FFF3DC` with near-black pupils `#2B2024`

**3 comic traits**
1. Floppy hat: a three-part chain that lags and swings with acceleration (spring).
2. Belly squash: the whole belly flattens and bulges on brake, bump and landing (volume-preserving squash).
3. Noodle arms: they stretch long toward the station or item and trail loose behind when the cook runs.

**Animation**
- Waddle: slow, heavy side-to-side roll of the belly, feet barely lift, hat swings counter to the body.
- Reach: one arm stretches 1.5 to 2 times its length with a rubbery overshoot, the head leans after it.
- Carry: item cradled in front of the belly (`HandAnchor_R` plus the left arm hugging it), belly pushes out.
- Stumble: face-plant then slides on the belly like a bowling ball, arms trailing; recovery pops up with a squash.
- Airborne: arms up, belly stretched tall, eyes wide, hat flies straight up.
- Oops: hat droops over the eyes for a beat.

**Strengths**: strongest "squashy" fit with the brief; huge readable mass from above. **Risks**: wide body takes more space in the kitchen aisles (keep the collision capsule as is); the belly can hide a held item, so the hand anchor sits on the side.

---

## Concept B: "Mama Mozza"

**Idea**: a grandmother cook with a towering tangle of hair and a ladle for a sceptre. Warm and bossy, with an enormous hair bun that has a life of its own.

**Silhouette**: an hourglass or bowling pin. Giant cloud of curled hair on top (the widest part, wider than the shoulders), narrow waist, wide flaring skirt-apron that swings. Spindly bendy legs. Reads from above as a big round hair circle with a skirt ring below it.

**Colours**
- Hair: lavender-grey `#B7A6C9` with a sage hairband `#8DAA7A`
- Apron skirt: plum `#7A3E6B`
- Blouse and sleeves: mustard `#E3A72F`
- Skin: rosy tan `#E0A07C`, cheeks `#D9776B`
- Shoes: dark teal `#2F5E5B`

**3 comic traits**
1. Hair cloud: a big bun with 2 loose side curls on springs; it lags, overshoots and sometimes hits the ceiling.
2. Skirt: a ring-shaped apron that swings out when the truck swerves, like a bell.
3. Bug eyes behind round glasses: the glasses bulge forward and the pupils swell on a jolt.

**Animation**
- Waddle: quick tiny steps, skirt sways, hair bobs a half-beat late.
- Reach: an arm stretches in a long thin coil, tongue-tip poke, the other hand holds the hair down.
- Carry: item held high on a flat palm like a waitress tray, elbow out.
- Stumble: spins and sits down on the skirt (bell collapses), hair lands last on top.
- Airborne: skirt flips up like an umbrella, glasses fly forward on stalks.
- Oops: hands slap the cheeks, hair puffs.

**Strengths**: the widest silhouette at the top, so it reads best from the tilted cook camera and through the truck windows. Strongest secondary motion. **Risks**: closest to a "granny" cliche; the skirt hides the legs, so the waddle leans on the skirt and shoes.

---

## Concept C: "Pip Spaghetti"

**Idea**: a tall, skinny, over-caffeinated line cook made of noodle limbs and an oversized head. The stretch character.

**Silhouette**: a question mark or a lollipop. Big round head with a huge bandana knot tail, thin long torso, very long legs and arms, outsized round hands and flat shoes. Reads from above as a head circle with a tail and four noodle lines.

**Colours**
- Bandana: sage `#8DAA7A` with cream polka dots `#F4E7C8` (flat patches)
- Body (tank and short apron): dusty teal `#3F8F8B`
- Skin: warm brown `#B9784E`
- Gloves (big mitts, not white): mustard `#E3A72F`
- Trousers: charcoal plum `#4A3548`
- Boots: cream-edged ochre `#B97F1A`

**3 comic traits**
1. Bandana tail: a long two-segment tail that streams behind and whips on swerves (spring).
2. Rubber-hose limbs that overshoot: arms and legs stretch past their rest length and snap back with wobble.
3. Eyes on short stalks inside a big head: they bulge and look in different directions on a jolt; a tongue lolls out when concentrating on a reach.

**Animation**
- Waddle: lanky loping stride, knees knock, head bobs on a long neck, tail streams.
- Reach: an arm stretches 2 to 3 times its length, mitt opens wide, body leans at an extreme angle.
- Carry: item in one huge mitt held out to the side, wobbling.
- Stumble: legs tie into a knot, falls flat and slides, limbs flopping; recovery uncoils with a spring.
- Airborne: legs and arms spread star-shaped, eyes pop on stalks, tail goes straight up.
- Oops: head turns 180 degrees to look at the dropped item.

**Strengths**: the most rubber-hose of the three and the best "stretch toward the item" reach. **Risks**: narrowest body, so it reads smallest from above; the head carries the silhouette, so the bandana and the mitts must be bright. Nearest to classic cartoon style, so keep faces simple with no pie eyes.

---

## Comparison

| | A Gnocchi | B Mama Mozza | C Pip Spaghetti |
|---|---|---|---|
| Silhouette from above | Big blob plus hat tail | Big hair circle plus skirt ring | Head circle plus tail and lines |
| Main comic engine | Squash and slide | Secondary motion (hair, skirt) | Stretch and overshoot |
| Contrast with cream kitchen | Teal body, mustard hat | Plum skirt, lavender hair | Teal, sage, mustard mitts |
| Readability small/above | High | Highest | Medium |
| Fit to "round, chunky, squashy" | Highest | High | Medium (more stretchy than chunky) |
| Cliche risk | Low | Medium (granny) | Medium (classic cartoon) |
| Build effort | Medium | Medium to high (hair, skirt springs) | Medium to high (long limb chains) |

## Recommendation

**Concept A, "Gnocchi".** It is the best match for the brief ("round, chunky and squashy") and for the Question (bad driving makes the job chaotic in a funny way): the belly squash and the slide show every brake and bump on the body, and the floppy hat gives a clear secondary-motion read. It is the most distinct from both Overcooked (tall and thin, white) and Cuphead, and the teal and mustard palette separates from the cream kitchen and from the tomato truck. If the priority is camera readability over squash, take B.

A hybrid is possible but I do not recommend it: the three comic engines (squash, secondary hair, stretch) compete when mixed.

## Choice

Pending. Person picks A, B, C (or a hybrid or change request). After the pick: Blender silhouette block-out of the chosen concept, then final model.
