# Art coherence review - story 011 (Blender asset set)

Reviewer: art-director. Date: 2026-12-13.
Evidence opened: three_quarter preview of all 48 models (truck, lamp, and the whole story-011 list) and in-game captures 01-city-start.png and 02-city-in-run.png. Front, side and top previews were NOT opened (three_quarter only). Scale is judged from script docstrings (truck 2.6 x 6.4 m, lamp 5 m, hydrant 0.9 m, hay bale 1.4 m, tree ~6 m, building footprint 14 m, floors 3.5 m) because the previews are framed per model and show no relative scale.

Brief reference: warm cream and tomato truck, dusty greens and ochre countryside, hazard orange and black, round chunky squashy shapes, hazards blocky and sharp-edged, flat colour, no textures.

## Verdicts per group

| Group | Verdict | Note |
|---|---|---|
| Truck + lamp (style source) | COHERENT | Truck is the reference: warm, flat, chunky. Lamp A is charcoal and cold, thin, but sits well with the others. |
| Buildings a-f | COHERENT WITH FIXES | Good detail and modular logic, but c and e are cold blue-grey (alien to the warm palette), roofs of a/b/c show line-banding artifacts, and detail density is much higher than anything else in the set. |
| Nature (trees, bushes) | COHERENT | Faceted blobs/cones in dusty olive greens read as one family. bush_c (rectangular hedge) is the odd one. In-game grass is bright lime, not dusty (environment, not a model). |
| Furniture (hydrants, lamps b/c, hay bales) | COHERENT WITH FIXES | Hydrant a/b and lamps b/c are on palette. hydrant_c is dull rust with a jagged grey cap. hay_bale_b/c are plain boxes. |
| Hazards (cones, potholes, oil, speed bumps) | COHERENT WITH FIXES | Cones are good. Potholes and speed bumps read poorly against asphalt; hazard orange/black is barely used outside the cones. |
| Cars (sedan, van, tractor) | COHERENT WITH FIXES | Identical neutral light grey bodies; the only colour is black wheels and cream lamps. Off the warm palette and look unfinished beside the truck. Shape language is a notch more realistic and boxy than the truck. Tractors (big octagon wheels) are the most on-style. |
| Drains | COHERENT | Dark-grey-on-grey, restrained, appropriate for non-hazard ground dressing. Slightly smaller or equal read to potholes, which causes confusion (see finding 5). |

## Ranked findings

### Must-fix
1. **Potholes a/b/c** - dark grey ring on asphalt grey; the rim and hole are nearly the same value as the road and as the drains. At driving distance a pothole is a hazard that must read before the player hits it. Fix: give the rim a lighter cracked-asphalt value or a hazard-orange/cream rim marking (a_ring chips, c_planks) and keep the hole near-black; clearly separate from storm drains (drains stay uniformly dark).
2. **speed_bump_b** - thin olive-yellow strip, almost no height, and the black groove plus rivets vanish at distance; **speed_bump_c** reads as black rubber blocks with a thin ochre stripe. Neither follows the "hazard orange and black" rule or is chunky. Fix: raise height, widen, use saturated hazard orange/yellow and black bold stripes as in speed_bump_a (a is the benchmark).
3. **Cars: sedan a-c, van a-c, tractor a-c** - all one flat neutral grey. Off-palette (the brief wants warm; grey is the only fully cold value in the car set) and there is no variant distinction. The in-game capture shows a blue sedan, so a tint may be applied in Unity; if tinting is the plan, the Blender base must be a pale warm cream (not grey) so tints stay saturated, and a palette table of 4-5 body colours (tomato excluded to keep the truck unique, dusty teal, mustard, sage, plum) must be documented. Tractors need ochre/green bodies as countryside vehicles. Fix before the pass is signed.

### Should-fix
4. **building_c and building_e** - cold blue/steel glass slabs with a near-black navy roof (c) and slate (e). In-game (02-city-in-run) these dominate as dark navy walls and pull the whole street cool and dark; the warm truck loses its pop. Fix: warm the glass (teal-green or warm grey-blue), lift wall value, add cream/ochre frame accents. Keep a and b, d, f as references (a cream plaster, b brick and cream, d red/cream diner, f is already cool, so e and c together are too many cold buildings).
5. **Building roofs a, b, c** - fine horizontal banding visible on the roof planes; looks like coplanar duplicate faces or normal artifacts (z-fighting risk) and reads as a texture, against "no textures". Fix: remove overlapping coplanar geometry or offset it; check in game when stacked.
6. **Cone a-c** - the orange is a brownish ochre (reads dull at distance) and the bands are cool grey, not cream or white. Fix: saturate to true hazard orange, bands to warm off-white. Cone_c base (octagon with grey pad) is the best silhouette; use as the baseline.
7. **Car shape language** - sedan/van bodies are flat slabs with tiny octagon wheels; the truck is chunkier with fatter wheels and rounder proportion. Fix: enlarge wheels about 15-20 percent and bevel roof/hood edges to match the truck. Vans a/c are nearly the same silhouette at distance; differentiate by roof profile or colour (c's high box roof is the clearest).
8. **hydrant_c** - rust-orange body with a grey cap that has a sawtooth fringe; the only hydrant with no clear read and the cap detail looks like another family. Fix: unify with a/b (clean cap, saturated body, black or brass accents).
9. **Detail density mismatch** - buildings (windows, sills, railings, shutters, awnings) carry far more small detail than props and cars. Fine at distance, but it makes buildings look like another family in the in-game picture. Fix: keep the large forms, drop sub-0.1 m detail on a, b, d, f where it is not readable from the road.
10. **Environment ground** (not a model) - in-game grass is bright lime green; the brief says dusty greens and ochre. Raise to Unity/material owner.

### Nice-to-have
11. **hay_bale_b, hay_bale_c** - sharp rectangular boxes with thin bands, against "round chunky" for pickups; bevel edges. hay_bale_a (round roll) is on style.
12. **bush_c** - a hard-edged green slab with spheres sitting on it; reads as a planter box, not a bush. Fix: round the slab or replace by a long blob chain like bush_a.
13. **street_lamp (A)** - charcoal and cold; add a warm accent (cream collar or red cap) like lamp_c to belong with the truck. The 5 m pole is thin and will drop out at distance; consider thickening about 20 percent.
14. **tree_c (mushroom canopy)** - clean silhouette, but its canopy is flatter and bigger than tree_a/b; confirm scale in game so it does not read as a mushroom.
15. **oil_slick a-c** - purple-navy hue works and the shapes are distinct; value is close to pothole/drain. Consider a slight sheen colour (glossy) in the Unity material, not geometry.

## Palette, scale, finish notes
- Saturation spread: the truck (saturated red, cream) and orange hazards are the only high-chroma elements, which is right; keep everything else muted. Cars, drains and potholes are all low-chroma grey, which is why they collapse into the road.
- Scale between props: hydrant 0.9 m, hay 1.4 m, lamp 5 m, tree 6 m against a 2.6 x 6.4 m truck gives a deliberately oversized-truck look; consistent with "fat" brief. Buildings at 14 m footprint with 3.5 m floors are plausible against the truck; verify the in-game doorway to truck ratio (in the capture the truck appears small against the towers, acceptable).
- Finish: previews show matte flat colour throughout; no glossy or emissive surprises seen. Lamp lens panels and headlights are flat cream (no emissive), consistent. Windows are flat blue; fine.
- Polygon density: trees, bushes use faceted spheres (visible facets, lit highlights), cars and furniture use boxes and octagons. Both read as "low poly flat" and are tolerable together; the facet shading on spheres is the main difference and the toon shader will unify it.
- Silhouettes at driving distance: trees, cones, hydrants, tractors, vans read well. Flat items (potholes, drains, oil, speed bumps b/c) depend on colour and are the weak spot.

## Overall verdict

**COHERENT WITH FIXES**

Must-fix: (1) potholes need contrast and a clear separation from drains, (2) speed_bump_b and speed_bump_c must be redone to the hazard orange and black chunky spec (speed_bump_a is the benchmark), (3) all cars and tractors need a warm base colour and a documented body palette (the single neutral grey fails the palette rule).

---

# Second review

Reviewer: art-director. Date: 2026-12-14.
Evidence opened (in-game captures only, look only): final/ Building_A, B, C, D, E, F, Bush_A, Bush_C, HayBale_A, HayBale_B, Ramp_A, Sedan_A, Sedan_C, Van_A, Van_C, Tractor_C; shots/ 01-pothole, 03-cone, 04-oil, 05-ramp, 02b-speedbump-fixed; 02-city-in-run.png. NOT opened: final/Bush_B, HayBale_C, Sedan_B, Van_B; shots/ 02, 06-20 (older); 01-city-start.png. Capture caveat: the final/ files are not labelled with the variant letter in frame, so building letters are matched by filename only.

## Verdict

**COHERENT WITH FIXES**

The set now reads as one family in game: warm cream/ochre/brick buildings, saturated hazards, tinted cream cars with chunky cream-hub wheels. All three first-review must-fixes are resolved. What remains is one cold building type that still dominates the street, ground/environment colours that are off the "dusty" brief, and several captures that cannot be used as evidence.

## Status of the 9 first-review findings

| # | Finding | Status | Judged from |
|---|---|---|---|
| 1 | Potholes low contrast | Fixed | shots/01-pothole.png: cream cracked ring with orange studs on dark hole, reads clearly and is distinct from the drain. Far-away instance is still only a thin line (see new finding N5). |
| 2 | Speed bumps b/c off spec | Fixed | shots/02b-speedbump-fixed.png: bold yellow/black bands, chunky, rounded ends, full road width, square to the road; reads from 60 m+. |
| 3 | Cars all neutral grey, no palette | Fixed for sedans/vans, partly for tractors | Sedan_A (yellow), Sedan_C (teal), Van_A (blue), Van_C (pink): warm cream base is tinting well, saturated, distinct per variant. Tractor_C is bright blue, not the ochre/green countryside colour requested; I did not see a documented body-palette table (not an image check, confirm in the doc). |
| 4 | Buildings c/e cold blue-grey | Partly fixed | Building_C and Building_D show a warm teal-glass cream office, Building_A shows a warm brick/orange-shutter block: good. But the slate-navy, grey-roofed block (Building_F, plus the left/right walls in 02-city-in-run.png and Building_A) is still present in large numbers and still pulls the street cool and dark, and it competes with the truck. If this is the "f" that was kept as the cool reference, there are too many repeats of it. |
| 5 | Roof banding a/b/c | Fixed | Building_C and Building_D (large cream roofs in close view): flat clean planes, no banding or z-fighting. The navy gable roofs in Building_F show faceting by design, not banding. |
| 6 | Cones dull ochre, grey bands | Fixed | shots/03-cone.png: true hazard orange, warm off-white bands, dark base pad. Reads at 60 m. |
| 7 | Car shape language | Mostly fixed | Sedan_A, Van_A: noticeably larger wheels with cream hubs, bevelled roof/hood, closer to the truck. Still a notch boxier than the truck but within family. Vans a (blue) and c (pink) differ in silhouette (a: roofbars; c: box body) so distinction holds. |
| 8 | hydrant_c | Fixed | Sedan_A, Sedan_C, 02-city-in-run: orange, yellow and red hydrants all read as clean saturated bodies, no sawtooth cap visible. |
| 9 | Building detail density | Not fixed (accepted) | Building_A, Building_C: windows, shutters, sills, balcony rails are still much finer than props. At driving distance in 02-city-in-run.png it reads as acceptable texture-like rhythm, so downgrade to nice-to-have. |

First-review items 10-15: 10 (grass) partly, see N2; 11 hay_bale_b still a banded box (HayBale_B), a_round roll is on style (HayBale_A), unchanged and acceptable; 12 bush_c is still a slab with three domes (Sedan_C right edge), reads as a planter, unchanged; 13-15 not judged from the evidence supplied.

## New findings

### Must-fix
- **N1. Unusable evidence captures.** final/Building_B.png (camera inside the structure, sees only the underside of a roof and black signboard panels), final/Bush_C.png (face-on to a beige wall, no bush visible) and final/Bush_A.png (brown panels fill the frame, bush is a small blob in the middle) do not show the asset they are named for. Re-capture from a clear 3/4 view at driving distance. Without them the bushes and building b cannot be signed off from images (building b is seen only indirectly).

### Should-fix
- **N2. Ground and horizon colours.** Grass is a light mint-lime (HayBale_A, Ramp_A, 05-ramp), still not the dusty green and ochre of the brief; the river is flat saturated cyan-blue (Ramp_A, 05-ramp, HayBale_A) and is the most saturated surface in the park, louder than the truck. Desaturate and darken the grass towards olive/sage, and push the river to a dusty teal.
- **N3. Pink-terracotta boundary wall.** In 03-cone, Tractor_C, Bush_A the edge-of-map wall is a huge flat dusty rose/brick slab that fills a third of the frame, with a light-pink top edge. It is the largest surface in many shots and has no detail. Break it up (darker value, trees/hedge line, or a fence silhouette) or hide it behind scenery.
- **N4. Cool navy building repetition.** See finding 4. Alternate with warm variants so no two navy blocks are adjacent, and give the navy block a warm frame accent or cream trim.
- **N5. Pothole at distance.** The second pothole in 01-pothole.png is a thin line at ~40 m; hazards must read before the player is committed. Increase ring thickness or orange stud size about 30 percent.

### Nice-to-have
- **N6. Tractor colour.** Tractor_C is the same electric blue as a sedan/van; give tractors ochre, olive or tomato so they read as countryside vehicles and differ from city traffic.
- **N7. Ramp_A vs speed bump.** Ramp_A (final) is a black slab with yellow chevron stripes, nearly the same look as the speed bump; at distance a player cannot tell jump from slow-down. Differentiate with an orange/cream scheme or a visible incline and side rails. (05-ramp.png is the older flat orange decal, now superseded, and does not read as a ramp at all.)
- **N8. Car tints.** The pink van (Van_C) and bright blue van (Van_A) are candy saturation; keep, but do not let them out-saturate the red/cream truck. Confirm the truck stays the highest-chroma car-sized object.
- **N9. Oil slick edges.** 04-oil.png shows stair-stepped jagged purple shards; shape is readable and value now stands out, but soften the outline to a rounded blob to match the "round" brief.
- **N10. Building detail density.** Carry over from finding 9.

## Ranked list for the producer
**Must:** N1 re-capture Building_B, Bush_A, Bush_C from a proper view.
**Should:** N2 grass and river colour; N3 boundary wall; N4 reduce/warm the navy building; N5 pothole read at distance.
**Nice:** N6 tractor colours; N7 ramp vs speed bump distinction; N8 saturation check on vans; N9 oil slick outline; N10 / finding 9 detail density; carry-overs 11 (hay b/c) and 12 (bush_c).

Overall: COHERENT WITH FIXES. After N1 and the should-fixes, I would sign this as COHERENT.

---

# Final review

Reviewer: art-director. Date: 2026-12-14.
Evidence opened (final2/): Building_A, B, F, Bush_A, Bush_C, Pothole_A, OilSlick_A, Ramp_A, Sedan_A, Van_C, Tractor_C. Not opened: Building_C/D/E, Bush_B, HayBale_A-C, Pothole_B/C, OilSlick_B/C, Sedan_B/C, Van_A/B (same materials as the opened variants of each family).

## Verdict

**COHERENT**

## Status of N1-N9

| # | Finding | Status | Judged from |
|---|---|---|---|
| N1 | Unusable captures | Fixed | Building_B shows a clear 3/4 of the brick/cream block with blue windows. Bush_A and Bush_C show the bush centre frame (Bush_C has pink/yellow flowers). All readable. |
| N2 | Grass and river colour | Grass fixed, river partly | Grass is now dusty sage/olive (Ramp_A, Building_B, Van_C). River in Ramp_A is a muted mid blue, much quieter than before, but still blue rather than teal. |
| N3 | Boundary wall | Fixed | Pothole, Tractor_C, OilSlick_A: wall is a dark desaturated brown, recedes behind the road and no longer competes. |
| N4 | Cool navy building | Fixed | Building_F is now a warm mauve-brown warehouse roof with grey-blue windows, one per block, surrounded by cream/red/brick blocks (Building_F, Building_A). No longer pulls the street cool. |
| N5 | Pothole read | Fixed up close, distance not proven | Pothole_A: thick cream ring, large orange studs, dark hole, strong read. In Van_C the far pothole is a small dark ellipse; ring is not visible at that range. |
| N6 | Tractor colour | Fixed | Tractor_C is ochre with cream hubs and a red lamp, clearly countryside and distinct from the cyan/pink city cars. (I saw ochre only; olive/tomato variants not opened.) |
| N7 | Ramp vs speed bump | Fixed | Ramp_A: sand concrete deck, orange/white striped kerbs, slate end wall. Distinct from the yellow/black speed bump. |
| N9 | Oil slick | Partly | Main body is now a smooth rounded blob, but thin purple spikes still radiate from it (OilSlick_A). Reads as a splat, slightly off the round brief. |

N8 (van saturation): Van_C pink is saturated but the truck is not in frame; unchanged and acceptable. N10 / building detail density: accepted as before.

## Remaining items (none block sign-off)
1. River: shift from blue toward dusty teal (one material tweak).
2. Oil slick: trim or shorten the purple spike shards so the outline is a pure rounded blob.
3. Pothole at 40 m+: confirm in a driving capture that the cream ring still shows; if not, increase ring radius by roughly 20 percent.
4. Carry-overs, unchanged and accepted: hay_bale_b banded box, bush_c slab-of-domes.

Overall: the set reads as one family (warm cream/ochre/brick, saturated hazards, dusty ground). Story 011 art coherence signed off as COHERENT.
