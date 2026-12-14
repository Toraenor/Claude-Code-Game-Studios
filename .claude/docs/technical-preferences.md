# Technical Preferences

<!-- project.yaml at the repo root is the machine-readable source of truth for
     engine, specialists, naming, performance, platform, and testing.framework.
     This file is the human-readable LEGACY FALLBACK: agents and skills resolve
     each key from project.yaml first and fall back here only when the
     project.yaml key is absent. /setup-engine dual-writes both.
     Forbidden patterns and allowed libraries are NOT migrated — they live only
     in this file. Populated by /setup-engine; updated as decisions are made. -->

## Engine & Language

- **Engine**: Unity 6.7 LTS (6000.7.0f1)
- **Language**: C#
- **Rendering**: URP
- **Physics**: PhysX

## Input & Platform

<!-- Written by /setup-engine. Read by /ux-design, /ux-review, /test-setup, /team-ui, and /dev-story -->
<!-- to scope interaction specs, test helpers, and implementation to the correct input methods. -->

- **Target Platforms**: PC (Windows)
- **Input Methods**: Gamepad, Keyboard/Mouse
- **Primary Input**: Gamepad
- **Gamepad Support**: Full
- **Touch Support**: None
- **Platform Notes**: Two players on one screen (split screen): each player joins with their own device (a gamepad or the keyboard and mouse); one keyboard can host both seats. All UI must work with a gamepad (d-pad navigation, no hover-only interactions). Online co-op needs a server and is not set up yet.

## Naming Conventions

- **Classes**: PascalCase (e.g., `PlayerController`)
- **Variables**: Public fields/properties PascalCase (e.g., `MoveSpeed`); private fields _camelCase (e.g., `_moveSpeed`)
- **Signals/Events**: PascalCase `On<Event>` (e.g., `OnPizzaBoxed`)
- **Files**: PascalCase matching the class (e.g., `PlayerController.cs`)
- **Scenes/Prefabs**: PascalCase (e.g., `KitchenTruck.prefab`)
- **Constants**: PascalCase or UPPER_SNAKE_CASE (unverified against docs/engine-reference/unity/)
- **Methods**: PascalCase (e.g., `TakeDamage()`)

## Performance Budgets

- **Target Framerate**: 60 fps
- **Frame Budget**: 16.6 ms (split-screen renders two views, so budget both cameras together)
- **Draw Calls**: 2,000 batches per frame across both views (default; adjust after profiling on target hardware)
- **Memory Ceiling**: 4 GB (default; adjust after profiling on target hardware)

## Testing

- **Framework**: Unity Test Framework (NUnit): Edit Mode tests in `PizzaCoop/Assets/Tests/EditMode/`, Play Mode tests in `PizzaCoop/Assets/Tests/PlayMode/` (the Unity project lives in `PizzaCoop/`)
- **Minimum Coverage**: [TO BE CONFIGURED]
- **Required Tests**: Balance formulas, gameplay systems, networking (if applicable)

## Forbidden Patterns

<!-- Add patterns that should never appear in this project's codebase -->
- **Raw game scripts in a scene.** Every scene object carrying one of the game's own MonoBehaviours is a prefab instance from `Assets/Prefabs/`; scenes set only scene links and placement as overrides. Never `AddComponent<OurScript>()` onto a bare scene object. Full rule: `.claude/rules/unity-prefabs.md`.
- **Hard-coded input bindings.** Never write binding strings (`"<Keyboard>/..."`) in code: actions live in `Assets/Input/PizzaRushControls.inputactions` and scripts take `InputActionReference` fields set on the prefab.

## Allowed Libraries / Addons

<!-- Add approved third-party dependencies here -->
- [None configured yet — add as dependencies are approved]

## Architecture Decisions Log

<!-- Quick reference linking to full ADRs in docs/architecture/ -->
- [No ADRs yet — use /architecture-decision to create one]

## Engine Specialists

<!-- Written by /setup-engine when engine is configured. -->
<!-- Read by /code-review, /architecture-decision, /architecture-review, and team skills -->
<!-- to know which specialist to spawn for engine-specific validation. -->

- **Primary**: unity-specialist
- **Language/Code Specialist**: unity-specialist (C# review — primary covers it)
- **Shader Specialist**: unity-shader-specialist (Shader Graph, HLSL, URP/HDRP materials)
- **UI Specialist**: unity-ui-specialist (UI Toolkit UXML/USS, UGUI Canvas, runtime UI)
- **Additional Specialists**: unity-dots-specialist (ECS, Jobs system, Burst compiler), unity-addressables-specialist (asset loading, memory management, content catalogs)
- **Routing Notes**: Invoke primary for architecture and general C# code review. Invoke DOTS specialist for any ECS/Jobs/Burst code. Invoke shader specialist for rendering and visual effects. Invoke UI specialist for all interface implementation. Invoke Addressables specialist for asset management systems.

### File Extension Routing

<!-- Skills use this table to select the right specialist per file type. -->
<!-- If a row says [TO BE CONFIGURED], fall back to Primary for that file type. -->

| File Extension / Type | Specialist to Spawn |
|-----------------------|---------------------|
| Game code (.cs files) | unity-specialist |
| Shader / material files (.shader, .shadergraph, .mat) | unity-shader-specialist |
| UI / screen files (.uxml, .uss, Canvas prefabs) | unity-ui-specialist |
| Scene / prefab / level files (.unity, .prefab) | unity-specialist |
| Native extension / plugin files (.dll, native plugins) | unity-specialist |
| General architecture review | unity-specialist |
