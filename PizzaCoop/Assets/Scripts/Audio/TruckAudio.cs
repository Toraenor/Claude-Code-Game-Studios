using UnityEngine;

/// <summary>
/// The truck's sound: an engine loop whose pitch and volume follow the speed, and one-shots for crashes, bumps,
/// landings and a denied boost. Lives on the GameTruck prefab; reacts to the truck's own events.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class TruckAudio : MonoBehaviour
{
    [Tooltip("Scene link or prefab child: the truck whose speed drives the engine.")]
    [SerializeField] private TruckController _truck;
    [Header("Engine")]
    [SerializeField] private float _idlePitch = 0.7f;
    [SerializeField] private float _topPitch = 2.1f;
    [SerializeField] private float _idleVolume = 0.12f;
    [SerializeField] private float _topVolume = 0.3f;
    [Tooltip("How fast the pitch follows the speed (per second).")]
    [SerializeField] private float _follow = 6f;
    [Header("One-shots")]
    [SerializeField] private float _crashVolume = 1f;
    [SerializeField] private float _landVolume = 0.7f;

    private AudioSource _engine;
    private float _pitch;

    private void Awake()
    {
        if (_truck == null) _truck = GetComponentInParent<TruckController>();
        if (_truck == null)
        {
            Debug.LogError("TruckAudio: no TruckController found. Use the GameTruck prefab (Assets/Prefabs/GameTruck.prefab).", this);
            enabled = false;
            return;
        }
        _engine = GetComponent<AudioSource>();
        _engine.clip = SfxBank.EngineLoop;
        _engine.loop = true;
        _engine.spatialBlend = 0f;
        _engine.playOnAwake = false;
        _pitch = _idlePitch;
    }

    private void OnEnable()
    {
        if (_truck == null) return;
        _truck.OnHit += Hit;
        _truck.OnLanded += Landed;
        _truck.OnBoostDenied += Denied;
    }

    private void OnDisable()
    {
        if (_truck == null) return;
        _truck.OnHit -= Hit;
        _truck.OnLanded -= Landed;
        _truck.OnBoostDenied -= Denied;
    }

    private void Start() => _engine.Play();

    private void Update()
    {
        float speed01 = _truck.TopSpeed > 0.1f ? Mathf.Clamp01(Mathf.Abs(_truck.ForwardSpeed) / _truck.TopSpeed) : 0f;
        float boost = _truck.IsBoosting ? 0.25f : 0f;
        _pitch = Mathf.Lerp(_pitch, Mathf.Lerp(_idlePitch, _topPitch, speed01) + boost, 1f - Mathf.Exp(-_follow * Time.unscaledDeltaTime));
        _engine.pitch = _pitch;
        _engine.volume = Mathf.Lerp(_idleVolume, _topVolume, speed01) * GameSettings.Sfx * (_truck.ControlLocked && speed01 < 0.01f ? 0.6f : 1f);
    }

    private void Hit(TruckHit hit)
    {
        if (hit.IsCrash) AudioDirector.Play(Sfx.Crash, Mathf.Lerp(0.5f, 1f, hit.Severity) * _crashVolume, Random.Range(0.9f, 1.1f));
        else AudioDirector.Play(Sfx.Bump, 0.6f, Random.Range(0.9f, 1.15f));
    }

    private void Landed(LandingKind kind) => AudioDirector.Play(kind == LandingKind.Bad ? Sfx.Crash : Sfx.Land, _landVolume, Random.Range(0.95f, 1.05f));

    private void Denied() => AudioDirector.Play(Sfx.Squeak, 0.6f);
}
