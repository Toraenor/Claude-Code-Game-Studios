using UnityEngine;

/// <summary>
/// Chase camera for the truck. Implements story-001 (design/game-brief.md, Look),
/// ported from followCam() in prototypes/pizza-rush-2/index.html.
/// Eases toward its spot with exp(-k*dt) smoothing, which is correct at any frame rate,
/// looks ahead of the truck and widens the field of view with speed.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ChaseCamera : MonoBehaviour
{
    [SerializeField] private TruckTuning _tuning;
    [SerializeField] private TruckController _truck;

    private Camera _camera;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_tuning == null || _truck == null)
        {
            Debug.LogError("ChaseCamera: TruckTuning asset or truck not assigned. Assign them, or rerun PizzaRush > Build Driving Test Scene.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        // Start in place rather than flying in from the origin
        transform.position = DesiredPosition();
        LookAhead();
    }

    private void LateUpdate()
    {
        float follow = 1f - Mathf.Exp(-_tuning.cameraSmoothing * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, DesiredPosition(), follow);
        LookAhead();

        float speedFraction = Mathf.Clamp(_truck.ForwardSpeed / _tuning.maxSpeed, 0f, 1.2f);
        _camera.fieldOfView = _tuning.cameraFovBase + speedFraction * _tuning.cameraFovSpeedGain;
    }

    private Vector3 DesiredPosition()
    {
        Transform t = _truck.transform;
        Vector3 flatForward = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
        return t.position - flatForward * _tuning.cameraBack + Vector3.up * _tuning.cameraUp;
    }

    private void LookAhead()
    {
        Transform t = _truck.transform;
        Vector3 flatForward = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
        Vector3 aim = t.position + flatForward * _tuning.cameraLookAhead + Vector3.up * _tuning.cameraLookHeight;
        transform.rotation = Quaternion.LookRotation(aim - transform.position, Vector3.up);
    }
}
