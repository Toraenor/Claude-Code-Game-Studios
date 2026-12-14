# Story 017: Brainstorm — how the game grows from one 5-minute run into a complete game

> **Epic**: Pizza Rush 3D
> **Status**: Ready
> **Layer**: Design
> **Type**: Design (discovery; no game code)
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Today the game is one city, six deliveries, one timer: a run lasts about 5 minutes and then there is nothing new to do. The brief already parks the ways out under "Out of scope" ("New shared tools chapter by chapter → grow it", "A career of routes or cups → grow it", "Truck upgrades and tuning → add it as a feature"). This story decides **which way the game grows** before any of it is built.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: LOW (design only)
**Engine Notes**: none; costs are estimated against what is built (city generator `CityBuilder`, route builder, hazards, orders and recipes in data assets, `GameRun`).

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## The question

**What makes two friends want to play a second, tenth and fiftieth run, and how long is "complete"?** The answer must keep the game's core: one drives, one cooks, the road's physics wrecks the kitchen, and the fun is the shouting between the two.

## Starting ideas (fuel, not the answer)

Grouped so the brainstorm compares whole directions, not features one by one:

1. **More places**: several maps or neighbourhoods, each with its own road character and hazards (hills and hairpins, a harbour with cranes and fish, a snowy town with ice, a market day with crowds, a construction zone, a beach). Built from the existing city/route generators with new themes and hazards.
2. **A campaign of shifts**: a career as "days" or "weeks" at the pizzeria, each shift a short level with its own goal, unlocking the next map, recipes and hazards; stars per shift; a final big event (a wedding with 20 pizzas, a pizza-festival race).
3. **More in the kitchen**: new recipes, ingredients and stations unlocked over time (cutting board, fryer, drinks, desserts, a second oven), so the cook's job grows as the driver's does; the brief's "new shared tools chapter by chapter".
4. **Modifiers and twists**: rain, night, rush hour, a broken door that swings open, a tilted floor, a passenger who must not be spilled, a VIP order, a police chase, a fragile wedding cake. Cheap variety on the same maps.
5. **Truck and kitchen progression**: earn tips, buy upgrades (suspension, tyres, a sticky counter, a lid on the oven), cosmetics (paint, hats, horns). Careful: upgrades that remove the chaos remove the game.
6. **Replay modes**: endless shift (deliver until the clock wins), daily challenge with a seed shared by everyone, time attack and leaderboards (needs online, see stories 015 and 016), a "perfect run" challenge per map.
7. **Customers and story**: recurring characters at the destinations (the impatient grandma, the gym bro who wants triple cheese) with small reactions and running jokes, giving a reason to come back to each map.
8. **Co-op depth**: role swap mid-run, a third player on a scooter, versus mode (two trucks, two kitchens), a sabotage mode.

## Acceptance Criteria

- [ ] **Target written down.** A one-paragraph answer to "what is a complete Pizza Rush": target play time for a first completion (e.g. 3 to 6 hours), a replay hook after it, the session length (how long one sitting is), and who plays it (couch friends, online friends, family). Agreed with the person.
- [ ] **Brainstorm run** with the person, using the starting ideas above and any new ones, with the `game-designer`, `creative-director` and `level-designer` agents' input (and `economy-designer` if progression or currency is on the table). At least 3 complete **directions** come out of it (a direction = a progression structure + its content types + its replay hook), not a loose feature list.
- [ ] **Each direction is scored** in one table on: fits the core (driver and cook both get more to do, physics chaos stays central); hours of content it gives per unit of work; reuse of what is built (generators, hazards, recipes, data assets); production cost (S/M/L/XL, art and audio included); risk; whether it needs online (stories 015/016); what it adds to the first 5 minutes vs. hour 3.
- [ ] **The person picks one direction** (or a combination) and the choice and the reasons are recorded. The rejected directions stay in the document with why, so they are not reopened by accident.
- [ ] **Paper or quick prototype of the riskiest part** of the chosen direction (e.g. a second map theme blocked out with the generator, or one modifier hacked into a run), played by the person, with a one-paragraph verdict: proceed, change, or drop. Throwaway code stays out of the game's code (prototype folder or a branch), unless the person keeps it.
- [ ] **Brief updated.** `design/game-brief.md` gains the chosen structure: what the player progresses through, what unlocks when, the content list for the complete game (maps, recipes, hazards, modifiers, modes) with counts, and the "Out of scope" lines that the choice settles are moved or removed. Since the project is at `workflow: minimal`, the brief stays the design record; if the expansion is large enough to need GDDs, say so and propose the switch to `standard` instead of quietly writing GDDs.
- [ ] **Follow-up stories proposed.** The chosen direction is broken into an ordered list of stories (a first playable slice first: e.g. "second map + map select" or "shift 1 to 3 of the campaign"), each with a one-line goal and size, ready for `/create-stories`. Not written as full stories here.
- [ ] **Avoid list respected.** Nothing chosen copies Overcooked's or Cuphead's names, art, characters, interface or level structure (the brief's Avoid); where a direction is close to Overcooked's campaign shape, the document says what makes ours different.

---

## Implementation Notes

- Output document: `design/expansion/expansion-directions.md` (the target, the directions, the scoring table, the choice, the prototype verdict, the follow-up story list).
- Run it as a conversation, not a report: ask the person what they enjoyed and what got boring in their own playtests first; their answer narrows the directions more than any list.
- Look at what the brief's First minute and Challenge promise (country road, escalating hazards, ramps in the last third): a progression that escalates the same way over many runs is the natural shape; check it against the score table rather than assuming it.
- Cost honestly: every new map means models (story 010/011 style), hazards, lighting in the Storybook Cel style, audio (story 014) and testing. A modifier on an existing map is a fraction of that.
- Useful skills: `/brainstorm` for divergent ideas (it is aimed at whole concepts, so frame it as "directions to grow this game"), `/quick-design` for small rule specs, `/create-stories` for the follow-ups, `/scope-check` once the choice is made.

---

## Out of Scope

- Building any of it (code, models, maps) beyond the throwaway prototype of the riskiest part.
- Monetisation, store pricing, DLC plans (a release story).
- Online features themselves (stories 015, 016); this story only notes which directions depend on them.

---

## Files

*To come*:
- design/expansion/expansion-directions.md
- design/game-brief.md (updated with the chosen structure and content list)
- prototypes/expansion-*/ (throwaway, if a prototype is built)

## QA Test Cases

*N/A — design story; no qa-lead specs at this tier*

---

## Test Evidence

**Story Type**: Design
**Required evidence**: `design/expansion/expansion-directions.md` with the person's recorded choice; the prototype verdict (and a screenshot in `production/qa/evidence/story-017-expansion-brainstorm/` if a prototype was played); the updated brief; the follow-up story list.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: none (the 5-minute game is built). Helpful but not required: playtest notes from the alpha.
- Unlocks: the stories for the chosen direction. Its choice also tells stories 015/016 how much online matters (daily seeds and leaderboards need it; a couch campaign does not).

## Calls beyond the design
- The decision is the person's; agents propose and score, they do not pick · 2026-12-15
