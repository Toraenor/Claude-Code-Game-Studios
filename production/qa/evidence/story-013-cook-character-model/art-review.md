# Art Review - Story 013 Cook Character Model (Coherence)

Reviewer: art-director. Scope: look only. Inputs: captures 02-08 in this folder, tools/blender/out/cook_monkey_front.png, story-011 final2 props/cars, story-011 02-city-in-run.png.

## Verdict: COHERENT WITH FIXES

The monkey belongs to the same flat-colour, low-poly, saturated-primary family as the truck and story-011 props, and its comic traits (chef hat with red pompom, big ears, tail, oversized hands/feet, pizza badge) are all present in the model. Two issues keep it from a clean pass: the face and ears do not survive the in-game camera, and the red-and-white striping loses contrast against the white/cream/red surfaces next to it.

## Findings

### MUST
1. **Face is not legible in any in-game capture.** The cook camera is top-down and the driver camera sees the back. Frames 02, 05, 06, 07 and 08 show hat, shoulders and tail only. The face, the main comedy carrier, only exists in the Blender front render (cook_monkey_front.png). The "funny at a glance" criterion is therefore proven only for the model, not in play. Either add a capture where the face is visible (a 3/4 or front-facing frame, such as 03 turned toward the camera), or tilt the head and brow forward so it reads from above.
2. **Stripe vs environment contrast.** The red/white stripes sit next to the white counter, the pale cyan-white surface and the red truck wall. In 07 (airborne) the cook overlaps the red truck wall and the red sleeves and hat band partly merge with it. In 03 the white hat and torso merge into the white and cream counter surface. Fix: add a darker outline-like band (dark brown trim or a darker red/cream tone), or shift the stripe pair to a hue not used by the truck (e.g. blue/white or green/white). The simplest option is a darker stripe red plus a slightly warmer, greyer white.

### SHOULD
3. **Shading/bevel mismatch with the baseline.** In the Blender render the body, shoulders and hat are smooth-shaded spheres with soft faceting and a gradient. The story-011 props (Van_A, buildings, bushes) use chunky flat-shaded faces with sharp, small bevels. In game the monkey reads rounder and softer than the van and kitchen crates. It is acceptable for a character to be softer, but go one step toward the baseline: flat shading on the body and hat, and a slightly lower sphere segment count.
4. **Hat colour differs between Blender and game.** The hat is grey in the Blender render and white in game. Confirm the intended albedo so the hat does not blend with the white counter (see finding 2).
5. **Ears read as brown paddles, tail as a brown bar from above.** In 02/05 the ears are two dark vertical ovals on either side of the hat, and the tail points down like a stick. A lighter inner-ear colour (the tan used on the feet and face) would make them read as ears. A curl or tip colour on the tail would make it read as a tail and not as a dropped object.
6. **Scale at the cook camera.** At about 80 px tall in a 1280x720 frame, details (face, badge, hand size) are below the readable threshold. The silhouette survives (hat plus ears is distinctive), but consider about 10 to 15% larger scale or exaggerated hands and hat.

### NICE
7. Poses read well: airborne (07) arms up and legs apart is clear, stumble (08) shows a strong tilt, and walk (06) shows an arm swing. Idle (05) and the 02 stance are nearly the same, so idle could use a stronger weight shift.
8. The pizza badge on the belly is a good touch, but it is invisible from above. Consider echoing it on the back (a small pizza patch).
9. In the Blender render the eyes with white sclera and black pupils plus a tiny black mouth with a red tongue lean slightly uncanny. Larger pupils or a visible grin would sell humour faster.
10. Palette: red, white and brown stay within the project palette (truck red, cream, crate brown). The monkey brown is a bit close to the crate brown and the kitchen dark-brown wall. This is acceptable, but keep the face and hands tan for separation.

## Style checklist
| Criterion | Result |
|---|---|
| Flat-colour low-poly | Pass, but a bit smooth (finding 3) |
| Proportions (big head, big hands/feet) | Pass |
| Palette match with truck, kitchen, props | Pass |
| Bevel level | Minor mismatch, softer than the baseline |
| Silhouette vs cream kitchen | Pass: hat and ears are distinct |
| Silhouette vs red truck | Weak where red meets red (07) |
| Comic traits visible in game | Hat, ears, tail and hands yes; face no |
| Anything wrong | No clipping or floating seen; the tail intersects the floor line lightly in 02/05 at most |

---

## Round 2

Inputs opened: round2/pose-idle, pose-walk0, pose-air0, pose-stumble0, driver-cam-idle; tools/blender/out/cook_monkey_top60.png and cook_monkey_three_quarter.png. Not opened: pose-walk1, pose-air1, pose-stumble1 (second frames of the same poses) and the front/side/top Blender previews.

### Verdict: COHERENT WITH FIXES

Colour, trim, hat and silhouette are clearly improved. The face is still not visible from the cook camera, and that is the one item that has not moved.

### Finding by finding
| # | Finding | Status | Evidence |
|---|---|---|---|
| 1 | Face legible in game | NOT FIXED in game, fixed in Blender only | In pose-idle, walk0, air0 and stumble0 the cook camera shows the hat (white with red pompom), shoulders, hands and the striped torso. No eyes, muzzle or grin are visible in any of the four frames. The 16 deg tilt is real: the top60 preview shows eyes, muzzle and mouth under the hat band. But the hat brim and puff occlude the face at the in-game camera angle, and at about 50-60 px the face would be 6-10 px anyway. The face only reads in the three_quarter and top60 Blender renders. The driver cam shows the cook from behind, so there is no face there either. |
| 2 | Stripe contrast vs environment | MOSTLY FIXED | The deep red and warm cream bands are visible on the torso in all four frames and no longer merge with the truck wall (the cook is now over the grey floor). They read as red-and-cream, not muddy. Caveat: the red is very dark, nearly maroon. On the sleeves and the dark-brown trim the red is close to brown at this size. In air0 the hat and the white counter edge touch and partly merge. |
| 3 | Shading / bevel | FIXED | three_quarter shows flat facets on hat, head and torso, matching the chunky look of the truck and props. |
| 4 | Hat colour | FIXED | The hat is warm off-white with grey facets in Blender and white-cream in game. It is consistent. It is slightly less contrasting against the counter (see 2). |
| 5 | Ears and tail | PARTLY | Tan inner ears are visible in Blender top60. In game the ears are small brown ovals at both sides of the hat, tan not distinguishable. The tail is a brown curl visible below the torso in idle, walk0 and stumble0, which reads better as a tail than the old bar, but the cream tip is not discernible in game. |
| 6 | Scale | PARTLY | Hands are visibly bigger (clear dark-brown blobs in air0, arms spread). Overall cook is still about 55-70 px tall. The silhouette reads (hat, spread arms), details do not. |
| 7 | Poses | FIXED / unchanged | Air0 (arms spread wide) and stumble0 (tilted, one arm out) are the clearest. Idle and walk0 are still close to each other: walk0 only shifts the arms slightly. Minor. |
| 8 | Back badge | NOT VERIFIABLE | The driver cam shows a striped back with a small light patch, but at about 40 px I cannot confirm a pizza shape. Treat as plausible, unconfirmed. |
| 9 | Pupils / grin | FIXED in Blender | Big black pupils and a visible dark grin read well in three_quarter. Not visible in game (see 1). |
| 10 | Brown separation | FIXED | Dark brown trim, brown fur and tan muzzle/feet are distinguishable from the crate orange-brown in the captures. The monkey brown is darker than the crates. |

### Direct answers
- **Can the face be seen from the cook camera?** No. In all four in-game poses I see hat, ears, arms, torso and tail, no face. The camera is top-down enough that the hat covers the face. The tilt helps in Blender but not enough here. If the face is a goal, this is not met. If it is only a model-quality goal, it is met in the Blender renders.
- **Red-and-white branding or too dark/muddy?** It still reads as red-and-cream stripes, so the branding survives. But it is on the dark side: the red is nearly maroon and in the sleeves it merges with the dark-brown trim. One notch brighter on the red (towards the truck's red) would restore the pizza-brand feel without losing the contrast gain over the truck wall.

### Remaining items
1. (MUST if the face matters) Make the face readable from the cook camera: either tilt the head forward-up further or shrink or push the hat brim back, or raise the cook scale. Alternative that costs nothing: accept that the cook camera sees a hat-and-stripes character, and prove the face with a dedicated close-up capture (the existing 03 closeup can be re-taken with the new model) and record that decision in the story.
2. (SHOULD) Brighten the stripe red one notch and keep the trim dark; check the sleeves against the trim.
3. (SHOULD) Re-capture a close-up in game with the new model so the face, badge and tan inner ears are demonstrated at least once; this also resolves item 8.
4. (NICE) Differentiate walk from idle with a stronger arm swing.
