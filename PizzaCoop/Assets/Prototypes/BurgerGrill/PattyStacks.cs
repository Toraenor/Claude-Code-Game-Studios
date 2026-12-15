// PROTOTYPE - NOT FOR PRODUCTION
// Question: is it fun when the cook needs the driver to hit a speed bump at the right moment?
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Patties carried or lying about as one pile. To the kitchen a pile is a single Pepperoni item, so the game's own
/// hands, counter and kitchen physics move it; this remembers which patties are in it and draws them.
/// An obstacle or a crash takes single patties off a pile (<see cref="IItemPieces"/>), never the whole pile at once.
/// Runs after Kitchen (LateUpdate), which has placed its items by then.
/// </summary>
[DefaultExecutionOrder(50)]
public class PattyStacks : MonoBehaviour, IItemPieces
{
    private class Pile { public readonly List<GrillPatty> Patties = new List<GrillPatty>(); public Transform View; }

    // Height of one patty in a pile: two discs of 0.026 m and a hair of air
    private const float Thickness = 0.054f;

    // Private in the kitchen; see BurgerGrill for why a prototype may reach in
    private static readonly MethodInfo SetHeld = typeof(Kitchen).GetProperty("Held").GetSetMethod(true);
    private static readonly FieldInfo Visuals = typeof(Kitchen).GetField("_visuals", BindingFlags.NonPublic | BindingFlags.Instance);

    [Tooltip("The grill's first patty, copied for every patty in a pile.")]
    [SerializeField] private Transform _pattyModel;

    private readonly Dictionary<KitchenItem, Pile> _piles = new Dictionary<KitchenItem, Pile>();
    private Kitchen _kitchen;
    private BurgerGrill _grill;

    /// <summary>The patties in the cook's hands, or null when they hold none.</summary>
    public List<GrillPatty> Held => Of(_kitchen.Held);

    private void Awake()
    {
        _kitchen = GetComponentInParent<Kitchen>();
        _grill = GetComponent<BurgerGrill>();
    }

    private void Start() => _kitchen.Physics.Pieces = this;

    /// <inheritdoc/>
    public int PiecesOf(KitchenItem item) => Of(item)?.Count ?? 1;

    /// <inheritdoc/>
    public KitchenItem SplitOne(KitchenItem item)
    {
        List<GrillPatty> pile = Of(item);
        GrillPatty top = pile[pile.Count - 1];
        pile.RemoveAt(pile.Count - 1);
        return NewItem(new[] { top });
    }

    /// <summary>The patties this kitchen item stands for, or null when it is something else.</summary>
    public List<GrillPatty> Of(KitchenItem item) => item != null && _piles.TryGetValue(item, out Pile pile) ? pile.Patties : null;

    /// <summary>A kitchen item standing for these patties. The caller puts it somewhere.</summary>
    public KitchenItem NewItem(IEnumerable<GrillPatty> patties)
    {
        KitchenItem item = KitchenItem.FromBin(Ingredient.Pepperoni);
        Pile pile = new Pile();
        pile.Patties.AddRange(patties);
        _piles.Add(item, pile);
        return item;
    }

    /// <summary>Puts an item in the cook's hands, or empties them with null.</summary>
    public void Hold(KitchenItem item) => SetHeld.Invoke(_kitchen, new object[] { item });

    private void LateUpdate()
    {
        if (_piles.Count == 0) return;
        Dictionary<KitchenItem, Transform> visuals = (Dictionary<KitchenItem, Transform>)Visuals.GetValue(_kitchen);
        foreach (KitchenItem item in _piles.Keys.ToList())
        {
            Pile pile = _piles[item];
            // Not in the kitchen nor on the road: used up or thrown away
            if (!visuals.TryGetValue(item, out Transform plain))
            {
                if (pile.View != null) Destroy(pile.View.gameObject);
                _piles.Remove(item);
                continue;
            }
            if (pile.View == null)
            {
                pile.View = new GameObject("PattyPile").transform;
                pile.View.SetParent(_kitchen.transform, false);
                foreach (Renderer r in plain.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            pile.View.localPosition = plain.localPosition;
            pile.View.localRotation = plain.localRotation;
            pile.View.localScale = plain.localScale;
            while (pile.View.childCount < pile.Patties.Count)
            {
                Transform patty = Instantiate(_pattyModel.gameObject, pile.View).transform;
                patty.localPosition = Vector3.up * (Thickness * (pile.View.childCount - 0.5f));
                patty.localRotation = Quaternion.identity;
                patty.gameObject.SetActive(true);
            }
            for (int i = 0; i < pile.View.childCount; i++)
            {
                Transform patty = pile.View.GetChild(i);
                patty.gameObject.SetActive(i < pile.Patties.Count);
                if (i < pile.Patties.Count) _grill.Tint(patty, pile.Patties[i]);
            }
        }
    }
}
