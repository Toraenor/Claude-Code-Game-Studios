# Test Infrastructure

**Engine**: Unity 6.7 LTS (6000.7.0f1)
**Test Framework**: Unity Test Framework 1.9.0 (NUnit)
**CI**: `.github/workflows/tests.yml`
**Setup date**: 2026-12-12

## Directory Layout

The Unity project lives in `PizzaCoop/`. Unity compiles only `Assets/` and `Packages/`,
so unit and integration tests live under the project's test root, not under `tests/`:

```
PizzaCoop/Assets/Tests/
  EditMode/       # Unit tests (formulas, state, logic) — EditModeTests.asmdef
  PlayMode/       # Integration tests in a running scene — PlayModeTests.asmdef
tests/
  smoke/          # Critical path checklist for the /smoke-check gate
```

```
production/qa/
  evidence/       # Screenshot logs and manual test sign-off records
```

> **Manual evidence lives under `production/qa/evidence/`, not `tests/`** — that
> is where every consumer reads it.

## Running Tests

Use the editor executable (`Unity` on `PATH` may be Unity's separate CLI, not the editor).
Close the Unity editor first: it locks the project.

```
"C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe" -batchmode -runTests -projectPath PizzaCoop -testPlatform EditMode -testResults ../test-results/editmode.xml
"C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe" -batchmode -runTests -projectPath PizzaCoop -testPlatform PlayMode -testResults ../test-results/playmode.xml
```

Results go to `test-results/` at the repo root (`../` is relative to `PizzaCoop/`).

Exit **0** when every test passes, **2** when any fails. Exit 1 or 3 is a FAIL too:
1 is a compile error, which writes no results file, and 3 a failed run. So is 4 (an
unknown `-testPlatform`) and any other non-zero exit. Delete the results file before
each run so an old file is never read as a new result. Read the `<test-run>` element of
the results file: `testcasecount="0"` means nothing was compiled or found, which is
**not assessed**, never a pass. Do not add `-quit`; `-runTests` exits by itself. An Edit
Mode run never runs the tests in `PizzaCoop/Assets/Tests/PlayMode/`.

**The Test Framework package must be installed** (`com.unity.test-framework` in
`PizzaCoop/Packages/manifest.json`). Without it, `-runTests` hangs instead of failing.

A test assembly cannot see code in the default `Assembly-CSharp`: when the game's
scripts exist, give them an `.asmdef` (e.g. `PizzaCoop/Assets/Scripts/Game.asmdef`) and
add its name to `references` in both test `.asmdef` files.

## Test Naming

Unity: class `[System]Tests` in `[System]Tests.cs`, method `[Scenario]_[Expected]`
— `CombatTests.cs` → `BaseAttack_ReturnsExpectedDamage()`.
`SanityTests.cs` is a placeholder proving the runner works: delete it once real tests exist.

## Story Type → Test Evidence

| Story Type | Required Evidence | Location |
|---|---|---|
| Logic | Automated unit test — must pass | `PizzaCoop/Assets/Tests/EditMode/[system]/` |
| Integration | Integration test OR playtest doc | `PizzaCoop/Assets/Tests/PlayMode/[system]/` |
| Visual/Feel | Screenshot + lead sign-off | `production/qa/evidence/` |
| UI | Retained screenshot of each screen touched | `production/qa/evidence/` |
| Config/Data | Smoke check pass | `production/qa/smoke-*.md` |

## CI

Tests run automatically on every push to `main` and on every pull request. A failed
test suite blocks merging. CI needs a `UNITY_LICENSE` secret in the GitHub repository
settings: it is not set up by this repo.
