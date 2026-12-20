using UnityEngine;

/// <summary>
/// What crosses the scene change (story 019): the shift picked on the city select or by Next shift, and whether the main
/// menu should open on the city select. Reset on entering Play, as the project skips the domain reload.
/// </summary>
public static class ShiftChoice
{
    /// <summary>The shift the game scene plays; null = the tour's first shift.</summary>
    public static ShiftDefinition Picked;

    /// <summary>True when the main menu should open straight on the city select (the end screen's way back).</summary>
    public static bool OpenCitySelect;

    /// <summary>Forgets both.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Clear()
    {
        Picked = null;
        OpenCitySelect = false;
    }
}
