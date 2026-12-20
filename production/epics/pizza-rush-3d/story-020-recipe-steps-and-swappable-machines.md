# Story 020: Multi-step recipes and swappable machines

> **Epic**: Pizza Rush 3D
> **Status**: In Progress
> **Layer**: Core
> **Type**: Logic + Integration
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-20

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Ingredients can need work before they go on a pizza (cut, grill, roll), done on machines, and each kitchen can have its own machines and layout.

**Why**: Every city brings one machine. Without this, each one would be hard-wired into the kitchen, as the grill prototype had to do by reaching into private code.

**The rule that protects the game: every machine must react to how the driver drives.** A machine cannot be added without deciding what a bump, a turn or a brake does to it.

**What changes in the code** (found by reading it):
- `Ingredient` is a fixed list in code (Dough, Sauce, Cheese, Pepperoni, Mushrooms). Colours sit in an array in the same order, and the pizza prefab has one child per topping, found by name.
- `StationKind` is a fixed list too. `Kitchen.Plan` decides every action for every station in one method, and `Kitchen.Awake` expects exactly one counter, oven, trash and rack.
- `KitchenPhysics` knows the oven by name (`EjectOven`).
- The stations are children of the kitchen prefab mounted on the truck, so the layout is the same everywhere.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: LOW
**Engine Notes**: ScriptableObjects and prefab variants. Dictionary fields now serialize natively in 6.7, but check `docs/engine-reference/unity/` before using it.

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

**Sequencing**: can start now. It does not need the prototype's verdict: every city needs machines, whatever happens to the grill. It can be built before or after 019; the shift asset gets its kitchen field from whichever comes second.

---

## Acceptance Criteria

- [ ] **Ingredients are data assets**: a fixed id, a name, a colour, and how they look loose and on a pizza. A new ingredient needs no code.
- [ ] **A prepared ingredient is an ingredient of its own.** "Sliced mushrooms" is its own asset, made from "mushrooms" by a machine. A recipe stays a plain list of what must be on the pizza.
- [ ] **A machine is a component with one contract**: what it offers the cook right now (the prompt and the action), what it does as time passes, what it holds, and how it reacts to the truck's push. The kitchen asks its machines and does not know their types.
- [ ] **The oven uses that contract.** Baking, burning, the progress bar and being thrown off in a hard hit work exactly as before.
- [ ] **Layouts are prefabs.** A kitchen layout holds its bins and machines and is placed in the truck when the run starts. Two layouts can be swapped by changing one link. A layout that misses something required (counter, trash, rack) reports it clearly.
- [ ] **A first new machine proves it: the cutting board**, in a test layout only. Put mushrooms on it, press Act 3 times to slice them, take the slices. Walking away keeps the progress. A hard turn slides the item on the board and interrupts the slicing. Only an obstacle or a crash knocks it off, as story 033 says, and then the progress is lost.
- [ ] **The order board shows tickets, Overcooked style** (changed by the user, 2026-12-20). Each order is a ticket in the panel on the right: its name (a picture later), the time left as a bar, and its ingredients as icons only. A prepared ingredient has an icon of its own (sliced mushrooms look different from mushrooms). Icons differ by shape, never by colour alone. No chain of steps is shown.
- [ ] **The basics do not change.** Take, place and box still use the one Act button. Prompts say only what the button does.
- [ ] **Naples plays exactly as before**: the same 4 recipes, layout, timings and messages.
- [ ] **Tests pass.** Edit-mode: the machine contract on the oven and the board (load, progress, finish, take, jolt), a recipe with a prepared ingredient, every recipe can be made in its layout (no missing bin or machine). Play-mode: slice, top, bake, box in the test layout. The existing suites still pass.
- [ ] **Look.** Screenshots of the test layout, the board half-way, and the order board with a chain.

---

## Implementation Notes

- **Order of work**: ingredients to assets with everything still working; then the machine contract with the oven moved onto it; then layouts; then the board. Run the suites after each step.
- `KitchenPhysics` already computes the push each step. Pass it to every machine instead of asking for the oven.
- `Kitchen.Plan` keeps its priority order (what is held, what is near). Machines offer an action; the kitchen still picks one, so two machines side by side never fight.
- Prepared toppings need a look on the pizza. Give each ingredient its own small prefab placed on the pizza instead of a named child per topping.
- Keep reads of the truck's push, held item and loose items in the contract. If the grill needed reflection for it, the contract must offer it.
- Saved assets hold ingredients as numbers today: convert `KitchenTuning.asset` with a one-time editor step and check the 4 recipes after it.
- The grill prototype uses this code. If its playtest has not happened yet, keep it working.

---

## Out of Scope

- The grill, the rolling mat and the paella pan (stories 021, 023, 025).
- Machines that slide (story 027) and limited stock (story 029).
- Rearranging the kitchen as a player.
- Final models for the cutting board; a simple one in the game's style is enough.

---

## Files

- PizzaCoop/Assets/Scripts/Kitchen/ (new): IngredientDefinition.cs, KitchenMachine.cs, OvenMachine.cs, KitchenLayout.cs, CuttingBoard.cs, CuttingBoardTuning.cs
- PizzaCoop/Assets/Scripts/Kitchen/Kitchen.cs, KitchenPhysics.cs, KitchenStation.cs, KitchenTuning.cs, Orders.cs, PizzaItem.cs
- PizzaCoop/Assets/Scripts/UI/OrderBoard.cs (order tickets: name, status, time bar, ingredient icons), CookPrompt.cs
- PizzaCoop/Assets/Editor/KitchenSceneBuilder.cs, RealModelsBuilder.cs, IngredientIconBuilder.cs (new)
- PizzaCoop/Assets/Textures/Icons/Ingredients/ (new: one 128 px icon per ingredient, sliced mushrooms their own)
- PizzaCoop/Assets/Data/Ingredients/ (new, 6 assets), CuttingBoardTuning.asset, CuttingTestKitchenTuning.asset (new); KitchenTuning.asset (converted)
- PizzaCoop/Assets/Prefabs/Layouts/NaplesLayout.prefab, TestCuttingLayout.prefab, Machines/CuttingBoard.prefab, Toppings/ (5), KitchenIngredientSliced.prefab (new); Kitchen.prefab, KitchenPizza.prefab
- PizzaCoop/Assets/Materials/BoardBarFill.mat, CuttingBoardWood.mat, SlicedMushroom.mat (new)
- PizzaCoop/Assets/Scenes/MachineTest.unity (new, not in the build list)
- PizzaCoop/Assets/Prototypes/BurgerGrill/: BurgerGrill.cs, BurgerGrillTuning.cs, PattyStacks.cs, Editor/BurgerGrillSceneBuilder.cs, Tests/BurgerGrillTests.cs, BurgerGrillTuning.asset, BurgerKitchenTuning.asset, BurgerGrill.prefab, PattyCrate.prefab, BurgerGrillTest.unity (rebuilt)
- PizzaCoop/Assets/Tests/EditMode/ (new): IngredientAssetTests.cs, KitchenMachineTests.cs, KitchenLayoutTests.cs, CuttingBoardTests.cs, TestKitchenHost.cs; OrderListTests.cs
- PizzaCoop/Assets/Tests/PlayMode/MachineLayoutTests.cs (new); KitchenKnockTests.cs, RunFixture.cs

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Logic + Integration
**Required evidence**: the tests above, the screenshots in `production/qa/evidence/story-020-recipe-steps-and-swappable-machines/`, and a note that a full Naples run was played and felt unchanged.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-003-cooking-in-the-truck-kitchen.md`, `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md` (complete)
- Unlocks: 021, 023, 025 (each city's machine), 027

## Calls beyond the design
- A prepared ingredient is its own ingredient, instead of one ingredient with states · 2026-12-15
- The cutting board is built here to prove the system and enters the game with Tokyo (story 023) · 2026-12-15
- Slicing takes 3 presses · to tune by playing · 2026-12-15
