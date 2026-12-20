using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the tour data of story 019 in Assets/Data/Tour/: Naples (the city that exists today, renamed, not redrawn) and
/// its three shifts, the copies of the city and delivery values that shifts 2 and 3 play with, and Tour.asset. Each asset is
/// created only when missing, so edits made to it in the editor are kept. Menu: PizzaRush/Build Tour Data; also called by
/// AlphaBuilder and GameSceneBuilder.
/// </summary>
public static class TourBuilder
{
    private const string DataFolder = "Assets/Data/";
    private const string Folder = "Assets/Data/Tour/";
    /// <summary>Where the tour asset lives.</summary>
    public const string TourPath = Folder + "Tour.asset";

    /// <summary>Makes every missing tour asset and returns the tour, or null (with an error) when a base asset is missing.</summary>
    [MenuItem("PizzaRush/Build Tour Data")]
    public static TourDefinition EnsureTour()
    {
        DrivingTestSceneBuilder.EnsureFolder("Assets/Data/Tour");
        CityTuning city = AssetDatabase.LoadAssetAtPath<CityTuning>(DataFolder + "CityTuning.asset");
        DeliveryTuning delivery = AssetDatabase.LoadAssetAtPath<DeliveryTuning>(DataFolder + "DeliveryTuning.asset");
        KitchenTuning kitchen = AssetDatabase.LoadAssetAtPath<KitchenTuning>(DataFolder + "KitchenTuning.asset");
        if (city == null || delivery == null || kitchen == null)
        {
            Debug.LogError("TourBuilder: Assets/Data/CityTuning, DeliveryTuning or KitchenTuning is missing; the tour was not made.");
            return null;
        }

        // Shift 2: more traffic and hazards on the same map (same seed, so the same streets and blocks)
        CityTuning busyCity = Copy<CityTuning>("CityTuning", "Naples2City", t => { t.hazardChance = 0.7f; t.loopCount = 10; t.carsPerLoop = 3; });
        DeliveryTuning busyDelivery = Copy<DeliveryTuning>("DeliveryTuning", "Naples2Delivery", t => t.seed = 23);
        // Shift 3: both, a little more, and higher star numbers
        CityTuning rushCity = Copy<CityTuning>("CityTuning", "Naples3City", t => { t.hazardChance = 0.8f; t.loopCount = 10; t.carsPerLoop = 3; t.alleyHazards = 4; });
        DeliveryTuning rushDelivery = Copy<DeliveryTuning>("DeliveryTuning", "Naples3Delivery", t => { t.seed = 37; t.starPoints = new[] { 350, 525, 700 }; });

        ShiftDefinition s1 = Make<ShiftDefinition>("Naples1", s => { s.id = "naples-1"; s.displayName = "Quiet Lunch"; s.city = city; s.delivery = delivery; s.kitchen = kitchen; });
        ShiftDefinition s2 = Make<ShiftDefinition>("Naples2", s => { s.id = "naples-2"; s.displayName = "Busy Afternoon"; s.city = busyCity; s.delivery = busyDelivery; s.kitchen = kitchen; });
        ShiftDefinition s3 = Make<ShiftDefinition>("Naples3", s => { s.id = "naples-3"; s.displayName = "Friday Night"; s.city = rushCity; s.delivery = rushDelivery; s.kitchen = kitchen; });
        CityDefinition naples = Make<CityDefinition>("Naples", c => { c.id = "naples"; c.displayName = "Naples"; c.pizzaName = "Margherita"; c.shifts = new[] { s1, s2, s3 }; c.starsToOpen = 0; });
        TourDefinition tour = Make<TourDefinition>("Tour", t => { t.cities = new[] { naples }; t.starsToOpenNextShift = 1; });
        AssetDatabase.SaveAssets();
        return tour;
    }

    private static T Copy<T>(string source, string name, System.Action<T> change) where T : ScriptableObject
    {
        string path = Folder + name + ".asset";
        T copy = AssetDatabase.LoadAssetAtPath<T>(path);
        if (copy != null) return copy;
        if (!AssetDatabase.CopyAsset(DataFolder + source + ".asset", path))
        {
            Debug.LogError("TourBuilder: could not copy " + source + " to " + path);
            return null;
        }
        copy = AssetDatabase.LoadAssetAtPath<T>(path);
        change(copy);
        EditorUtility.SetDirty(copy);
        Debug.Log("TourBuilder: created " + path);
        return copy;
    }

    private static T Make<T>(string name, System.Action<T> fill) where T : ScriptableObject
    {
        string path = Folder + name + ".asset";
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        fill(asset);
        AssetDatabase.CreateAsset(asset, path);
        Debug.Log("TourBuilder: created " + path);
        return asset;
    }
}
