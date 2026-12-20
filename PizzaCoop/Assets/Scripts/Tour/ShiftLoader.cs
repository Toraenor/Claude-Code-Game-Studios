using System.Collections.Generic;
using UnityEngine;

/// <summary>What a shift's end changed, for the end screen (story 019).</summary>
public class ShiftEnd
{
    /// <summary>The shift played, its city and its number in the city (1 = first).</summary>
    public ShiftDefinition Shift;
    public CityDefinition City;
    public int Number;
    /// <summary>More stars, or more deliveries, than the shift had saved.</summary>
    public bool NewBest, NewMostDeliveries;
    /// <summary>Cities and shifts this result opened.</summary>
    public List<TourRules.Opened> Opened = new List<TourRules.Opened>();
    /// <summary>The next shift when it is open, else null.</summary>
    public ShiftDefinition Next;
}

/// <summary>
/// Builds the game scene from the picked shift (story 019). Runs before every other Awake and gives each system its
/// values through one method each: the city (<see cref="CityBuilder.UseShift"/>), the kitchen (<see cref="Kitchen.UseShift"/>)
/// and the delivery run (<see cref="DeliveryRun.UseShift"/>). The shift is <see cref="ShiftChoice.Picked"/>, or the tour's
/// first when nothing was picked (Play pressed on Game.unity in the editor). When the shift ends, <see cref="Record"/>
/// saves the result. Lives on the ShiftLoader prefab; the three systems are scene links.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class ShiftLoader : MonoBehaviour
{
    [Tooltip("The tour (Assets/Data/Tour/Tour.asset).")]
    [SerializeField] private TourDefinition _tour;
    [Tooltip("Scene link.")]
    [SerializeField] private CityBuilder _city;
    [Tooltip("Scene link.")]
    [SerializeField] private DeliveryRun _delivery;
    [Tooltip("Scene link: the kitchen on the truck.")]
    [SerializeField] private Kitchen _kitchen;

    /// <summary>The shift being played, or null when the loader could not run.</summary>
    public ShiftDefinition Shift { get; private set; }

    /// <summary>The tour.</summary>
    public TourDefinition Tour => _tour;

    private void Awake()
    {
        if (_tour == null || _city == null || _delivery == null || _kitchen == null || _tour.FirstShift == null)
        {
            Debug.LogError("ShiftLoader: the tour (with a first shift) or a scene link (city, delivery run, kitchen) is not assigned. Use the ShiftLoader prefab (Assets/Prefabs/ShiftLoader.prefab) and link it in the scene. The prefabs' own values are played.", this);
            enabled = false;
            return;
        }
        ShiftDefinition picked = ShiftChoice.Picked;
        Shift = picked != null && _tour.Locate(picked, out _, out _) ? picked : _tour.FirstShift;
        _city.UseShift(Shift.city);
        _kitchen.UseShift(Shift.kitchen);
        _delivery.UseShift(Shift.delivery);
    }

    /// <summary>Saves the result of the shift (best stars, most deliveries) and says what it changed.</summary>
    public ShiftEnd Record(int stars, int deliveries)
    {
        if (Shift == null) return null;
        TourProgress progress = SavedProgress.Current;
        TourProgress before = progress.Clone();
        TourProgress.RecordResult result = progress.Record(Shift.id, stars, deliveries);
        SavedProgress.Save();
        _tour.Locate(Shift, out CityDefinition city, out int index);
        ShiftDefinition next = _tour.NextAfter(Shift);
        return new ShiftEnd
        {
            Shift = Shift, City = city, Number = index + 1,
            NewBest = result.BetterStars, NewMostDeliveries = result.MoreDeliveries,
            Opened = TourRules.NewlyOpened(_tour, before, progress),
            Next = next != null && TourRules.ShiftOpen(_tour, progress, next) ? next : null,
        };
    }
}
