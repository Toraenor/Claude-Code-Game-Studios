using System.Collections.Generic;

/// <summary>
/// What is open (story 019). The first city's first shift is open from the start. A shift opens when the one before it
/// in its city has <see cref="TourDefinition.starsToOpenNextShift"/> stars; a city opens when the tour holds its
/// <see cref="CityDefinition.starsToOpen"/>, and then its first shift is open. Plain rules over the data and the save.
/// </summary>
public static class TourRules
{
    /// <summary>Something that a result opened: a city (<see cref="Shift"/> null) or a shift of an open city.</summary>
    public struct Opened
    {
        /// <summary>The city opened, or the city of the shift opened.</summary>
        public CityDefinition City;
        /// <summary>The shift opened, or null when the whole city opened.</summary>
        public ShiftDefinition Shift;
    }

    /// <summary>True when the tour holds the stars the city needs.</summary>
    public static bool CityOpen(TourDefinition tour, TourProgress progress, CityDefinition city) =>
        city != null && tour.StarsHeld(progress) >= city.starsToOpen;

    /// <summary>True when shift <paramref name="index"/> of <paramref name="city"/> can be played.</summary>
    public static bool ShiftOpen(TourDefinition tour, TourProgress progress, CityDefinition city, int index)
    {
        if (!CityOpen(tour, progress, city) || index < 0 || index >= city.shifts.Length) return false;
        if (index == 0) return true;
        ShiftDefinition before = city.shifts[index - 1];
        return before != null && progress.StarsOf(before.id) >= tour.starsToOpenNextShift;   // an empty slot keeps it locked
    }

    /// <summary>True when the shift is in the tour and can be played.</summary>
    public static bool ShiftOpen(TourDefinition tour, TourProgress progress, ShiftDefinition shift) =>
        tour.Locate(shift, out CityDefinition city, out int index) && ShiftOpen(tour, progress, city, index);

    /// <summary>What is open with <paramref name="after"/> that was not with <paramref name="before"/>. A city that opens is listed once, not with its first shift.</summary>
    public static List<Opened> NewlyOpened(TourDefinition tour, TourProgress before, TourProgress after)
    {
        List<Opened> opened = new List<Opened>();
        foreach (CityDefinition city in tour.cities)
        {
            if (city == null || !CityOpen(tour, after, city)) continue;
            if (!CityOpen(tour, before, city))
            {
                opened.Add(new Opened { City = city });
                continue;
            }
            for (int i = 0; i < city.shifts.Length; i++)
                if (!ShiftOpen(tour, before, city, i) && ShiftOpen(tour, after, city, i)) opened.Add(new Opened { City = city, Shift = city.shifts[i] });
        }
        return opened;
    }
}
