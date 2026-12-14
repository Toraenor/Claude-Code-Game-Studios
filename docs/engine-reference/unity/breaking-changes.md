# Unity 6.3 LTS — Breaking Changes

**Last verified:** 2026-02-13

This document tracks breaking API changes and behavioral differences between Unity 2022 LTS
(likely in model training) and Unity 6.3 LTS (current version). Organized by risk level.

## HIGH RISK — Will Break Existing Code

### Entities/DOTS API Complete Overhaul
**Versions:** Entities 1.0+ (Unity 6.0+)

```csharp
// ❌ OLD (pre-Unity 6, GameObjectEntity pattern)
public class HealthComponent : ComponentData {
    public float Value;
}

// ✅ NEW (Unity 6+, IComponentData)
public struct HealthComponent : IComponentData {
    public float Value;
}

// ❌ OLD: ComponentSystem
public class DamageSystem : ComponentSystem { }

// ✅ NEW: ISystem (unmanaged, Burst-compatible)
public partial struct DamageSystem : ISystem {
    public void OnCreate(ref SystemState state) { }
    public void OnUpdate(ref SystemState state) { }
}
```

**Migration:** Follow Unity's ECS migration guide. Major architectural changes required.

---

### Input System — Legacy Input Deprecated
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: Input class (deprecated)
if (Input.GetKeyDown(KeyCode.Space)) { }

// ✅ NEW: Input System package
using UnityEngine.InputSystem;
if (Keyboard.current.spaceKey.wasPressedThisFrame) { }
```

**Migration:** Install Input System package, replace all `Input.*` calls with new API.

---

### URP/HDRP Renderer Feature API Changes
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: ScriptableRenderPass.Execute signature
public override void Execute(ScriptableRenderContext context, ref RenderingData data)

// ✅ NEW: Uses RenderGraph API
public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
```

**Migration:** Update custom render passes to use RenderGraph API.

---

## MEDIUM RISK — Behavioral Changes

### Addressables — Asset Loading Returns
**Versions:** Unity 6.2+

Asset loading failures now throw exceptions by default instead of returning null.
Add proper exception handling or use `TryLoad` variants.

```csharp
// ❌ OLD: Silent null on failure
var handle = Addressables.LoadAssetAsync<Sprite>("key");
var sprite = handle.Result; // null if failed

// ✅ NEW: Throws on failure, use try/catch or TryLoad
try {
    var handle = Addressables.LoadAssetAsync<Sprite>("key");
    var sprite = await handle.Task;
} catch (Exception e) {
    Debug.LogError($"Failed to load: {e}");
}
```

---

### Physics — Default Solver Iterations Changed
**Versions:** Unity 6.0+

Default solver iterations increased for better stability.
Check `Physics.defaultSolverIterations` if you rely on old behavior.

---

## LOW RISK — Deprecations (Still Functional)

### UGUI (Legacy UI)
**Status:** Deprecated but supported
**Replacement:** UI Toolkit

UGUI still works but UI Toolkit is recommended for new projects.

---

### Legacy Particle System
**Status:** Deprecated
**Replacement:** Visual Effect Graph (VFX Graph)

---

### Old Animation System
**Status:** Deprecated
**Replacement:** Animator Controller (Mecanim)

---

## Platform-Specific Breaking Changes

### WebGL
- **Unity 6.0+**: WebGPU is now the default (WebGL 2.0 fallback available)
- Update shaders for WebGPU compatibility

### Android
- **Unity 6.0+**: Minimum API level raised to 24 (Android 7.0)

### iOS
- **Unity 6.0+**: Minimum deployment target raised to iOS 13

---

## Migration Checklist

When upgrading from 2022 LTS to Unity 6.3 LTS:

- [ ] Audit all DOTS/ECS code (complete rewrite likely needed)
- [ ] Replace `Input` class with Input System package
- [ ] Update custom render passes to RenderGraph API
- [ ] Add exception handling to Addressables calls
- [ ] Test physics behavior (solver iterations changed)
- [ ] Consider migrating UGUI to UI Toolkit for new UI
- [ ] Update WebGL shaders for WebGPU
- [ ] Verify minimum platform versions (Android/iOS)

---

**Sources:**
- https://docs.unity3d.com/6000.0/Documentation/Manual/upgrade-guides.html
- https://docs.unity3d.com/Packages/com.unity.entities@1.3/manual/upgrade-guide.html

## 6.3 LTS → 6.7 LTS

**Last verified:** 2026-12-12 · Source for every item: the official upgrade guide
https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity67
(which covers **6.6 → 6.7 only**). Changes made in 6.4, 6.5 and 6.6 are NOT
SOURCEABLE here: read each release's upgrade guide before upgrading across them.
The tail of the 6.7 guide was not read verbatim on 2026-12-12, so this list may be incomplete.

### Compile errors (will break existing code)
- **Animation:** Playables Delay removed. `SetDelay`, `GetDelay`, `IsDelayed`, `OnBehaviourDelay`, `FrameData.effectiveParentDelay` and `PlayState.Delayed` no longer compile. Replace with a `PlayableBehaviour` that handles the delay.
- **Audio:** obsolete APIs now error. `AudioClip.isReadyToPlay` → `AudioClip.loadState`; `AudioSettings.SetDSPBufferSize` → `AudioSettings.GetConfiguration` / `Reset`. `AudioChorusFilter.feedback` and `AudioReverbFilter.roomRolloffFactor` have no replacement: remove them.
- **Entities:** `PlaybackPolicy` causes compile errors; `PostLoadCommandBuffer` → `RequestSceneLoaded.ImportEntity`.
- **Android:** `TouchScreenKeyboard.Android.consumesOutsideTouches` and `closeKeyboardOnOutsideTap` no longer compile: remove them.
- **Netcode for Entities 7.0.0** leaves the core packages and becomes an independent package: `World` → `NetcodeWorld`, namespace `NetCode` → `Netcode`.
- **Netcode for GameObjects 3.0.0** "now requires Unity 6.7 or later" and renames assemblies and types.

### Behavioral and platform changes
- **Package Manager:** Unity creates `ProjectSettings/PackageManager.policy`. Commit it.
- **Diagnostics:** for projects linked to Unity Cloud, data collection is enabled by default, and the setting moves from Project Settings to each build profile.
- **Windows:** the C runtime now links dynamically (setting: "Copy Visual C++ runtime libraries").
- **iOS/tvOS:** minimum OS version is 16.0.
- **Navigation:** `UnityEngine.Experimental.AI` is obsolete (warnings, not errors): use `Unity.AI.Navigation.LowLevel`; `NavMeshQuery` → `NavWorld`. Guard multi-version code with `UNITY_6000_7_OR_NEWER`.

### NOT SOURCEABLE for 6.7 (check the pages before relying on these)
- Render Graph, URP Compatibility Mode and Built-in Render Pipeline changes
- Input System changes
- Scripting: CoreCLR, domain reload, `InstanceID` → `EntityId`
- Web and WebGPU changes
- Unity Test Framework changes
