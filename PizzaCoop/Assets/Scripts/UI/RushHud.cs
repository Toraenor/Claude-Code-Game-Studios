using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// The Rush bar alone, for scenes without the route's <see cref="DriverHud"/> (the free-roam city). Story 009.
/// A scene instance of the RushHud prefab; its meter is a scene link. It only reads the meter, never changes it.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class RushHud : MonoBehaviour
{
    [Tooltip("Scene link: the truck's Rush meter to show.")]
    [SerializeField] private RushMeter _rush;
    [SerializeField] private RushBarStyle _style = new RushBarStyle();

    private RushBarView _view;

    private void Awake()
    {
        if (_rush == null || GetComponent<UIDocument>().panelSettings == null)
        {
            Debug.LogError("RushHud: the Rush meter or the panel settings are not assigned. Use the RushHud prefab (Assets/Prefabs/RushHud.prefab) and link the truck's RushMeter in the scene.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1f;
        root.pickingMode = PickingMode.Ignore;
        _view = new RushBarView(root, _style, _rush, _rush.GetComponent<TruckController>());
    }

    private void OnDestroy() => _view?.Dispose();

    private void Update() => _view.Update();
}
