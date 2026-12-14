using UnityEngine;

/// <summary>
/// The main-menu camera: a slow sweep of about 20 degrees around the parked truck (design/art/alpha-ui-style.md,
/// section 3). With Reduce effects on it holds one fixed angle. Lives on the MenuBackdrop prefab.
/// </summary>
public class MenuCameraOrbit : MonoBehaviour
{
    [Tooltip("What the camera looks at (the truck).")]
    [SerializeField] private Transform _target;
    [SerializeField] private Vector3 _lookOffset = new Vector3(3.2f, 2.0f, -2f);
    [SerializeField] private float _distance = 15f;
    [SerializeField] private float _height = 3.2f;
    [Tooltip("Heading of the centre of the sweep (degrees around Y, 0 = looking along +Z at the truck's front).")]
    [SerializeField] private float _centreHeading = 28f;
    [Tooltip("Total sweep (degrees).")]
    [SerializeField] private float _arc = 20f;
    [Tooltip("Seconds for one full back-and-forth.")]
    [SerializeField] private float _period = 180f;

    private void Awake()
    {
        if (_target == null)
        {
            Debug.LogError("MenuCameraOrbit: no target. Use the MenuBackdrop prefab (Assets/Prefabs/MenuBackdrop.prefab).", this);
            enabled = false;
        }
    }

    private void LateUpdate()
    {
        float sweep = GameSettings.ReduceEffects ? 0f : Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI / _period) * _arc * 0.5f;
        float heading = (_centreHeading + sweep) * Mathf.Deg2Rad;
        Vector3 focus = _target.position + _lookOffset;
        // Stand in front of the truck (its nose points +Z) and a bit to the side
        transform.position = _target.position + new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading)) * _distance + Vector3.up * _height;
        transform.LookAt(focus);
    }
}
