using UnityEngine;

/// <summary>
/// One lighting mood from art bible section 2: sun, sky gradient, ambient and fog. Data only, edited in the
/// inspector; <see cref="Atmosphere"/> applies it. One asset per game state (free driving, kitchen, delivery...).
/// </summary>
[CreateAssetMenu(fileName = "AtmospherePreset", menuName = "PizzaRush/Atmosphere Preset")]
public class AtmospherePreset : ScriptableObject
{
    [Header("Sun")]
    [Tooltip("Sun rotation in degrees: x is elevation above the horizon, y the heading.")]
    public Vector2 sunAngles = new Vector2(25f, -30f);
    public Color sunColor = new Color(1f, 0.90f, 0.74f);
    [Min(0f)] public float sunIntensity = 0.85f;

    [Header("Sky gradient")]
    public Color skyHorizon = new Color(0.98f, 0.80f, 0.66f);
    public Color skyMid = new Color(0.80f, 0.86f, 0.95f);
    public Color skyZenith = new Color(0.55f, 0.72f, 0.92f);
    public Color skyGround = new Color(0.96f, 0.78f, 0.66f);
    public Color sunGlow = new Color(1f, 0.85f, 0.55f);

    [Header("Ambient (blue-violet shadows, never grey)")]
    public Color ambientSky = new Color(0.62f, 0.70f, 0.88f);
    public Color ambientEquator = new Color(0.78f, 0.66f, 0.70f);
    public Color ambientGround = new Color(0.48f, 0.40f, 0.60f);

    [Header("Fog (carries depth)")]
    public Color fogColor = new Color(0.96f, 0.80f, 0.68f);
    [Min(0f)] public float fogDensity = 0.0065f;
}
