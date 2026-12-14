using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Applies an <see cref="AtmospherePreset"/> to the scene: the sun, the gradient sky, trilight ambient and fog
/// (art bible section 2). Lives on the Atmosphere prefab; <see cref="Blend"/> moves smoothly to another mood.
/// </summary>
[ExecuteAlways]
public class Atmosphere : MonoBehaviour
{
    [SerializeField] private AtmospherePreset _preset;
    [SerializeField] private Light _sun;
    [SerializeField] private Material _skyMaterial;

    private Material _skyInstance;
    private AtmospherePreset _from, _to;
    private float _blendTime, _blendDuration;
    private AtmospherePreset _scratch;

    private void OnEnable()
    {
        if (_preset == null || _sun == null || _skyMaterial == null)
        {
            Debug.LogError("Atmosphere: preset, sun or sky material is empty. Use the Atmosphere prefab in Assets/Prefabs.", this);
            enabled = false;
            return;
        }
        _skyInstance = new Material(_skyMaterial) { hideFlags = HideFlags.HideAndDontSave };
        _scratch = ScriptableObject.CreateInstance<AtmospherePreset>();
        _scratch.hideFlags = HideFlags.HideAndDontSave;
        Apply(_preset);
    }

    private void OnDisable()
    {
        Release(_skyInstance);
        Release(_scratch);
    }

    /// <summary>Moves to another mood over the given seconds (0 = at once).</summary>
    public void Blend(AtmospherePreset target, float seconds)
    {
        if (target == null || !enabled) return;
        if (seconds <= 0f) { Apply(target); _to = null; return; }
        _from = Snapshot();
        _to = target;
        _blendTime = 0f;
        _blendDuration = seconds;
    }

    private static void Release(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }

    private void Update()
    {
        if (_to == null || !Application.isPlaying) return;
        _blendTime += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, _blendTime / _blendDuration);
        Lerp(_from, _to, t);
        Apply(_scratch);
        if (_blendTime >= _blendDuration) _to = null;
    }

    private AtmospherePreset Snapshot()
    {
        AtmospherePreset copy = ScriptableObject.CreateInstance<AtmospherePreset>();
        copy.hideFlags = HideFlags.HideAndDontSave;
        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(_scratch), copy);
        return copy;
    }

    private void Lerp(AtmospherePreset a, AtmospherePreset b, float t)
    {
        _scratch.sunAngles = Vector2.Lerp(a.sunAngles, b.sunAngles, t);
        _scratch.sunColor = Color.Lerp(a.sunColor, b.sunColor, t);
        _scratch.sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t);
        _scratch.skyHorizon = Color.Lerp(a.skyHorizon, b.skyHorizon, t);
        _scratch.skyMid = Color.Lerp(a.skyMid, b.skyMid, t);
        _scratch.skyZenith = Color.Lerp(a.skyZenith, b.skyZenith, t);
        _scratch.skyGround = Color.Lerp(a.skyGround, b.skyGround, t);
        _scratch.sunGlow = Color.Lerp(a.sunGlow, b.sunGlow, t);
        _scratch.ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t);
        _scratch.ambientEquator = Color.Lerp(a.ambientEquator, b.ambientEquator, t);
        _scratch.ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t);
        _scratch.fogColor = Color.Lerp(a.fogColor, b.fogColor, t);
        _scratch.fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t);
    }

    private void Apply(AtmospherePreset p)
    {
        if (p != _scratch) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(p), _scratch);

        _sun.type = LightType.Directional;
        _sun.transform.rotation = Quaternion.Euler(p.sunAngles.x, p.sunAngles.y, 0f);
        _sun.color = p.sunColor;
        _sun.intensity = p.sunIntensity;
        _sun.shadows = LightShadows.Soft;
        RenderSettings.sun = _sun;

        _skyInstance.SetColor("_Horizon", p.skyHorizon);
        _skyInstance.SetColor("_Mid", p.skyMid);
        _skyInstance.SetColor("_Zenith", p.skyZenith);
        _skyInstance.SetColor("_Ground", p.skyGround);
        _skyInstance.SetColor("_SunGlow", p.sunGlow);
        RenderSettings.skybox = _skyInstance;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = p.ambientSky;
        RenderSettings.ambientEquatorColor = p.ambientEquator;
        RenderSettings.ambientGroundColor = p.ambientGround;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = p.fogColor;
        RenderSettings.fogDensity = p.fogDensity;
    }
}
