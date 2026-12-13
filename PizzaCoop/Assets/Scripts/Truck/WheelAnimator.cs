using UnityEngine;

/// <summary>
/// Spins the four wheel pivots of the truck model with the truck's speed (forward and in reverse) and steers the
/// front pair with its steering angle. Story 010 (design/game-brief.md, MVP feature 2).
/// A wheel pivot is an empty at the axle centre, child of the model, which is a child of the truck: the wheels
/// ride with the truck's body, so they stay attached over ramps and in the air. Values: <see cref="WheelTuning"/>.
/// Which way a pivot's local X points (the model may be turned or mirrored) is read once at start, so the wheels
/// roll the right way for any model.
/// </summary>
[DefaultExecutionOrder(100)]
public class WheelAnimator : MonoBehaviour
{
    [Tooltip("Wheel values. Assets/Data/WheelTuning.asset.")]
    [SerializeField] private WheelTuning _tuning;
    [Tooltip("The truck whose speed and steering the wheels follow.")]
    [SerializeField] private TruckController _truck;
    [Tooltip("Wheel pivots of the model: empties at the axle centres.")]
    [SerializeField] private Transform _frontLeft;
    [SerializeField] private Transform _frontRight;
    [SerializeField] private Transform _rearLeft;
    [SerializeField] private Transform _rearRight;

    private Transform[] _wheels;
    private Quaternion[] _rest;
    private float[] _spinSign;
    private float _spin;   // deg

    private void Awake()
    {
        if (_tuning == null || _truck == null || _frontLeft == null || _frontRight == null || _rearLeft == null || _rearRight == null)
        {
            Debug.LogError("WheelAnimator: the WheelTuning, the TruckController or a wheel pivot is not assigned. Use the Truck prefab (Assets/Prefabs/Truck.prefab).", this);
            enabled = false;
            return;
        }
        _wheels = new[] { _frontLeft, _frontRight, _rearLeft, _rearRight };
        _rest = new Quaternion[4];
        _spinSign = new float[4];
        for (int i = 0; i < 4; i++)
        {
            _rest[i] = _wheels[i].localRotation;
            // Turning by +angle about the truck's right axis rolls the wheel forward
            _spinSign[i] = Mathf.Sign(Vector3.Dot(_truck.transform.InverseTransformDirection(_wheels[i].right), Vector3.right));
        }
    }

    // After the truck has set this frame's pose
    private void Update()
    {
        _spin = Mathf.Repeat(_spin + _truck.ForwardSpeed * Time.deltaTime / _tuning.wheelRadius * Mathf.Rad2Deg, 360f);
        float steer = Mathf.Clamp(_truck.SteerAngle * Mathf.Rad2Deg * _tuning.steerScale, -_tuning.maxSteerDegrees, _tuning.maxSteerDegrees);
        for (int i = 0; i < 4; i++)
        {
            Quaternion yaw = Quaternion.Euler(0f, i < 2 ? steer : 0f, 0f);
            _wheels[i].localRotation = _rest[i] * yaw * Quaternion.Euler(_spinSign[i] * _spin, 0f, 0f);
        }
    }
}
