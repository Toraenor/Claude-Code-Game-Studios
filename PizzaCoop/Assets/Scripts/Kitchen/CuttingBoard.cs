using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The cutting board, the machine that proves the contract (story 020): put an ingredient on it, press Act as often as
/// the tuning says to slice it, take the slices. What it makes are ingredient assets whose Made From names their raw
/// ingredient (sliced mushrooms from mushrooms). Walking away keeps the progress. A hard turn slides the item on the
/// board and interrupts the slicing for a moment, keeping the presses made; only an obstacle or a crash knocks it off
/// (story 033), out of the window like any ingredient, and then the progress is lost.
/// Implements story-020 (design/game-brief.md). Enters the game with Tokyo (story 023); a test layout only until then.
/// </summary>
public class CuttingBoard : KitchenMachine
{
    [SerializeField] private CuttingBoardTuning _tuning;
    [Tooltip("What the board makes. Each is made from the ingredient its asset names in Made From.")]
    [SerializeField] private IngredientDefinition[] _products;
    [Tooltip("Scaled along x from 0 to 1 with the slicing.")]
    [SerializeField] private Transform _progressPivot;

    private KitchenItem _item;
    private Vector2 _offset;
    private float _steadyLeft;

    /// <summary>The board's tuning.</summary>
    public CuttingBoardTuning Tuning => _tuning;
    /// <summary>Presses made on the item lying on the board.</summary>
    public int Presses { get; private set; }
    /// <summary>True for a moment after a hard turn slid the item: the slicing waits.</summary>
    public bool Interrupted => _steadyLeft > 0f;
    /// <summary>How far the slicing is, 0 to 1 (1 once sliced, 0 when empty).</summary>
    public float Progress => _item == null ? 0f : IsSliced ? 1f : (float)Presses / _tuning.presses;
    /// <summary>Where the item lies on the board, from its middle (kitchen-local x, z in metres).</summary>
    public Vector2 Offset => _offset;

    /// <inheritdoc/>
    public override KitchenItem Holding => _item;
    /// <inheritdoc/>
    public override IEnumerable<IngredientDefinition> Makes => _products;
    /// <inheritdoc/>
    public override int Knockable => _item == null ? 0 : 1;
    /// <inheritdoc/>
    public override Vector3 HoldPoint => base.HoldPoint + new Vector3(_offset.x, 0f, _offset.y);

    private bool IsSliced => _item != null && System.Array.IndexOf(_products, _item.Ingredient) >= 0;

    // A plain loop: asked every frame the cook stands at the board
    private IngredientDefinition ProductOf(IngredientDefinition raw)
    {
        foreach (IngredientDefinition product in _products)
            if (product.madeFrom == raw) return product;
        return null;
    }

    /// <inheritdoc/>
    public override KitchenAction? Offer(KitchenItem held)
    {
        if (held == null)
        {
            if (_item == null) return null;
            if (IsSliced) return new KitchenAction("Take " + _item.Ingredient.displayName, () =>
            {
                Host.PutInHands(_item);
                Clear();
            });
            return Interrupted ? new KitchenAction("Wait, it slid") : new KitchenAction("Slice", Slice);
        }
        if (held.Kind != ItemKind.Ingredient || ProductOf(held.Ingredient) == null) return null;
        if (_item != null) return new KitchenAction("The board is busy");
        return new KitchenAction("Put it on the board", () =>
        {
            Clear();
            _item = Host.TakeFromHands();
        });
    }

    private void Slice()
    {
        Presses++;
        if (Presses >= _tuning.presses) _item = KitchenItem.FromBin(ProductOf(_item.Ingredient));
    }

    /// <inheritdoc/>
    public override void Tick(float dt) => _steadyLeft = Mathf.Max(0f, _steadyLeft - dt);

    /// <summary>A hard turn or brake slides the item along the board and interrupts the slicing; a gentle one does nothing.</summary>
    public override void Feel(in KitchenPush push)
    {
        if (_item == null || push.Horizontal <= _tuning.slidePush) return;
        if (!Interrupted && !IsSliced) Host.Say("It slid on the board!", false);
        _steadyLeft = _tuning.steadySeconds;
        Rect footprint = Station.Footprint;
        Vector2 half = new Vector2(Mathf.Max(0f, footprint.width / 2f - _tuning.edgeInset), Mathf.Max(0f, footprint.height / 2f - _tuning.edgeInset));
        Vector2 moved = _offset + new Vector2(push.Velocity.x, push.Velocity.z) * _tuning.slideScale;
        _offset = new Vector2(Mathf.Clamp(moved.x, -half.x, half.x), Mathf.Clamp(moved.y, -half.y, half.y));
    }

    /// <summary>An obstacle or a crash knocks the item off and out of the window; the slicing is lost.</summary>
    public override void KnockOne(Vector3 push, System.Random random)
    {
        KitchenItem item = _item;
        Vector3 from = HoldPoint;
        Clear();
        Host.Lose(item, from);
        Host.Say("Out of the window!", false);
    }

    private void Clear()
    {
        _item = null;
        Presses = 0;
        _offset = Vector2.zero;
        _steadyLeft = 0f;
    }

    /// <inheritdoc/>
    public override bool Valid() =>
        _tuning != null && _products != null && _products.Length > 0 && _products.All(p => p != null && p.madeFrom != null) && _progressPivot != null;

    private void Awake()
    {
        if (!Valid())
        {
            Debug.LogError("CuttingBoard '" + name + "': its tuning, what it makes (each with a Made From) or its progress bar is not assigned. Use the CuttingBoard prefab (Assets/Prefabs/Machines/CuttingBoard.prefab).", this);
            enabled = false;
        }
    }

    private void Update() => _progressPivot.localScale = new Vector3(Mathf.Max(0.001f, Progress), 1f, 1f);
}
