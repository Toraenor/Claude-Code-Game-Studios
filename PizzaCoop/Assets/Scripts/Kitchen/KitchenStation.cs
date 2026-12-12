using UnityEngine;

/// <summary>What a kitchen station is for.</summary>
public enum StationKind { Bin, Counter, Oven, Trash, Rack }

/// <summary>
/// One station of the truck kitchen: an ingredient bin, the counter, the oven, the trash can or the
/// delivery rack. A direct child of the Kitchen, standing on the kitchen floor at the centre of its
/// footprint. The cook cannot walk through its footprint and uses it from within reach.
/// Implements story-003 (design/game-brief.md, MVP feature 5); layout from BINS, OVEN, COUNTER, RACK
/// and TRASH in prototypes/pizza-rush-2/index.html.
/// </summary>
public class KitchenStation : MonoBehaviour
{
    [SerializeField] private StationKind _kind;
    [Tooltip("Bins only: what the bin holds.")]
    [SerializeField] private Ingredient _ingredient;
    [Tooltip("Width (x), height (y) and depth (z) of the station in metres.")]
    [SerializeField] private Vector3 _size = new Vector3(0.5f, 0.8f, 0.5f);

    [Header("Rack only")]
    [Tooltip("Where the boxes sit, one per slot.")]
    [SerializeField] private Transform[] _slots;

    [Header("Oven only")]
    [Tooltip("Scaled along x from 0 to 1 with the bake progress.")]
    [SerializeField] private Transform _progressPivot;
    [SerializeField] private Renderer _progressFill;
    [SerializeField] private Renderer _glow;
    [SerializeField] private Color _coldColor = new Color(0.35f, 0.16f, 0.1f);
    [SerializeField] private Color _bakingColor = new Color(1f, 0.55f, 0.1f);
    [SerializeField] private Color _readyColor = new Color(0.3f, 0.9f, 0.35f);
    [Tooltip("Colour just before it burns: from ready to burnt the bar drains and shifts through this colour.")]
    [SerializeField] private Color _warningColor = new Color(1f, 0.45f, 0.1f);
    [SerializeField] private Color _burntColor = new Color(0.08f, 0.07f, 0.07f);

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private Kitchen _kitchen;
    private MaterialPropertyBlock _block;

    /// <summary>Bin, counter, oven, trash or rack.</summary>
    public StationKind Kind => _kind;
    /// <summary>What a bin holds.</summary>
    public Ingredient Ingredient => _ingredient;
    /// <summary>Height of the station's top in metres above the kitchen floor.</summary>
    public float Height => _size.y;
    /// <summary>The rack's box slots.</summary>
    public Transform[] Slots => _slots;

    /// <summary>The footprint on the kitchen floor, in kitchen-local metres (x, and z as y).</summary>
    public Rect Footprint
    {
        get
        {
            Vector3 c = transform.localPosition;
            return new Rect(c.x - _size.x / 2f, c.z - _size.z / 2f, _size.x, _size.z);
        }
    }

    /// <summary>
    /// The colour the oven shows now (bar, glow and label share it): dark when empty, orange while raw,
    /// green when ready, then through the warning colour to burnt as the burn time nears.
    /// </summary>
    public Color OvenColor(OvenSlot oven)
    {
        if (oven.IsEmpty) return _coldColor;
        switch (oven.Stage)
        {
            case PizzaStage.Raw: return _bakingColor;
            case PizzaStage.Burnt: return _burntColor;
        }
        float t = BurnWarning(oven);
        return t < 0.5f ? Color.Lerp(_readyColor, _warningColor, t * 2f) : Color.Lerp(_warningColor, _burntColor, (t - 0.5f) * 2f);
    }

    // 0 when the pizza has just become ready, 1 at the moment it burns
    private float BurnWarning(OvenSlot oven) =>
        Mathf.InverseLerp(_kitchen.Tuning.bakeTime, _kitchen.Tuning.burnTime, oven.Pizza.CookSeconds);

    private void Awake()
    {
        _kitchen = GetComponentInParent<Kitchen>();
        bool rackOk = _kind != StationKind.Rack || (_slots != null && _slots.Length > 0);
        bool ovenOk = _kind != StationKind.Oven || (_progressPivot != null && _progressFill != null && _glow != null);
        if (_kitchen == null || !rackOk || !ovenOk)
        {
            Debug.LogError("KitchenStation '" + name + "': not under a Kitchen, or its rack slots / oven bar are not assigned. Use the Kitchen prefab (Assets/Prefabs/Kitchen.prefab).", this);
            enabled = false;
            return;
        }
        _block = new MaterialPropertyBlock();
        // Only the oven has anything to show each frame
        if (_kind != StationKind.Oven) enabled = false;
    }

    private void Update()
    {
        OvenSlot oven = _kitchen.Oven;
        if (oven == null) return;
        // Raw: the bar fills to the bake time. Ready: it drains to nothing as the burn time nears. Burnt: full and black.
        float progress = oven.IsEmpty ? 0f
            : oven.Stage == PizzaStage.Raw ? oven.Pizza.CookSeconds / _kitchen.Tuning.bakeTime
            : oven.Stage == PizzaStage.Baked ? 1f - BurnWarning(oven)
            : 1f;
        _progressPivot.localScale = new Vector3(Mathf.Max(0.001f, progress), 1f, 1f);
        Color color = OvenColor(oven);
        _block.SetColor(BaseColor, color);
        _progressFill.SetPropertyBlock(_block);
        _glow.SetPropertyBlock(_block);
    }
}
