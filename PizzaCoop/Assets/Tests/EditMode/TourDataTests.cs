using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

/// <summary>Story 019: the tour asset is whole: unique ids, every link set, rising star numbers, every city reachable.</summary>
public class TourDataTests
{
    private const string TourPath = "Assets/Data/Tour/Tour.asset";
    private TourDefinition _tour;

    [SetUp]
    public void SetUp()
    {
        _tour = AssetDatabase.LoadAssetAtPath<TourDefinition>(TourPath);
        Assert.IsNotNull(_tour, TourPath + " exists (PizzaRush/Build Tour Data)");
    }

    [Test]
    public void EveryShiftAndCity_HasAUniqueId()
    {
        List<string> shifts = _tour.AllShifts.Select(s => s.id).ToList();
        CollectionAssert.AllItemsAreNotNull(shifts);
        Assert.IsFalse(shifts.Any(string.IsNullOrWhiteSpace), "no empty id");
        CollectionAssert.AllItemsAreUnique(shifts);
        CollectionAssert.AllItemsAreUnique(_tour.cities.Select(c => c.id));
    }

    [Test]
    public void EveryLink_IsSet()
    {
        Assert.Greater(_tour.cities.Length, 0);
        foreach (CityDefinition city in _tour.cities)
        {
            Assert.IsNotNull(city, "a city of the tour");
            Assert.IsFalse(string.IsNullOrWhiteSpace(city.displayName), city.id + " has a name");
            Assert.IsFalse(string.IsNullOrWhiteSpace(city.pizzaName), city.id + " has a pizza");
            Assert.Greater(city.shifts.Length, 0, city.id + " has shifts");
            foreach (ShiftDefinition shift in city.shifts)
            {
                Assert.IsNotNull(shift, "a shift of " + city.id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(shift.displayName), shift.id + " has a name");
                Assert.IsNotNull(shift.city, shift.id + " city values");
                Assert.IsNotNull(shift.delivery, shift.id + " delivery values");
                Assert.IsNotNull(shift.kitchen, shift.id + " kitchen values");
                Assert.Greater(shift.ShiftSeconds, 0f, shift.id + " lasts");
            }
        }
    }

    [Test]
    public void StarNumbers_RiseInEveryShift_AndNeverFallAlongACity()
    {
        foreach (CityDefinition city in _tour.cities)
        {
            int lastTop = 0;
            foreach (ShiftDefinition shift in city.shifts)
            {
                int[] stars = shift.StarPoints.ToArray();
                Assert.Greater(stars.Length, 0, shift.id);
                Assert.Greater(stars[0], 0, shift.id);
                for (int i = 1; i < stars.Length; i++) Assert.Greater(stars[i], stars[i - 1], shift.id + " star " + (i + 1));
                Assert.GreaterOrEqual(stars[stars.Length - 1], lastTop, shift.id + " asks at least as much as the shift before");
                lastTop = stars[stars.Length - 1];
            }
        }
    }

    [Test]
    public void TheFirstCityIsOpen_AndEveryLaterCityCanBeReached()
    {
        Assert.AreEqual(0, _tour.cities[0].starsToOpen);
        Assert.IsTrue(TourRules.ShiftOpen(_tour, new TourProgress(), _tour.FirstShift));
        int before = 0;
        foreach (CityDefinition city in _tour.cities)
        {
            Assert.LessOrEqual(city.starsToOpen, before, city.id + " can be opened with the stars of the cities before it");
            before += city.shifts.Sum(s => s.StarCount);
        }
    }

    [Test]
    public void Naples_HasThreeShifts_OnTheSameMap_GettingHarder()
    {
        CityDefinition naples = _tour.cities.First(c => c.id == "naples");
        Assert.AreEqual(3, naples.shifts.Length);
        ShiftDefinition[] s = naples.shifts;
        Assert.AreEqual(s[0].city.seed, s[1].city.seed, "the same map");
        Assert.AreEqual(s[0].city.seed, s[2].city.seed, "the same map");
        Assert.Greater(s[1].city.hazardChance, s[0].city.hazardChance, "shift 2 has more hazards");
        Assert.Greater(s[1].city.loopCount * s[1].city.carsPerLoop, s[0].city.loopCount * s[0].city.carsPerLoop, "and more traffic");
        Assert.GreaterOrEqual(s[2].city.hazardChance, s[1].city.hazardChance);
        Assert.Greater(s[2].StarPoints[0], s[1].StarPoints[0], "shift 3 has higher star numbers");
    }
}
