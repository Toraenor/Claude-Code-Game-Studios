using UnityEngine;

/// <summary>
/// Chase camera for the truck. Implements story-001 (design/game-brief.md, Look),
/// ported from followCam() in prototypes/pizza-rush-2/index.html.
/// Eases toward its spot with exp(-k*dt) smoothing, which is correct at any frame rate,
/// looks ahead of the truck and widens the field of view with speed.
/// A crash shakes it (story 006): the shake is added on top of the followed position, in real time,
/// so it keeps going through the hit-stop.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ChaseCamera : MonoBehaviour
{
    [SerializeField] private TruckTuning _tuning;
    [Tooltip("Crash tuning: shake (Assets/Data/CrashTuning.asset).")]
    [SerializeField] private CrashTuning _crash;
    [SerializeField] private TruckController _truck;

    private Camera _camera;
    private Vector3 _followPosition;   // where the camera follows to, without the shake
    private float _boostFov;           // degrees of boost kick now
    private float _shake;              // 0..1, fades out

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_tuning == null || _crash == null || _truck == null)
        {
            Debug.LogError("ChaseCamera: TruckTuning asset, CrashTuning asset or truck not assigned. Use the DriverCamera prefab (Assets/Prefabs/DriverCamera.prefab) and link the truck in the scene.", this);
            enabled = false;
        }
    }

    private void OnEnable() => _truck.OnHit += Shake;

    // The truck can be missing when Awake rejected the setup
    private void OnDisable()
    {
        if (_truck != null) _truck.OnHit -= Shake;
    }

    private void Start()
    {
        // Start in place rather than flying in from the origin
        _followPosition = DesiredPosition();
        transform.position = _followPosition;
        LookAhead();
    }

    private void LateUpdate()
    {
        float follow = 1f - Mathf.Exp(-_tuning.cameraSmoothing * Time.deltaTime);
        _followPosition = Vector3.Lerp(_followPosition, DesiredPosition(), follow);
        transform.position = _followPosition;
        LookAhead();
        ApplyShake();

        float speedFraction = Mathf.Clamp(_truck.ForwardSpeed / _tuning.maxSpeed, 0f, _tuning.cameraFovSpeedCap);
        _boostFov = Mathf.Lerp(_boostFov, _truck.IsBoosting ? _tuning.cameraBoostFovGain : 0f, 1f - Mathf.Exp(-_tuning.cameraBoostFovRate * Time.deltaTime));
        _camera.fieldOfView = _tuning.cameraFovBase + speedFraction * _tuning.cameraFovSpeedGain + _boostFov;
    }

    // A harder crash shakes harder; a shake already running is kept if it is stronger
    private void Shake(TruckHit hit) => _shake = Mathf.Max(_shake, _crash.Strength(hit.Severity));

    private void ApplyShake()
    {
        if (_shake <= 0f || GameSettings.ReduceEffects) return;   // art bible Section 7
        float time = Time.unscaledTime * _crash.shakeFrequency;
        Vector3 noise = new Vector3(Mathf.PerlinNoise(time, 0f), Mathf.PerlinNoise(time, 10f), Mathf.PerlinNoise(time, 20f)) * 2f - Vector3.one;
        transform.position += transform.rotation * (Vector3.Scale(noise, new Vector3(1f, 1f, 0f)) * (_shake * _crash.shakeOffset));
        transform.rotation *= Quaternion.Euler(0f, 0f, noise.z * _shake * _crash.shakeRoll);
        _shake *= Mathf.Exp(-_crash.shakeDecay * Time.unscaledDeltaTime);
        if (_shake < 0.001f) _shake = 0f;
    }

    // The truck's heading without its roll or pitch, so a flip does not swing the camera
    private Vector3 FlatForward() => Quaternion.Euler(0f, _truck.RenderYaw, 0f) * Vector3.forward;

    private Vector3 DesiredPosition()
    {
        return _truck.transform.position - FlatForward() * _tuning.cameraBack + Vector3.up * _tuning.cameraUp;
    }

    private void LookAhead()
    {
        Vector3 aim = _truck.transform.position + FlatForward() * _tuning.cameraLookAhead + Vector3.up * _tuning.cameraLookHeight;
        transform.rotation = Quaternion.LookRotation(aim - _followPosition, Vector3.up);
    }
}
