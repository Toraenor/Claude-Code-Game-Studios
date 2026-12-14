# Art Bible: Pizza Rush 3D

> **Status**: Draft
> **Owned By**: art-director
> **Last Updated**: 2026-12-14
> **Art Director Sign-Off (AD-ART-BIBLE)**: SKIPPED 2026-12-14 — solo mode

`/art-bible` writes these nine sections in this order and replaces each
section's `[To be designed]` line as that section is approved. A section still
holding its placeholder is incomplete; a later run fills only those.

## 1. Visual Identity Statement

**Direction: Storybook Cel** (Wind Waker / Breath of the Wild shading system, with a warm low-sun mood).
Supersedes the earlier "1930s cartoon, film grain, frame wobble" direction and the prototype flat-colour low-poly look.

**Rule:** Every object reads as one flat shape first. Each gets one clear shadow step and one confident outline weight, and surface detail only appears up close.

1. **Shape over surface.** When detail is ambiguous, choose the cleaner silhouette and drop the detail. *Serves: readable slapstick under fast motion and in split screen.*
2. **Hierarchy by line weight.** When two objects compete, the gameplay object (hazard, ingredient, pizza, truck) gets the heavier outline and the more saturated fill. *Serves: the driver and cook reading danger and tasks at a glance.*
3. **Atmosphere carries depth.** When depth is ambiguous, choose fog and value fade over extra geometry. *Serves: the driver reading upcoming hazards, and a cheap two-camera render.*

**Borrowed from the painterly option:** warm low-sun lighting and a gradient sky keep the mood warm and loud.

**Fallback:** if the Unity proof (truck + one street) does not satisfy, switch to the painterly option or a mix. Only the shading system changes; shape and colour rules stay.

## 2. Mood & Atmosphere

**Global rule:** warm low sun at 20-30 degrees from front-left of travel, gradient sky from peach horizon to pale blue, blue-violet shadows. Fog carries depth and changes colour per state. Exactly one visual carrier per state. All values are first guesses, to be tuned in the Unity proof (truck + one street).

| State | Emotional target | Light and fog | Descriptors | Energy | Mood carrier |
|---|---|---|---|---|---|
| Free driving (calm) | Cosy confidence, road trip | Sun 25 deg, ~4500K gold, low contrast, soft shadow step, long light peach fog | sunny, breezy, pastoral, hummy | 2/5 | Long golden truck shadow down the road |
| Hazard-dense stretch | Alert glee, "here we go" | Sun 40 deg, ~5500K, contrast up, fog pulled back so hazards read early, orange-tinted horizon haze | busy, jittery, bright, snappy | 4/5 | Rhythm of hazard-orange stripes and cones |
| Crash / slapstick | Comic shock, shared laugh | 2-4 frame flash to near-white key, then warm cream bloom; contrast spike; background-only desaturation beat | thwack, bouncy, flung, loud | 5/5 burst | Ink-outlined impact star and dust puff, squash on truck and cook |
| Kitchen (cook cam) | Cosy-frantic craft, "my counter" | Warm interior fill ~3800K (oven glow) over the sun key; cream and tomato dominate, road outside cooler and less saturated | steamy, cluttered, tactile, hectic | 3-4/5 | Oven glow spilling orange-gold on cook and counter |
| Delivery / handoff / win | Warm triumph, relief | Sun 12 deg, ~3500K gold rim, peach-pink fog, sunset-saturated sky | golden, glowing, celebratory, generous | 4/5 release | Beacon-blue column resolving into gold confetti |
| Deadline pressure / fail | Urgent dread, then comic defeat | Pressure: sun sinks, drifts to ~6500K, cool violet fog creeps in, tomato-red edge pulse. Fail: flat blue-violet dusk, warm light only on the truck | late, tense, dimming, wilting | 5/5 then 1/5 | Violet dusk creeping in from the screen edges |
| Menus / join screen | Inviting, "pick your seat" | Staged sunrise 8 deg, ~3200K, peach-cream gradient, soft vignette | welcoming, tidy, playful, still | 1-2/5 | Truck in gold rim light against the peach sky |

**Constraints**
- Distinctness comes from sun angle, colour temperature and fog hue; no two states share that combination.
- Pressure and fail shift only sky, fog and the edge pulse. Hazard and gameplay-object saturation never drops.
- Sky, fog and light colour are driven per state by data (one lighting preset per state), no per-scene hacks.
- Both split-screen halves share the world state; the cook cam may use its own kitchen fill.
- Crash desaturation is limited to the background so hazards stay readable.
- The old film grain and frame wobble are dropped (superseded by Section 1).

## 3. Shape Language

**Silhouette philosophy**
- Every figure reads as a filled black silhouette at about 64 px tall, with one defining trait per archetype. Characters carry no interior detail finer than the outline weight can resolve.
- **Cook:** rubber-hose limbs, big round head (about 1/3 of height), tall puffed chef hat as the thumbnail trait. Limbs are tubes with no hard joints.
- **Customers:** one exaggerated trait each (tall, wide, hat-wearing, tiny), sharing a head-to-body ratio so differences live in the outer silhouette, never in surface detail.
- **Truck:** fat wheels about 1.3x body height, boxy cab plus roofless bed, one oversized pizza-slice roof sign.

**Hazard vs friendly coding**
- **Friendly** (truck, cook, ingredients, pizza, delivery rack, beacons): round, convex, chunky, bevelled, no sharp edges.
- **Hazard** (cones, bumps, barriers, hydrants, drains, tractors, ramps): angular wedges, flat tops, 60-90 degree corners, plus a diagonal-stripe or chevron marking.
- **Exceptions:** oil slicks and potholes have a jagged splat-edged outline with a high-contrast black fill. Hay bales are boxy with a hazard-stripe band. Bumps and ramps are wedge profiles with a visible stripe.

**Environment geometry**
- Large, simple, low-contrast volumes: rolling hills as soft S-curves, buildings as stacked blocks with chunky chimneys and slanted roofs.
- Detail cap: 2-3 shape breaks per prop. Props lean 5-8 degrees for a storybook feel.
- Horizontals are broad. Tall thin shapes are reserved for gameplay (beacons, tall hazards).

**Hero vs supporting**
- Hero (truck, cook, pizza, beacon): largest, roundest, brightest.
- Supporting (hazards, ingredients, customers): mid-scale.
- Background: lowest contrast, simplest outline.

**Outline weight tiers** (screen-space at 1080p; tune in the Unity proof)
- Hero: 4 px, ink colour.
- Gameplay props (hazards, ingredients, pizza, rack): 3 px.
- Environment: 1.5-2 px, tinted toward the local fog colour, increasingly with distance.

**Proportions (squash/stretch-friendly)**
- Anything that lands or collides is a simple convex mesh with clean edge loops and a pivot at its base.
- Truck: about 15% vertical squash, 10% stretch. Characters and ingredients: about 25%. Rigid architecture never deforms.

**UI shape grammar**
- Rounded rectangles (radius at least 25% of height) are friendly or neutral. Pills and circles are timers and counters.
- Hazard warnings use an angular triangle or chevron.
- Orders are ticket-shaped, with a perforated top edge and a hero-pizza icon.
- Non-hazard UI never has sharp corners.

## 4. Color System

**Primary palette**

| Colour | Hex | Role |
|---|---|---|
| Tomato Red | #D8402E | Truck, sauce, cook accents. Friendly hero and urgency edge pulse |
| Cream | #F6E8C8 | Kitchen surfaces, dough, UI panel base, rim highlights. Safe, warm, "yours" |
| Hazard Orange | #FF8A1F | Danger markers only. Saturated and lighter than any ground |
| Ink | #1E1A2B | Outlines, hazard-stripe black, text. Blue-violet black, never pure #000 |
| Meadow Sage | #8FA662 | Countryside ground and foliage. Low saturation, mid value, the quietest hue |
| Butter Yellow | #FFD23F | Reward, success, highlighted ingredient, cheese. Desaturated to ochre #D9A441 for fields |
| Beacon Blue | #2E9BE0 | Destination and objective only: beacons, delivery zones, handoff. Sky stays pale and desaturated so this blue stays exclusive |

**Semantic vocabulary**
- Orange = danger, avoid (hazards only). Red = friendly, urgency, yours. Cream = safe, warm, home. Blue = go here. Yellow = reward, grab this.
- Orange never appears on non-hazard gameplay objects. Pepperoni and sauce use the friendly red.
- Green is background only: no gameplay object or ingredient is green. Mushrooms are cream-tan.

**Temperature per area**
- Countryside: warm gold light over sage and ochre, long peach fog.
- Town and city: warmer, more orange-brick, shorter fog.
- Kitchen: warmest and most saturated (cream and red), against a cooler road outside.
- Beacons and handoff: gold rim light plus beacon-blue column.
- Pressure and fail: cool violet.

**Shadow tint**
- Shadows are never black or grey. They multiply the base colour by blue-violet (about #5B4A8A at roughly 35% strength). One shadow step per object, same hue everywhere. Lit areas stay warm; shadow is the only cool.

**UI palette**
- Cream panels, ink text, tomato-red accents. Butter yellow = success, beacon blue = navigation and objectives, orange = warnings.
- Diverges from the world by being flatter (no shadow-step tint) and a slightly cleaner, brighter cream.
- Text on cream meets WCAG 4.5:1 (ink on cream passes).

**Colourblind safety**
- Main risk: hazard orange vs tomato red vs sage green collapse toward olive and yellow-brown under deuteranopia and protanopia.
- Value: hazards are the lightest, highest-luminance objects, tomato red the darkest warm, sage mid. Each pair differs by at least 3:1 in luminance, checked with a greyscale pass.
- Shape: hazards are angular and striped; friendly objects are round and unstriped.
- Pattern: every hazard carries a black diagonal-stripe or chevron marking, never colour alone.
- Icon: every HUD warning pairs colour with an icon (triangle = hazard, ticket = order, flag = destination).
- Sound: a distinct sting for hazard proximity and a delivery chime for beacons (detail left to audio).
- Beacon blue vs sky: beacons are vertical columns with a ring, so shape separates them.
- Pressure state: the edge pulse is paired with a timer-pill thickening and a rising tick.
- Gate before sign-off: greyscale plus deuteranopia, protanopia and tritanopia simulation.

## 5. Character Design Direction

**Archetype (the cook)**
- Chunky rubber-hose comic cook: big round head (about 1/3 of height), tall puffed chef hat as the thumbnail trait, tube limbs, oversized hands for pick-up, place and use, tomato-red neckerchief on a cream apron. The roundest and brightest figure in the kitchen, so the cook is always findable in the chaos. *Serves: readable slapstick.*
- The driver is never shown on foot. They are the truck; its roof sign is their identity.

**Telling characters apart at a glance**
- **Cook (player):** hat plus red neckerchief. Nobody else wears a tall hat.
- **Customers (NPCs):** one exaggerated outer-silhouette trait each (tall, wide, hat-wearing, tiny), a shared head-to-body ratio, and no tomato red on the body. Red is reserved for the cook, the truck and the friendly kitchen.
- **Traffic (vans, sedans, tractors):** boxy, hazard-coded silhouettes in desaturated non-red paint with a stripe or bumper marking. They read as hazards, never as friendlies.

**Pose and expression**
- Exaggerated and held: anticipation, overshoot, settle. 3-4 readable poses per action (carry, panic, stumble, cheer).
- Faces are simple: two big eyes with pupils, a mouth that gets large for yelling. They must read at 64 px.
- Characters react to physics before the player does: the cook leans into turns and wobbles under braking; customers cheer or flinch at the truck's arrival and the delivery.

**Detail and LOD philosophy**
- Driver cam (truck seen from behind and above): silhouette, hat, outline and one colour block per figure.
- Cook cam (close, tilted): adds face, apron folds, hands and the held item.
- Detail comes from the shader and a painted albedo, not from geometry. One mesh per character, simplified rather than swapped for distant customers.
- Outlines: cook 4 px (hero tier), customers 3 px, per Section 3.

## 6. Environment Design Language

**Setting and architecture**
- A sunny, storybook Italian-American countryside-to-town: sage hills, ochre fields, hay bales, tractors and canals on the outskirts, then orange-brick shops, striped awnings and street lamps as the town thickens. A toy-box world for a pizza-delivery fantasy. *Serves: warm, loud, readable.*
- Buildings are stacked blocks with chunky chimneys, slanted roofs and shutters, leaning 5-8 degrees. At most 2-3 shape breaks per building (an awning, a chimney, a sign). Palette from Section 4: orange-brick, cream plaster, sage trim.
- Facades stay lower in contrast than the road, so hazards win the eye.

**Texture philosophy: stylised, hand-painted look, not PBR**
- Albedo only: soft watercolour value variation, a paper-grain overlay and edge darkening. No normal, metallic or roughness maps.
- One hue family per surface plus the shadow-step tint. Detail is painted, never modelled.
- A small shared set of tiling paper and brush textures keeps every asset consistent.
- Environment texture density is deliberately lower than the characters', so the cook and customers read against the world.

**Prop density by area**
- Countryside: sparse. A tree, bush or hay-bale cluster every 20-30 m, with a wide empty verge.
- Town: medium. Lamps, hydrants, awnings and parked cars set the rhythm along the road.
- Hazard stretches: the road is busy but the verges stay calm, so hazards are the only high-contrast thing.
- Kitchen: dense and cluttered but tidy; every prop a chunky round-edged tool in cream or red.

**Environmental storytelling without text**
- Fields give way to town and shop signs become pizza-themed, so progress reads as travel.
- Tyre tracks and scuffs show where earlier crashes happened. Customers wait at each destination in a pose that shows their personality.
- Beacon-blue columns always mark where to go.

**Depth**
- Fog and value fade carry distance. Far hills lose outline and saturation. No extra geometry is added for depth.

## 7. UI/HUD Visual Direction

### Art view
- **Screen-space HUD with diegetic accents.** The HUD is a flat screen-space layer in the storybook style. A few elements live in the world: the beacon column, the truck's roof sign, the oven glow.
- **Typography:** a chunky rounded display face for numbers, timers and headings, plus a simple rounded sans for small text. Ink on cream panels; large numerals get a 2-3 px ink outline.
- **Hierarchy:** driver half: timer and next-destination arrow are the largest elements. Cook half: the order board and held-item prompt are the largest. Everything else is half that size or less.
- **Icons:** chunky filled shapes, 3 px ink outline, one flat colour. Triangle = hazard, ticket = order, flag = destination. Pizza and ingredient icons are the in-world models drawn flat.
- **Animation:** bouncy with overshoot. Panels pop in with about 15% squash and settle; order tickets tear off with a perforation flick when complete.

### UX view
- **Fit:** the driver reads the UI at speed in a small split-screen half, so only the timer, destination arrow and hazard warnings are large, and they stay steady. Ornate panels belong to menus and end screens.
- **Readability:** each split-screen half is about 960x1080. Minimum text is 24 px at 1080p for the gameplay HUD and 18 px for secondary text. The order board is the most prominent HUD element on the cook's half.
- **Accessibility:** nothing relies on colour alone (icon plus colour, Section 4). The pressure pulse never flashes faster than 3 Hz and has a reduce-effects option. HUD scale has 3 settings. Every menu is operable with gamepad only and with keyboard only.
- **Feedback:** every action answers within a frame: pick-up, place, burn and delivery each get a distinct animation and sound.

### Conflict and decision
- **Conflict:** the art view wants bouncy overshoot and pulsing on many elements; the UX view says that on small split-screen halves too much motion competes with hazards.
- **Decision (2026-12-14):** bounce is limited to non-urgent UI (menus, order tickets, end screens). Urgent HUD (timer, arrow, hazard warnings) stays steady. Only the pressure edge pulse animates, and it has a reduce-effects option.

## 8. Asset Standards

### Art view
- **Formats:** Blender source `.blend`, exported as `.fbx` (matches the existing pipeline). Textures are PNG in sRGB, no alpha unless needed.
- **Naming:** `[category]_[name]_[variant]` for models (`prop_cone_a`, `char_cook`); textures add a suffix (`prop_cone_a_albedo`); materials `mat_[family]`, shared per hue family.
- **Texture tiers:** hero (truck, cook) 2048 px; gameplay props 512-1024; customers 1024; environment uses shared tiling paper and brush sets at 512-1024, with building atlases at 1024-2048.
- **LOD:** hero and gameplay props use a single mesh; environment buildings and trees get 2 LODs.
- **Export:** one mesh per prop, clean edge loops, base pivot, 1 unit = 1 m, transforms applied. Vertex colour may carry AO and outline-width data.

### Technical view
- **Budgets stated by the project:** 60 fps; 16.6 ms frame with both split-screen cameras together; 2,000 batches per frame across both views. **Not set:** poly or vertex budget, texture memory, material slots, platform. The values below marked *proposed* are working values to confirm at profile time, not project budgets.
- **Batches:** the SRP Batcher needs shared shader variants, so use one toon shader, few materials and atlases.
- **Outline cost:** an inverted hull roughly doubles draw calls and vertices for the outlined object, on both cameras.
- **Proposed per-asset ceilings:** hero up to 25k tris (the truck is a single instance, rendered once per camera); gameplay props up to 3k; customers up to 6k; buildings up to 5k each with LODs; at most 2 material slots per prop; texture memory ceiling 256 MB.
- **Engine specifics:** Render Graph, URP renderer features and Shader Graph behaviour in Unity 6.7 are NOT SOURCEABLE from `docs/engine-reference/unity/`; verify in the shader/lighting proof, do not assert from memory.

### Conflict and decision
- **Conflict:** outlines at a consistent weight on everything (art) vs the batch budget across two cameras (technical).
- **Decision (2026-12-14):** inverted-hull outlines on hero and gameplay tiers (truck, cook, customers, hazards, ingredients, pizza); a screen-space edge pass for the environment tier. Re-evaluate after profiling.

## 9. Reference Direction

Five references, each pointing a different way. Take the named technique only; never copy characters, art assets, logos or interface from any of them.

- **The Legend of Zelda: The Wind Waker (Breath of the Wild secondary): toon shading and outlines.**
  - *Take:* the single hard shadow step, the thin ink outline slightly lighter on distant objects, the soft gradient sky behind flat-shaded forms. Model for the one-step shadow and outline tiers (Section 3).
  - *Avoid:* Link's proportions, the sailing-sea palette, Hyrule architecture, Nintendo menu framing, BotW's desaturated grading. Our shadows stay blue-violet (#5B4A8A), our fog stays peach.
- **Overcooked (series): readable busy kitchen props.**
  - *Take:* chunky colour-coded props identifiable by shape plus one colour block; simple low-contrast counter slabs. Model for the cook-cam prop language.
  - *Avoid:* its chef characters, onion-mascot style, flat-lit pastel kitchens, round order bubbles and font. Ours has a warm oven-glow fill, cream-and-red props and perforated order tickets.
- **Mid-century picture-book illustration (Mary Blair, Miroslav Sasek): environment painted texture.**
  - *Take:* flat colour fields with a soft paper-grain overlay, edge darkening, simplified buildings leaning a few degrees. Model for the albedo-only painted textures (Section 6).
  - *Avoid:* their palettes, recognisable landmarks and layouts; rough sketch linework (our outlines come from the shader).
- **Chuck Jones Looney Tunes shorts (Road Runner): character and slapstick animation.**
  - *Take:* anticipation, a held extreme pose, then fast overshoot and settle; a single smear or impact-star frame and a dust-puff beat on collisions. Model for the readable poses and squash/stretch ranges (Sections 3 and 5).
  - *Avoid:* Wile E. Coyote and Road Runner designs, desert backdrops, the ACME gag, film grain and frame wobble (dropped).
- **Wes Anderson films (The Grand Budapest Hotel): lighting, sky mood and UI.**
  - *Take (lighting):* dusky pink and peach skies, symmetrical framing, one dominant colour per scene (our one mood carrier per state, Section 2). *Take (UI):* chunky rounded centred title-card faces on cream panels.
  - *Avoid:* pastel-only palettes (hazard orange and beacon blue stay saturated), deadpan stillness (we are loud and kinetic), his specific lettering.

**Coverage:** shading and outlines, props, painted environment, slapstick motion, lighting and UI. No two references overlap.
