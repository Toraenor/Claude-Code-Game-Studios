using UnityEngine;

/// <summary>
/// The oven, the first <see cref="KitchenMachine"/>: one pizza bakes in it, is ready at the bake time and burns at the
/// burn time (story 003); an obstacle or a crash throws it off the oven's side (stories 005 and 033); steering does
/// nothing to it. Draws its progress bar and glow. Implements story-020 (design/game-brief.md).
/// </summary>
public class OvenMachine : KitchenMachine
{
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
    private MaterialPropertyBlock _block;

    /// <summary>The oven's one slot and its timing.</summary>
    public OvenSlot Slot { get; private set; }

    /// <inheritdoc/>
    public override KitchenItem Holding => Slot?.Pizza;

    /// <inheritdoc/>
    public override int Knockable => Slot == null || Slot.IsEmpty ? 0 : 1;

    /// <summary>
    /// The colour the oven shows now (bar, glow and label share it): dark when empty, orange while raw,
    /// green when ready, then through the warning colour to burnt as the burn time nears.
    /// </summary>
    public Color StatusColor
    {
        get
        {
            if (Slot.IsEmpty) return _coldColor;
            switch (Slot.Stage)
            {
                case PizzaStage.Raw: return _bakingColor;
                case PizzaStage.Burnt: return _burntColor;
            }
            float t = BurnWarning();
            return t < 0.5f ? Color.Lerp(_readyColor, _warningColor, t * 2f) : Color.Lerp(_warningColor, _burntColor, (t - 0.5f) * 2f);
        }
    }

    /// <inheritdoc/>
    protected override void OnAttached() => Slot = new OvenSlot(Host.Tuning.bakeTime, Host.Tuning.burnTime);

    /// <inheritdoc/>
    public override KitchenAction? Offer(KitchenItem held)
    {
        if (held == null)
            return Slot.IsEmpty ? (KitchenAction?)null : new KitchenAction("Take pizza off the oven", () => Host.PutInHands(Slot.Take()));
        if (held.Kind != ItemKind.Pizza) return null;
        return Slot.IsEmpty ? new KitchenAction("Bake it", () => Slot.Put(Host.TakeFromHands())) : new KitchenAction("Oven is busy");
    }

    /// <inheritdoc/>
    public override void Tick(float dt) => Slot.Tick(dt);

    /// <summary>The pizza is thrown off the oven's side.</summary>
    public override void KnockOne(Vector3 push, System.Random random)
    {
        KitchenPhysicsTuning t = Host.PhysicsTuning;
        Rect footprint = Station.Footprint;
        KitchenItem pizza = Slot.Take();
        float x = t.ejectVelocity.x < 0f ? footprint.xMin - t.ejectOffset.x : footprint.xMax + t.ejectOffset.x;
        Vector3 position = new Vector3(x, Station.Height + t.ejectOffset.y, footprint.center.y);
        Vector3 velocity = new Vector3(t.ejectVelocity.x + Centred(random, t.ejectScatterX), t.ejectVelocity.y, Centred(random, t.ejectScatterZ));
        Host.AddLoose(new LooseItem(pizza, position, velocity) { Knocked = true });
        Host.Say("It flew off the oven!", false);
    }

    // 0 when the pizza has just become ready, 1 at the moment it burns
    private float BurnWarning() => Mathf.InverseLerp(Host.Tuning.bakeTime, Host.Tuning.burnTime, Slot.Pizza.CookSeconds);

    /// <inheritdoc/>
    public override bool Valid() => _progressPivot != null && _progressFill != null && _glow != null;

    private void Awake()
    {
        if (!Valid())
        {
            Debug.LogError("OvenMachine '" + name + "': its progress bar or glow is not assigned. Use the Kitchen prefab (Assets/Prefabs/Kitchen.prefab).", this);
            enabled = false;
            return;
        }
        _block = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (Slot == null) return;
        // Raw: the bar fills to the bake time. Ready: it drains to nothing as the burn time nears. Burnt: full and black.
        float progress = Slot.IsEmpty ? 0f
            : Slot.Stage == PizzaStage.Raw ? Slot.Pizza.CookSeconds / Host.Tuning.bakeTime
            : Slot.Stage == PizzaStage.Baked ? 1f - BurnWarning()
            : 1f;
        _progressPivot.localScale = new Vector3(Mathf.Max(0.001f, progress), 1f, 1f);
        _block.SetColor(BaseColor, StatusColor);
        _progressFill.SetPropertyBlock(_block);
        _glow.SetPropertyBlock(_block);
    }
}
