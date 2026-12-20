using UnityEngine;

/// <summary>What a kitchen station is for. A machine's station is only its footprint: what it does is its <see cref="KitchenMachine"/> (story 020).</summary>
public enum StationKind { Bin, Counter, Machine, Trash, Rack }

/// <summary>
/// One station of the truck kitchen: an ingredient bin, the counter, the oven, the trash can or the
/// delivery rack. A direct child of the kitchen's layout (story 020), standing on the kitchen floor at the centre of its
/// footprint. The cook cannot walk through its footprint and uses it from within reach.
/// Implements story-003 (design/game-brief.md, MVP feature 5); layout from BINS, OVEN, COUNTER, RACK
/// and TRASH in prototypes/pizza-rush-2/index.html.
/// </summary>
public class KitchenStation : MonoBehaviour
{
    [SerializeField] private StationKind _kind;
    [Tooltip("Bins only: what the bin holds.")]
    [SerializeField] private IngredientDefinition _ingredient;
    [Tooltip("Bins only: the flat picture on the lid. It shows the ingredient's icon, the one on the order tickets, so the cook matches crate and order at a glance (set by KitchenSceneBuilder).")]
    [SerializeField] private Renderer _lidIcon;
    [Tooltip("Width (x), height (y) and depth (z) of the station in metres.")]
    [SerializeField] private Vector3 _size = new Vector3(0.5f, 0.8f, 0.5f);

    [Header("Rack only")]
    [Tooltip("Where the boxes sit, one per slot.")]
    [SerializeField] private Transform[] _slots;

    private Kitchen _kitchen;
    // The layout this station stands in (story 020), placed at the kitchen's origin; null when it stands on the kitchen itself
    private Transform _layout;

    /// <summary>Bin, counter, machine, trash or rack.</summary>
    public StationKind Kind => _kind;
    /// <summary>What a bin holds.</summary>
    public IngredientDefinition Ingredient => _ingredient;
    /// <summary>Height of the station's top in metres above the kitchen floor.</summary>
    public float Height => _size.y;
    /// <summary>The rack's box slots.</summary>
    public Transform[] Slots => _slots;
    /// <summary>A bin's lid picture, or null.</summary>
    public Renderer LidIcon => _lidIcon;

    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    /// <summary>The station's centre in kitchen-local metres, whether it stands on the kitchen or in a layout on it.</summary>
    public Vector3 KitchenPosition => _layout == null ? transform.localPosition : _layout.localPosition + _layout.localRotation * transform.localPosition;

    /// <summary>The footprint on the kitchen floor, in kitchen-local metres (x, and z as y).</summary>
    public Rect Footprint
    {
        get
        {
            Vector3 c = KitchenPosition;
            return new Rect(c.x - _size.x / 2f, c.z - _size.z / 2f, _size.x, _size.z);
        }
    }

    private void Awake()
    {
        _kitchen = GetComponentInParent<Kitchen>();
        KitchenLayout layout = GetComponentInParent<KitchenLayout>();
        _layout = layout != null ? layout.transform : null;
        bool rackOk = _kind != StationKind.Rack || (_slots != null && _slots.Length > 0);
        if (_kitchen == null || !rackOk)
        {
            Debug.LogError("KitchenStation '" + name + "': not under a Kitchen, or its rack slots are not assigned. Use the Kitchen prefab (Assets/Prefabs/Kitchen.prefab).", this);
            enabled = false;
        }
        ShowLidIcon();
    }

    // The lid picture is read from the ingredient when the game starts, so a crate whose ingredient a layout changes
    // shows the right one; its material alone draws nothing
    private void ShowLidIcon()
    {
        if (_lidIcon == null) return;
        Sprite icon = _ingredient != null ? _ingredient.icon : null;
        _lidIcon.enabled = icon != null;
        if (icon == null) return;
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        _lidIcon.GetPropertyBlock(block);
        block.SetTexture(BaseMapId, icon.texture);
        block.SetColor(BaseColorId, Color.white);
        _lidIcon.SetPropertyBlock(block);
    }
}
