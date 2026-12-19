# Pizza Rush 3D: expansion plan

> **Story**: `production/epics/pizza-rush-3d/story-017-expansion-brainstorm.md`
> **Status**: direction chosen, prototype in progress
> **Last updated**: 2026-12-15

## The direction

A tour of cities. Each city has its own weird pizza, its own kitchen machine and its own twist, and is played over several timed shifts scored with stars.

**The rule that protects the game: every machine must react to how the driver drives.** The road is a cooking tool, not only a source of accidents. If an idea changes only one player's job, find the other half or drop it.

This is also what separates the game from Overcooked's campaign of kitchens and stars: the chaos comes from your teammate's driving, not from the level.

## Cities

| City | Pizza | New machine | How driving changes the cooking | Twist |
|---|---|---|---|---|
| Naples | Classic (the 4 current recipes) | Oven (exists) | Crashes throw everything | None, it teaches the game |
| New York | Pizza burger | Grill | Speed bumps flip the patties | Blackout |
| Tokyo | Pizza maki | Rolling mat and cutting board | Rolling needs a straight road; braking sends slices rolling | Rain |
| Valencia | Pizza paella | Giant pan | Turns stir the rice; too calm burns it, hitting something spills it | Falling fireworks |

- **The pizza burger is still a pizza.** For story 021 the pizza becomes the bun: two small pizzas around a grilled patty, stacked, so sharp turns can topple it. The prototype only puts the patty on a normal pizza. To confirm after the playtest.
- **Lost food goes out of the back window**, so the driver sees what their driving cost. Only food that is gone for good: boxes and ingredients the cook can still pick up stay in the kitchen.
- One big new machine per city. The cutting board is reused afterwards.
- The basic actions stay the same everywhere: take, place, box.
- Each city has 3 or 4 variants of its pizza: same base, different toppings.
- **Difficulty inside a city**: shift 1 introduces the machine and twist, shift 2 adds pressure, shift 3 mixes in an earlier city's twist, shift 4 is the big event.

## Ideas and verdicts

| Idea | Verdict | Why |
|---|---|---|
| One city = one level = one food | Core | The backbone of the game |
| Weird pizzas (maki, burger, paella) | Core | Funny, memorable, and still pizza |
| Variants of each pizza | Core | Stops repetition, cheap once the machine exists |
| New machines, cooking methods, cutting board | Core | One big machine per city, or it is too much to learn and build |
| Endless deliveries in a time limit, 3 stars | Core, first | Gives every run a score to beat |
| Kitchen layout changes per level | Core | The new machines need it anyway |
| Harder from city to city | Core | See the shift pattern above |
| Equipment slides in sharp turns | Yes | The driver can also swerve on purpose to bring a machine to the cook |
| Blackout, the cook guides with a map | Yes, New York | Works in split screen: a driver who peeks at the map crashes |
| Rain | Yes, Tokyo | Less grip, more kitchen chaos |
| Meteor shower | Yes, Valencia | As falling fireworks, with shadows that warn where they land |
| Limited food, go restock | Yes, later | Good if the detour costs real time |
| Dark kitchen, charging stations | After online | In split screen the cook can read the driver's half almost for free |
| Snow | Parked | Plays much like rain and needs its own city look |
| Chef and truck skins | Last | Star rewards, cosmetic only |

## Directions compared

| | A. World tour | B. One city, many shifts | C. Blind trust |
|---|---|---|---|
| Structure | Cities, each with a food, kitchen and twist | Same city, stacked twists | Each level hides information from one player |
| Replay hook | Stars, skins | High scores, daily seed | Swapping roles |
| Fits the core | High | High | Medium: more talk, less physics |
| Play per unit of work | Medium | High | Low |
| Cost and risk | XL, medium | M, low | L, high |
| Needs online | No | Only for shared scores | Mostly |

**Chosen: A, built with B's method** (several shifts per city, so each expensive city gives more play). C survives as special shifts: the blackout and, later, the dark kitchen.

## Development stories

All the stories are written in `production/epics/pizza-rush-3d/`. 019 and 020 are ready to build; 018, 033 and 034 are built and wait for a playtest; 021 to 032, 035 and 036 are drafts, each with questions to answer first. Sizes are estimates.

| Order | Story | Size | Needs |
|---|---|---|---|
| **A. Prove it** | | | |
| 1 | 017: prototype of the grill and the speed-bump flip | S | - |
| **B. Foundations** | | | |
| 2 | 018: timed shift, three waiting customers, orders that expire, stars by points | L | - |
| 3 | 019: level data, city select, saved stars | M | 018 |
| 4 | 020: multi-step recipes and swappable machines | L | 017 |
| 5 | 033: lost food flies out of the back window, for the whole kitchen | S-M | - |
| **C. First new city** | | | |
| 6 | 021: New York kitchen (pizza burger) | M | 019, 020, 033, playtest of 017 |
| 7 | 022: New York look and roads (and the theme asset later cities reuse) | L | 019 |
| **Checkpoint: is it fun to replay?** | | | |
| **D. Online** | | | |
| 8 | 015: online co-op, then 016: Steam invites | XL, then 016 | Best after 021 |
| **E. More cities** | | | |
| 9 | 023: Tokyo kitchen (pizza maki) | M-L | 019, 020, 033 |
| 10 | 024: Tokyo look and rain | L | 019, 022 |
| 11 | 025: Valencia kitchen (pizza paella) | L | 019, 020, 033 |
| 12 | 026: Valencia look and fireworks | L | 019, 022 |
| **F. Twists and rewards** | | | |
| 13 | 027: sliding equipment | S-M | 020 |
| 14 | 028: blackout with the cook's map | M | 019, 022 |
| 15 | 029: limited stock and restocking | M | 018, 019, 020 |
| 16 | 030: dark kitchen and charging stations | M | 015, 019 |
| 17 | 031: skins | S-M plus art | 019 |
| 18 | 032: difficulty and star balancing | M | All cities |
| 19 | 034: keep the truck moving (hot pizzas, rival gang) | L | 018 |
| 20 | 035: the cook throws things at chasers | M | 033, 034 |
| 21 | 036: police | M-L | 018, 034 |

**The checkpoint after block C** comes with two cities, two pizzas and stars. If that is not fun to replay, the plan changes before Tokyo, Valencia or online are paid for.

## Prototype: the speed-bump flip

**Question:** is it fun when the cook needs the driver to hit a speed bump at the right moment?

- Patties cook one side at a time. A bump throws them up and they land on the other side.
- Too slow: nothing flips. Good speed: they all flip. Too fast: patties fly off the grill and out of the back window, onto the road in front of the driver's camera.
- A bump at the wrong moment flips them back raw or too early.
- The cook can also flip by hand, slowly, one patty at a time, so nobody is stuck when no bump is near.

**Where:** `PizzaCoop/Assets/Prototypes/BurgerGrill/`, a separate test scene in the game project. It is throwaway: story 021 rewrites it.

**Verdict (2026-12-15): the flip is fun, keep it.** Who played and for how long was not noted.

Changed after playing, not played yet: raw patties come from a crate, up to 4 carried as a pile, and go on the grill together so one bump flips them all. Cooked ones come off as a pile. On the counter it never burns, and only a hard bump or a crash costs patties.

## Still to decide

- **Shifts per city.** The plan assumes about 4, so 16 shifts over 4 cities.
- **Couch or online first.** If the game is mostly played online, 015 moves up to right after block B.
- **What "complete" means**: target play time and session length (asked for by story 017).
- **The brief.** `design/game-brief.md` still lists routes, chapters and online as out of scope. Update it once the prototype has a verdict.
