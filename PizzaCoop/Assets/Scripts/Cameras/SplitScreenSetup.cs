using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Splits the screen side by side: the cook's camera on the left, the driver's chase camera on the right.
/// Implements story-004 (design/game-brief.md, MVP feature 1 and "Look"), ported from renderSplit() of
/// prototypes/pizza-rush-2/index.html. Two cameras with half-screen viewports; the cut-away is done with
/// layers: the cook's camera skips the cut-away layer (roof and upper walls), the driver's camera skips the
/// cook-only layer (the kitchen's floor and low walls).
/// The UI Toolkit documents all share one full-screen panel, so each one's root is confined to its half:
/// the cook's documents to the left half, the driver's to the right half.
/// </summary>
public class SplitScreenSetup : MonoBehaviour
{
    [SerializeField] private GameTuning _tuning;
    [Tooltip("Scene link: the cook's camera, a child of the kitchen mount on the truck.")]
    [SerializeField] private Camera _cookCamera;
    [Tooltip("Scene link: the driver's chase camera.")]
    [SerializeField] private Camera _driverCamera;
    [Tooltip("Scene link: the UI documents shown in the cook's half (order board, cook prompt).")]
    [SerializeField] private UIDocument[] _cookDocuments;
    [Tooltip("Scene link: the UI documents shown in the driver's half (driver HUD).")]
    [SerializeField] private UIDocument[] _driverDocuments;

    private void Awake()
    {
        if (_tuning == null || _cookCamera == null || _driverCamera == null
            || System.Array.IndexOf(_cookDocuments, null) >= 0 || System.Array.IndexOf(_driverDocuments, null) >= 0)
        {
            Debug.LogError("SplitScreenSetup: the tuning, a camera or a UI document is not assigned. Use the SplitScreenSetup prefab (Assets/Prefabs/SplitScreenSetup.prefab) and link the cameras and documents in the scene.", this);
            enabled = false;
            return;
        }

        _cookCamera.rect = _tuning.cookViewport;
        _driverCamera.rect = _tuning.driverViewport;
        _cookCamera.cullingMask = ~(1 << _tuning.cutAwayLayer);
        _driverCamera.cullingMask = ~(1 << _tuning.cookOnlyLayer);
        _cookCamera.clearFlags = _driverCamera.clearFlags;
        _cookCamera.backgroundColor = _driverCamera.backgroundColor;
        _cookCamera.fieldOfView = _tuning.cookCameraFieldOfView;
        _cookCamera.transform.SetLocalPositionAndRotation(_tuning.cookCameraPosition, Quaternion.Euler(_tuning.cookCameraPitch, 0f, 0f));
    }

    // The HUD scripts build their roots in their own Start; confine the roots after that
    private IEnumerator Start()
    {
        yield return null;
        foreach (UIDocument document in _cookDocuments) Confine(document, _tuning.cookViewport);
        foreach (UIDocument document in _driverDocuments) Confine(document, _tuning.driverViewport);
    }

    private static void Confine(UIDocument document, Rect viewport)
    {
        IStyle style = document.rootVisualElement.style;
        style.position = Position.Absolute;
        style.left = new Length(viewport.xMin * 100f, LengthUnit.Percent);
        style.width = new Length(viewport.width * 100f, LengthUnit.Percent);
        style.top = new Length((1f - viewport.yMax) * 100f, LengthUnit.Percent);
        style.height = new Length(viewport.height * 100f, LengthUnit.Percent);
        style.overflow = Overflow.Hidden;
    }
}
