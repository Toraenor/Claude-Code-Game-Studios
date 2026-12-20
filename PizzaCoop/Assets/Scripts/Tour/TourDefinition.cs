using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The tour (story 019): the cities in order. The first shift of the first city is where a fresh save starts and what
/// the game scene plays when nothing was picked (Play pressed on Game.unity in the editor).
/// </summary>
[CreateAssetMenu(fileName = "Tour", menuName = "PizzaRush/Tour/Tour")]
public class TourDefinition : ScriptableObject
{
    [Tooltip("The cities, in the order of the tour.")]
    public CityDefinition[] cities = new CityDefinition[0];
    [Tooltip("Stars the shift before must have for a shift to open.")]
    [Min(0)] public int starsToOpenNextShift = 1;

    /// <summary>The first shift of the first city, or null when the tour is empty.</summary>
    public ShiftDefinition FirstShift => cities.Length > 0 && cities[0] != null && cities[0].shifts.Length > 0 ? cities[0].shifts[0] : null;

    /// <summary>Every shift of every city, in tour order.</summary>
    public IEnumerable<ShiftDefinition> AllShifts
    {
        get
        {
            foreach (CityDefinition city in cities)
                if (city != null)
                    foreach (ShiftDefinition shift in city.shifts)
                        if (shift != null) yield return shift;
        }
    }

    /// <summary>Finds the city of a shift and its index in that city. False when the shift is not in the tour.</summary>
    public bool Locate(ShiftDefinition shift, out CityDefinition city, out int index)
    {
        foreach (CityDefinition c in cities)
        {
            if (c == null) continue;
            int i = System.Array.IndexOf(c.shifts, shift);
            if (i >= 0 && shift != null)
            {
                city = c;
                index = i;
                return true;
            }
        }
        city = null;
        index = -1;
        return false;
    }

    /// <summary>The shift after this one: the next of its city, else the first of the next city; null at the end of the tour.</summary>
    public ShiftDefinition NextAfter(ShiftDefinition shift)
    {
        if (!Locate(shift, out CityDefinition city, out int index)) return null;
        if (index + 1 < city.shifts.Length) return city.shifts[index + 1];
        int c = System.Array.IndexOf(cities, city);
        for (int n = c + 1; n < cities.Length; n++)
            if (cities[n] != null && cities[n].shifts.Length > 0) return cities[n].shifts[0];
        return null;
    }

    /// <summary>Stars the save holds on this tour's shifts (stars of ids the tour no longer knows do not count).</summary>
    public int StarsHeld(TourProgress progress)
    {
        int total = 0;
        foreach (ShiftDefinition shift in AllShifts) total += progress.StarsOf(shift.id);
        return total;
    }

    /// <summary>Every star the tour can give.</summary>
    public int StarsAvailable
    {
        get
        {
            int total = 0;
            foreach (ShiftDefinition shift in AllShifts) total += shift.StarCount;
            return total;
        }
    }
}
