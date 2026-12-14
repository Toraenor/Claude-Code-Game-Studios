# Unity Engine — Version Reference

| Field | Value |
|-------|-------|
| **Engine Version** | Unity 6.7 LTS (editor 6000.7.0f1) |
| **Installed at pin time** | 6000.7.0f1 — matches the pin (probed 2026-12-12: `C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe -version`). 6000.3.12f1 is also installed. |
| **Release Date** | December 9, 2026 (https://unity.com/blog/unity-6.7-lts-is-now-available) |
| **Latest editor on the pinned line** | NOT SOURCEABLE — no final build string or date stated at the 6.7 blog or what's-new page; 6000.7.0f1 is the installed editor, not a sourced release fact |
| **Project Pinned** | 2026-12-12 (was 6.3 LTS, pinned 2026-02-13) |
| **Last Docs Verified** | 2026-12-12 (6.7 LTS release, upgrade guide 6.6 → 6.7); 2026-10-17 (6.0–6.6 timeline); 2026-02-13 (rest of directory) |
| **LLM Knowledge Cutoff** | May 2025 |
| **Risk Level** | HIGH — 6.7 LTS shipped after every model's training data |

## Knowledge Gap Warning

May 2025 is a floor for every model the studio runs on: a newer model may know more, but check this folder first.

The LLM's training data likely covers Unity up to ~2022 LTS (2022.3). The entire
Unity 6 release series (formerly Unity 2023 Tech Stream) introduced significant
changes that the model does NOT know about. Always cross-reference this directory
before suggesting Unity API calls.

## Installed-Version Gap Warning

The warning above is one-directional — it covers the **model** knowing less than
this pin. The reverse gap is real and `/setup-engine` §3 creates it deliberately
("pin the newer one and upgrade later"): this reference can sit **ahead of the
installed editor**, and an agent citing it correctly then emits APIs that do not
compile locally. **Check `Installed at pin time` above before trusting a
version-qualified claim** — `NOT DETERMINED` means the gap is unknown, not absent.

## Post-Cutoff Version Timeline

| Version | Release | Risk Level | Key Theme |
|---------|---------|------------|-----------|
| 6.2 | Aug 2025 | MEDIUM | Supported Update release: Unity AI (beta) in the Editor, Mesh LOD, World Space UI for UI Toolkit, Graph Toolkit, Android XR hand mesh |
| 6.3 LTS | Dec 2025 | HIGH | First LTS since 6.0 (two years of support): Platform Toolkit, Nintendo Switch 2 support, Android XR, desktop screen reader support, Shader Build Settings |

## Unity 6.7 LTS (the current pin)

Re-pinned 2026-12-12 from 6.3 LTS. Sourced facts, each with its page:

- "Unity 6.7 LTS is available today", blog dated Dec 9, 2026; two years of
  bug-fix patches and critical platform updates as an LTS
  (https://unity.com/blog/unity-6.7-lts-is-now-available). Exact end-of-support
  date: NOT SOURCEABLE — not stated there or at https://unity.com/releases/unity-6/support,
  which on 2026-12-12 still named 6.3 LTS as the latest LTS (stale).
- Headline features: Project Auditor, Surface Cache GI, Neural Texture
  Compression, Unity CLI; fast Enter Play Mode is the default for new projects;
  Dictionary fields serialize natively; a Steam build profile (same blog).
- Bridge to Unity 7: "Unity 6.7 LTS carries the foundations of Unity 7, most
  notably the move toward our CoreCLR implementation"; Unity 7 arrives "in early
  2027"; Project Auditor flags code that relies on Mono-specific behavior (same blog).
  In Unity 7 "traditional domain reloads go away entirely" — that is Unity 7, not 6.7.
- What's new since 6.6 (https://docs.unity.com/en-us/engine/6000.7/manual/whats-new/unity67):
  2D Physics Core package (`com.unity.2d.physics`), Character Controller becomes a
  core package, GTAO is the default URP ambient occlusion, GPU Resident Drawer
  analysis tools, Headless Linux Editor in Docker, Unity Collections becomes a
  built-in module. The docs list 6000.6 as Unsupported.
- The official upgrade guide covers 6.6 → 6.7 only
  (https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity67);
  a direct 6.3 LTS → 6.7 path is NOT SOURCEABLE. Its changes are in
  `breaking-changes.md` and `deprecated-apis.md` under "6.3 LTS → 6.7 LTS".
- Partly unread: the tail of the what's-new page and of the upgrade guide were
  not read verbatim on 2026-12-12. Rendering (Render Graph, Compatibility Mode,
  Built-in RP), Input System, scripting (CoreCLR, InstanceID → EntityId), Web
  and Test Framework changes for 6.7 are therefore NOT SOURCEABLE here: check
  those pages before relying on any 6.7-specific API in these areas.

## Releases Between 6.3 LTS and 6.7 LTS (6.4 to 6.6)

These Supported Update releases shipped between the old pin and the new one.
Their themes come from the 2026-10-17 check below; their APIs are not
documented in this directory, so treat any 6.4–6.6 API as unconfirmed until
checked against Unity's docs. 6.0 LTS support ended in October 2026.

| Version | Release | Status (2026-10-17) | Key Theme |
|---------|---------|---------------------|-----------|
| 6.4 | Mar 2026 | Reached end of life | ECS (Entities, Collections, Mathematics, Entities Graphics) ships as Core packages, Project Auditor built into the Editor, DirectStorage on Windows, `EntityId` replaces `InstanceID`, URP Compatibility Mode removed in favor of Render Graph |
| 6.5 | Jun 2026 | Reached end of life | Entity unification (`InstanceID` to `EntityId`), Editor Lifecycle API toward a CoreCLR Editor, 2D (custom lights and shadows, `RenderSprite` API, Physics Core 2D), on-tile post-processing for mobile, Built-In Render Pipeline deprecated |
| 6.6 | Sep 2026 | Supported until 6.7 ships | Final supported release of the Unity 6 family: Play Mode skips domain reloads by default for new projects, Content Directories, Build Analysis window, WebGPU as a production Web option |
| 6.7 LTS | Dec 9, 2026 | **Current pin** (2026-12-12) | See "Unity 6.7 LTS (the current pin)" above. Betas before release: 6000.7.0b1 on Sep 17, 2026, 6000.7.0b5 on Oct 15, 2026 |

Dates and status, verified 2026-10-17: 6.4 (announced Mar 17, 2026; editor
6000.4.0f1 Mar 18) https://discussions.unity.com/t/unity-6-4-is-now-available/1713245
and https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity64; 6.5
(Jun 15, 2026) https://discussions.unity.com/t/unity-6-5-is-now-available/1723176
and https://docs.unity.com/en-us/engine/6000.5/manual/whats-new/unity65; 6.6
(editor 6000.6.0f1 Aug 31, announced Sep 1, 2026, latest 6000.6.6f1 Oct 15)
https://discussions.unity.com/t/unity-6-6-is-now-available/1735357. The 6.4 and
6.5 threads carry the banner "This supported release has reached end of life"
(6.4 points to 6.5 or above, 6.5 to 6.6 or above); the 6.6 post says it is
supported "until the next release - in this case 6.7 - arrives" and that it
"brings you one step closer to the 6.7 LTS". Editor versions and release dates
come from Unity's release API
https://services.api.unity.com/unity/editor/release/v1/releases (6.3 LTS first
editor 6000.3.0f1 on Dec 3, 2025; latest 6000.3.26f1 on Oct 8, 2026). Upgrading
the pin is a decision for when 6.7 LTS ships and `/setup-engine` re-pins; until
then new projects stay on 6.3 LTS.

## Unity 6 Releases Before the Cutoff

These two predate the May 2025 cutoff, so they are not post-cutoff. The Knowledge
Gap Warning above still applies to them: treat their APIs as unconfirmed until
checked against this directory.

| Version | Release | Risk Level | Key Theme |
|---------|---------|------------|-----------|
| 6.0 LTS | Oct 2024 | HIGH | Unity 6 launch: GPU Resident Drawer, Render Graph for URP, multiplayer workflows, mobile web, new Update release type |
| 6.1 | Apr 2025 | MEDIUM | First Supported Update release: URP Deferred+ path, Variable Rate Shading, Project Auditor, WebGPU for Unity Web, foldable/large-screen Android |

Release dates verified 2026-10-17 against Unity's announcements: 6.0
(Oct 17, 2024) https://unity.com/blog/introducing-unity-6-launch, 6.1
(Apr 24, 2025) https://unity.com/blog/unity-6-1-is-now-available, 6.2
(Aug 12, 2025) https://discussions.unity.com/t/6-2-is-now-available/1677060,
6.3 LTS (Dec 4, 2025) https://unity.com/blog/unity-6-3-lts-is-now-available.
Support windows: https://unity.com/releases/unity-6/support (6.0 LTS through
October 2026, 6.3 LTS until December 2027).

## Major Changes from 2022 LTS to Unity 6.3 LTS

### Breaking Changes
- **Entities/DOTS**: Major API overhaul in Entities 1.0+, complete redesign of ECS patterns
- **Input System**: Legacy Input Manager deprecated, new Input System is default
- **Rendering**: URP/HDRP significant upgrades, SRP Batcher improvements
- **Addressables**: Asset management workflow changes
- **Scripting**: C# 9 support, new API patterns

### New Features (Post-Cutoff)
- **DOTS**: Production-ready Entity Component System (Entities 1.3+)
- **Graphics**: Enhanced URP/HDRP pipelines, GPU Resident Drawer
- **Multiplayer**: Netcode for GameObjects improvements
- **UI Toolkit**: Production-ready for runtime UI (replaces UGUI for new projects)
- **Async Asset Loading**: Improved Addressables performance
- **Web**: WebGPU support

### Deprecated Systems
- **Legacy Input Manager**: Use new Input System package
- **Legacy Particle System**: Use Visual Effect Graph
- **UGUI**: Still supported, but UI Toolkit recommended for new projects
- **Old ECS (GameObjectEntity)**: Replaced by modern DOTS/Entities

## Verified Sources

- Official docs: https://docs.unity3d.com/6000.0/Documentation/Manual/index.html
- Unity 6 release: https://unity.com/releases/unity-6
- Unity 6.0 launch: https://unity.com/blog/introducing-unity-6-launch
- Unity 6.1 announcement: https://unity.com/blog/unity-6-1-is-now-available
- Unity 6.2 announcement: https://discussions.unity.com/t/6-2-is-now-available/1677060
- Unity 6.3 LTS announcement: https://unity.com/blog/unity-6-3-lts-is-now-available
- Migration guide: https://docs.unity3d.com/6000.0/Documentation/Manual/upgrade-guides.html
- Unity 6 support: https://unity.com/releases/unity-6/support
- Unity 6.4 announcement: https://discussions.unity.com/t/unity-6-4-is-now-available/1713245
- Unity 6.5 announcement: https://discussions.unity.com/t/unity-6-5-is-now-available/1723176
- Unity 6.6 announcement: https://discussions.unity.com/t/unity-6-6-is-now-available/1735357
- Editor release API: https://services.api.unity.com/unity/editor/release/v1/releases
- C# API reference: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/index.html
- Unity 6.7 LTS announcement: https://unity.com/blog/unity-6.7-lts-is-now-available
- What's new in 6.7: https://docs.unity.com/en-us/engine/6000.7/manual/whats-new/unity67
- Upgrade guide 6.6 → 6.7: https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity67
