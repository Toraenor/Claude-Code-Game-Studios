# Prototype: the speed-bump flip

PROTOTYPE - NOT FOR PRODUCTION. Throwaway: story 021 rewrites it.

**Status:** the flip is fun (2026-12-15). The patty crate and the pile were added after that and have not been played yet
**Plan:** `design/expansion/expansion-directions.md`

## Question

Is it fun when the cook needs the driver to hit a speed bump at the right moment?

## Run it

Open `BurgerGrillTest.unity` in this folder and press Play. Sit two players down as usual: the first to join is the cook.

1. **Cook:** take up to four raw patties from the crate (left side, next to the trash), one per press. At the grill, one press puts them all down together, so they cook in step.
2. When the bars over the patties turn yellow, side one is cooked: tell the driver out loud. There is no button and no sign for it, and the driver is not told on screen.
3. **Driver:** hit a speed bump at 58 to about 90 km/h.
4. When both sides are cooked (green bar), one press takes all the cooked patties off as a pile. There are about 25 s before they burn.
5. With the pile in hand, each press next to a pizza puts one patty on it. Then bake, box and deliver as usual.
6. The rest of the pile can be put down on the counter. It never burns there, and turning never throws it off, but a hard bump or a crash costs patties.

The cook can also flip one patty at a time by hand. It takes 1.3 s and the cook cannot move meanwhile.

## Measured (real truck, real bump, play-mode test)

| Speed | Result |
|---|---|
| Up to 50 km/h | Nothing flips |
| 58 to 97 km/h | All four flip, once |
| 108 km/h | 1 of 4 lost, the others flip |
| 122 km/h | 2 of 4 lost, the others flip: never more than half |

A pile of 4 cooked patties over the same bumps, in the cook's hands or on the counter:

| Speed | Left |
|---|---|
| Up to 58 km/h | 4 |
| 72 to 86 km/h | 3 |
| 97 and 108 km/h | 2 |

Turning, drifting and braking never cost a patty, up to 94 km/h.

Other hard jolts, such as potholes, ramp landings and crashes, can flip or throw the patties too.

Lost patties, off the grill or off a pile, fly out of the open back window and tumble on the road, so the driver sees them go.

## Tune it

`BurgerGrillTuning.asset` can be changed while playing. The other `Burger*Tuning` assets are copies of the game's values: more speed bumps (19 in the city), more time per delivery, burger recipes.

## Shortcuts

- To the kitchen, a patty or a whole pile is one Pepperoni item, so the order board says "pepperoni".
- The grill sets two private properties of the kitchen and cook by reflection. The real story needs a proper way in.
- The bars and banners are placeholder UI.

## What to watch for

- Do both players shout, laugh, plan a route around a bump?
- How often does the cook give up and flip by hand? The counter at the bottom keeps score and is written to the console at the end.
- Is a bump ever too far away?
- Does the driver do it by accident?
- A careful flip (58 to 70 km/h) costs nothing, a faster one costs a few things. Does the driver notice and slow down?
- Is taking patties one by one from the crate a nice rhythm or a chore?
- Does the driver notice the patties going out of the window, and slow down next time?

## Findings

- 2026-12-15: "it is fun indeed." Who played and for how long was not noted.
- Asked for after playing: the patties must come from somewhere, like the dough, instead of appearing on the grill. Done: the crate and the pile. Four at a time stays, so one bump still flips them all.
- 2026-12-15, after reading the first measurements: turning and drifting must never throw things down, only obstacles and crashes, and only 25 to 50 % of everything. Ingredients go out of the window. Done, in the game's own kitchen (story 033), so the prototype uses it too.

The questions above are still open.

## Remove it

Delete this folder and the `BurgerGrillTest` line from the build's scene list.
